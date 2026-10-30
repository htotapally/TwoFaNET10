using System.Reflection;
using System.Text.Json.Nodes;

namespace cdotweb.Infrastructure.Mcp
{
    public class McpRegistry
    {
        private readonly Dictionary<string, McpToolMetadata> _tools = new();

        public McpRegistry()
        {
            DiscoverTools();
        }

        public IEnumerable<McpToolMetadata> GetTools() => _tools.Values;
        public McpToolMetadata? GetTool(string name) => _tools.GetValueOrDefault(name);

        private void DiscoverTools()
        {
            // Scans all classes in the current application domain assembly pool
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            foreach (var assembly in assemblies)
            {
                var types = assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract);
                foreach (var type in types)
                {
                    foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
                    {
                        var attr = method.GetCustomAttribute<McpToolAttribute>();
                        if (attr == null) continue;

                        var properties = new JsonObject();
                        var requiredArray = new JsonArray();

                        // 🧠 AUTOMATION REFLECTION: Generate JSON schema based on C# method signatures
                        foreach (var param in method.GetParameters())
                        {
                            string paramName = param.Name ?? "arg";
                            string jsonType = MapTypeToJsonType(param.ParameterType);

                            properties[paramName] = new JsonObject { ["type"] = jsonType };

                            // If parameter is not nullable and has no default value, make it required for the AI
                            if (!IsNullable(param.ParameterType) && !param.HasDefaultValue)
                            {
                                requiredArray.Add(paramName);
                            }
                        }

                        var inputSchema = new JsonObject
                        {
                            ["type"] = "object",
                            ["properties"] = properties
                        };
                        if (requiredArray.Count > 0) inputSchema["required"] = requiredArray;

                        _tools[attr.Name] = new McpToolMetadata(attr.Name, attr.Description, inputSchema, type, method.Name);
                    }
                }
            }
        }

        private string MapTypeToJsonType(Type t)
        {
            if (t == typeof(int) || t == typeof(long) || t == typeof(short)) return "integer";
            if (t == typeof(double) || t == typeof(float) || t == typeof(decimal)) return "number";
            if (t == typeof(bool)) return "boolean";
            if (t == typeof(DateTime)) return "string";
            return "string";
        }

        private bool IsNullable(Type type) => Nullable.GetUnderlyingType(type) != null || !type.IsValueType;
    }
}
