using System.Text.Json.Nodes;

namespace cdotweb.Models.Mcp
{
    // Discovery: Tells the AI Client what tools are available
    public record McpTool(string Name, string Description, JsonObject InputSchema);
    public record McpToolsListResponse(List<McpTool> Tools);

    // Execution: Received from the AI Client when it wants to execute a tool
    public record McpCallRequest(string Name, JsonObject Arguments);

    // Response: Text payload returned back to the AI Client's context layer
    public record McpContentItem(string Type, string Text);
    public record McpCallResponse(List<McpContentItem> Content, bool IsError = false);
}
