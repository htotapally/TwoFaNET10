using System.Text.Json;

using cdotweb.Infrastructure.Mcp;

using Microsoft.AspNetCore.Mvc;

namespace cdotweb.Endpoints
{
    public static class McpDynamicController
    {
        public static void MapMcpDynamicRoutes(this IEndpointRouteBuilder app)
        {
            // Turn off anti-forgery so Postman and Claude can make machine-to-machine POSTs freely
            var group = app.MapGroup("/mcp").DisableAntiforgery();

            // ==========================================================
            // 🎯 1. OFFICIAL MCP SPEC: Single JSON-RPC HTTP Gateway Endpoint
            // ==========================================================
            group.MapPost("/", async (HttpContext context, [FromServices] McpRegistry registry, IServiceProvider sp) =>
            {
                using var doc = await JsonDocument.ParseAsync(context.Request.Body);
                var root = doc.RootElement;

                // Extract structural properties required by the JSON-RPC spec
                if (!root.TryGetProperty("method", out var methodNode))
                {
                    return Results.Json(new { jsonrpc = "2.0", id = (object?)null, error = new { code = -32600, message = "Invalid request: missing method." } });
                }

                string method = methodNode.GetString() ?? "";

                if (!root.TryGetProperty("id", out var idNode))
                {
                    return Results.Accepted();   // 202
                }

                var requestId = idNode.Clone();

                // ------------------------------------------------------
                // A. Handle Protocol Handshake (initialize)
                // ------------------------------------------------------
                if (method == "initialize")
                {
                    return Results.Ok(new
                    {
                        jsonrpc = "2.0",
                        id = requestId,
                        result = new
                        {
                            protocolVersion = "2025-03-26",
                            capabilities = new { tools = new { } }, // Tells Claude we support tools
                            serverInfo = new { name = "cdot-secure-broker-direct", version = "1.0.0" }
                        }
                    });
                }

                if (method == "ping")
                {
                    return Results.Ok(new { jsonrpc = "2.0", id = requestId, result = new { } });
                }

                // ------------------------------------------------------
                // B. Handle Schema Discovery List (tools/list)
                // ------------------------------------------------------
                if (method == "tools/list")
                {
                    var toolsOut = registry.GetTools().Select(t => new { t.Name, t.Description, t.InputSchema });
                    return Results.Ok(new
                    {
                        jsonrpc = "2.0",
                        id = requestId,
                        result = new { tools = toolsOut }
                    });
                }

                // ------------------------------------------------------
                // C. Handle Dynamic Tool Execution Calls (tools/call)
                // ------------------------------------------------------
                if (method == "tools/call")
                {
                    if (!root.TryGetProperty("params", out var paramsNode) || !paramsNode.TryGetProperty("name", out var nameNode))
                    {
                        return Results.BadRequest(new { jsonrpc = "2.0", id = requestId, error = new { code = -32602, message = "Invalid params: missing tool name." } });
                    }

                    string toolName = nameNode.GetString() ?? "";
                    var argumentsNode = paramsNode.TryGetProperty("arguments", out var aNode) ? aNode : (JsonElement?)null;

                    var metadata = registry.GetTool(toolName);
                    if (metadata == null)
                    {
                        return Results.NotFound(new { jsonrpc = "2.0", id = requestId, error = new { code = -32601, message = $"Tool '{toolName}' is unmapped." } });
                    }

                    try
                    {
                        var serviceInstance = sp.GetService(metadata.ServiceType);
                        if (serviceInstance == null) return Results.StatusCode(500);

                        var methodInfo = metadata.ServiceType.GetMethod(metadata.MethodName);
                        var methodParams = methodInfo!.GetParameters();
                        var invokeArgs = new object?[methodParams.Length];

                        for (int i = 0; i < methodParams.Length; i++)
                        {
                            var param = methodParams[i];
                            if (argumentsNode != null && argumentsNode.Value.TryGetProperty(param.Name ?? "", out var node))
                            {
                                invokeArgs[i] = JsonSerializer.Deserialize(node.GetRawText(), param.ParameterType);
                            }
                            else
                            {
                                invokeArgs[i] = param.HasDefaultValue ? param.DefaultValue : null;
                            }
                        }

                        var resultTask = methodInfo.Invoke(serviceInstance, invokeArgs);
                        object? resultData = null;

                        if (resultTask is Task taskInstance)
                        {
                            await taskInstance;
                            var resultProperty = taskInstance.GetType().GetProperty("Result");
                            if (resultProperty != null) resultData = resultProperty.GetValue(taskInstance);
                        }
                        else
                        {
                            resultData = resultTask;
                        }

                        string stringifiedResult = JsonSerializer.Serialize(resultData);

                        return Results.Ok(new
                        {
                            jsonrpc = "2.0",
                            id = requestId,
                            result = new
                            {
                                content = new[] { new { type = "text", text = stringifiedResult } }
                            }
                        });
                    }
                    catch (Exception ex)
                    {
                        var innerMessage = ex.InnerException?.Message ?? ex.Message;
                        return Results.Ok(new
                        {
                            jsonrpc = "2.0",
                            id = requestId,
                            result = new
                            {
                                content = new[] { new { type = "text", text = $"Execution failure: {innerMessage}" } },
                                isError = true
                            }
                        });
                    }
                }

                // Fallback for unsupported JSON-RPC methods
                return Results.Json(new { jsonrpc = "2.0", id = requestId, error = new { code = -32601, message = $"Method '{method}' is not supported." } }, statusCode: 404);
            });

            group.MapGet("/debug", () =>
            {
                var sharedAssembly = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => a.GetName().Name == "Shared");

                if (sharedAssembly == null)
                {
                    return Results.Ok(new { Message = "Shared assembly is not loaded in memory." });
                }

                // Capture every type in your Shared project to trace its exact spelling and visibility
                var allTypes = sharedAssembly.GetTypes()
                    .Select(t => new
                    {
                        ClassName = t.FullName,
                        IsPublic = t.IsPublic || t.IsNestedPublic,
                        IsAbstract = t.IsAbstract,
                        // Check if any methods have our target attribute
                        McpMethodCount = t.GetMethods()
                            .Count(m => m.CustomAttributes.Any(a => a.AttributeType.Name.Contains("Mcp")))
                    })
                    .OrderBy(t => t.ClassName)
                    .ToList();

                return Results.Ok(new
                {
                    Message = "Inspecting Shared Assembly",
                    TotalTypesFound = allTypes.Count,
                    TypesInShared = allTypes
                });
            });

            /*
            // 📋 Keep your secondary REST route visible for standard browser sanity checks
            group.MapGet("/tools", ([FromServices] McpRegistry registry) =>
            {
                var toolsOut = registry.GetTools().Select(t => new { t.Name, t.Description, t.InputSchema });
                return Results.Ok(new { tools = toolsOut });
            });
            */
        }
    }
}
