using System.Text.Json;
using System.Threading.Channels;
using Confluent.Kafka;
using Microsoft.Extensions.Options;

namespace cdotweb.Infrastructure.Telemetry;

public sealed class AIOpsTelemetryOptions
{
    public bool Enabled { get; set; } = true;
    public string BootstrapServers { get; set; } = "localhost:9092";
    public string Topic { get; set; } = "prod.app.exceptions";
    public string ServiceName { get; set; } = "cdotweb";
    public string Environment { get; set; } = "prod";
}

public sealed record KafkaIncidentEvent(
    string timestamp,
    string service_name,
    string environment,
    string severity,
    string exception_type,
    string message,
    string stack_trace,
    string? request_path
);

public interface IKafkaExceptionQueue
{
    void Enqueue(Exception ex, string? requestPath = null);
    ChannelReader<KafkaIncidentEvent> Reader { get; }
}

public sealed class KafkaExceptionQueue : IKafkaExceptionQueue
{
    private readonly Channel<KafkaIncidentEvent> _channel = Channel.CreateBounded<KafkaIncidentEvent>(
        new BoundedChannelOptions(512)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

    private readonly AIOpsTelemetryOptions _options;

    public KafkaExceptionQueue(IOptions<AIOpsTelemetryOptions> options)
    {
        _options = options.Value;
    }

    public ChannelReader<KafkaIncidentEvent> Reader => _channel.Reader;

    public void Enqueue(Exception ex, string? requestPath = null)
    {
        if (!_options.Enabled) return;
        var root = ex.GetBaseException();
        var evt = new KafkaIncidentEvent(
            timestamp: DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            service_name: _options.ServiceName,
            environment: _options.Environment,
            severity: "ERROR",
            exception_type: root.GetType().FullName ?? root.GetType().Name,
            message: root.Message,
            stack_trace: ex.ToString(),
            request_path: requestPath
        );
        _channel.Writer.TryWrite(evt);
    }
}

public sealed class KafkaExceptionPublisherWorker : BackgroundService
{
    private readonly IKafkaExceptionQueue _queue;
    private readonly AIOpsTelemetryOptions _options;
    private readonly ILogger<KafkaExceptionPublisherWorker> _logger;

    public KafkaExceptionPublisherWorker(
        IKafkaExceptionQueue queue,
        IOptions<AIOpsTelemetryOptions> options,
        ILogger<KafkaExceptionPublisherWorker> logger)
    {
        _queue = queue;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled) return;

        var config = new ProducerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            Acks = Acks.Leader,
            MessageTimeoutMs = 5000,
            SocketTimeoutMs = 5000
        };

        using var producer = new ProducerBuilder<string, string>(config).Build();

        await foreach (var evt in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                string json = JsonSerializer.Serialize(evt);
                await producer.ProduceAsync(
                    _options.Topic,
                    new Message<string, string> { Key = _options.ServiceName, Value = json },
                    stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception sendEx)
            {
                _logger.LogWarning(sendEx, "[AIOpsTelemetry] Failed publishing exception event to Kafka topic {Topic}", _options.Topic);
            }
        }
    }
}

public sealed class KafkaExceptionTelemetryMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IKafkaExceptionQueue _queue;

    public KafkaExceptionTelemetryMiddleware(RequestDelegate next, IKafkaExceptionQueue queue)
    {
        _next = next;
        _queue = queue;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _queue.Enqueue(ex, context.Request.Path.Value);
            throw;
        }
    }
}