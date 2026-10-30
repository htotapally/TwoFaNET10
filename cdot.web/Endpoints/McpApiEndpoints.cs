using System.Text.Json;
using System.Text.Json.Nodes;

using cdotweb.Models.Mcp;

using Infrastructure.Data;

using Microsoft.EntityFrameworkCore;

namespace cdotweb.Endpoints
{
    public static class McpApiEndpoints
    {
        public static void MapMcpRoutes(this IEndpointRouteBuilder app)
        {
            // 🎯 FIX: Declare the explicit absolute route string directly on the root builder app
            app.MapGet("/mcp/v1/tools", () =>
            {
                var tools = new List<McpTool>
                {
                    new McpTool(
                        "get_all_companies",
                        "Retrieves a complete list of all registered corporate accounts, including their structural CompanyID, names, and multiplier configurations.",
                        new JsonObject { ["type"] = "object", ["properties"] = new JsonObject() }
                    ),
                    new McpTool(
                        "get_users_by_company",
                        "Retrieves all active employee profiles and user details explicitly linked to a target company tracker ID.",
                        new JsonObject {
                            ["type"] = "object",
                            ["properties"] = new JsonObject {
                                ["companyId"] = new JsonObject { ["type"] = "integer", ["description"] = "The unique structural identity integer for the corporate account." }
                            },
                            ["required"] = new JsonArray { "companyId" }
                        }
                    )
                };

                return Results.Ok(new { tools = tools }); // Ensures exact matching root JSON layout
            });

            // 🎯 FIX: Map the tool call absolute path directly
            app.MapPost("/mcp/v1/tools/call", async (McpCallRequest request, ImirsDbContext db) =>
            {
                try
                {
                    switch (request.Name)
                    {
                        case "get_all_companies":
                            var companies = await db.Companies.AsNoTracking().OrderBy(c => c.CompanyName).ToListAsync();
                            string companiesJson = JsonSerializer.Serialize(companies);
                            return Results.Ok(new McpCallResponse(new() { new McpContentItem("text", companiesJson) }));

                        case "get_users_by_company":
                            if (request.Arguments.TryGetPropertyValue("companyId", out var idNode) && idNode is JsonValue val && val.TryGetValue<int>(out int compId))
                            {
                                var users = await db.CdotUsers.AsNoTracking().Where(u => u.CompanyId == compId).ToListAsync();
                                string usersJson = JsonSerializer.Serialize(users);
                                return Results.Ok(new McpCallResponse(new() { new McpContentItem("text", usersJson) }));
                            }
                            return Results.BadRequest(new McpCallResponse(new() { new McpContentItem("text", "Invalid or missing companyId argument.") }, IsError: true));

                        default:
                            return Results.NotFound(new McpCallResponse(new() { new McpContentItem("text", $"Tool '{request.Name}' is not supported on this MCP node.") }, IsError: true));
                    }
                }
                catch (Exception ex)
                {
                    return Results.Json(new McpCallResponse(new() { new McpContentItem("text", $"Internal MCP Server Error: {ex.Message}") }, IsError: true), statusCode: 500);
                }
            });
        }
    }
}
