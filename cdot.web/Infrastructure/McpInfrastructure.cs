using System.Text.Json.Nodes;

namespace cdotweb.Infrastructure.Mcp
{
    [AttributeUsage(AttributeTargets.Method)]
    public class McpToolAttribute : Attribute
    {
        public string Name { get; }
        public string Description { get; }
        public McpToolAttribute(string name, string description)
        {
            Name = name;
            Description = description;
        }
    }

    public record McpToolMetadata(string Name, string Description, JsonObject InputSchema, Type ServiceType, string MethodName);
    public record McpCallRequest(string Name, JsonObject Arguments);
    public record McpContentItem(string Type, string Text);
    public record McpCallResponse(List<McpContentItem> Content, bool IsError = false);
}
