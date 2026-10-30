using System.Text.Json;

using cdotweb.Infrastructure.Mcp;

using Microsoft.AspNetCore.Mvc;

namespace cdotweb.Endpoints
{
    public static class McpDynamicController
    {
        public static void MapMcpDynamicRoutes(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/mcp");

            // 1. Fully Automated AI Discovery Route
            group.MapGet("/tools", ([FromServices] McpRegistry registry) =>
            {
                var toolsOut = registry.GetTools().Select(t => new { t.Name, t.Description, t.InputSchema });
                return Results.Ok(new { tools = toolsOut });
            });

            // 2. Fully Automated Infinite-Scale Execution Router Block
            group.MapPost("/tools/call", async (McpCallRequest request, [FromServices] McpRegistry registry, IServiceProvider sp) =>
            {
                var metadata = registry.GetTool(request.Name);
                if (metadata == null)
                {
                    return Results.NotFound(new McpCallResponse(new() { new McpContentItem("text", $"Tool '{request.Name}' is unmapped.") }, IsError: true));
                }

                try
                {
                    // Pull the actual underlying implementation directly from your registered DI scope container
                    var serviceInstance = sp.GetService(metadata.ServiceType);
                    if (serviceInstance == null)
                    {
                        return Results.StatusCode(500);
                    }

                    var methodInfo = metadata.ServiceType.GetMethod(metadata.MethodName);
                    var methodParams = methodInfo!.GetParameters();
                    var invokeArgs = new object?[methodParams.Length];

                    // 🎯 DYNAMIC ARGUMENT INJECTOR: Maps arbitrary AI JSON attributes into strict C# method variables
                    for (int i = 0; i < methodParams.Length; i++)
                    {
                        var param = methodParams[i];
                        string pName = param.Name ?? "";

                        if (request.Arguments.TryGetPropertyValue(pName, out var node) && node != null)
                        {
                            // Convert JSON parameters safely into target C# representations (Ints, DateTimes, Strings, etc.)
                            invokeArgs[i] = JsonSerializer.Deserialize(node.ToJsonString(), param.ParameterType);
                        }
                        else
                        {
                            invokeArgs[i] = param.HasDefaultValue ? param.DefaultValue : null;
                        }
                    }

                    // Execute the underlying target method asynchronously
                    var resultTask = methodInfo.Invoke(serviceInstance, invokeArgs);
                    object? resultData = null;

                    if (resultTask is Task taskInstance)
                    {
                        await taskInstance;
                        var resultProperty = taskInstance.GetType().GetProperty("Result");
                        if (resultProperty != null)
                        {
                            resultData = resultProperty.GetValue(taskInstance);
                        }
                    }
                    else
                    {
                        resultData = resultTask;
                    }

                    // Turn the data straight into text stream strings for AI ingestion context pools
                    string stringifiedResult = JsonSerializer.Serialize(resultData, new JsonSerializerOptions { WriteIndented = true });
                    return Results.Ok(new McpCallResponse(new() { new McpContentItem("text", stringifiedResult) }));
                }
                catch (Exception ex)
                {
                    var innerMessage = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                    return Results.Json(new McpCallResponse(new() { new McpContentItem("text", $"Execution Failure: {innerMessage}") }, IsError: true), statusCode: 500);
                }
            });
        }
    }
}
