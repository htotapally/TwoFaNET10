using System.Text.Json;

namespace cdotweb.Infrastructure.Mcp
{
    public class McpApiKeyMiddleware
    {
        private readonly RequestDelegate _next;
        private const string API_KEY_HEADER_NAME = "X-MCP-API-KEY";
        private readonly string _configuredApiKey;

        public McpApiKeyMiddleware(RequestDelegate next, IConfiguration configuration)
        {
            _next = next;
            // Retrieve the secure token straight out of your config management pipeline
            _configuredApiKey = configuration["McpSettings:ApiKey"] ?? string.Empty;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Only apply security rules if the request is targeting the /mcp endpoint group
            if (context.Request.Path.StartsWithSegments("/mcp"))
            {
                if (!context.Request.Headers.TryGetValue(API_KEY_HEADER_NAME, out var extractedApiKey)
                    || string.IsNullOrEmpty(_configuredApiKey)
                    || !string.Equals(_configuredApiKey, extractedApiKey.FirstOrDefault()))
                {
                    context.Response.StatusCode = 401; // Unauthorized
                    context.Response.ContentType = "application/json";

                    var errorPayload = new McpCallResponse(new() {
                        new McpContentItem("text", "Access Denied: Missing or invalid X-MCP-API-KEY token.")
                    }, IsError: true);

                    await context.Response.WriteAsync(JsonSerializer.Serialize(errorPayload));
                    return; // Short-circuit the request pipeline instantly
                }
            }

            // Key is valid! Pass the request down to the next endpoint handler middleware
            await _next(context);
        }
    }
}
