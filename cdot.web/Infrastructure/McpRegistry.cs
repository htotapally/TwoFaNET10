using System.Reflection;
using System.Text.Json.Nodes;

namespace cdotweb.Infrastructure.Mcp
{
    public class McpRegistry
    {
        private readonly Dictionary<string, McpToolMetadata> _tools = new();
        private bool _isDiscovered = false; // 🌟 ADD A TRACKING FLAG
        private readonly object _lock = new();

        public McpRegistry()
        {
            // ❌ REMOVE DiscoverTools() from the constructor to fix the assembly startup timing bug
        }

        // 🌟 FORCE LAZY DISCOVERY: Triggers assembly scan on the first tools/list or tools/call request
        private void EnsureToolsDiscovered()
        {
            if (_isDiscovered) return;

            lock (_lock)
            {
                if (_isDiscovered) return;
                DiscoverTools();
                _isDiscovered = true;
            }
        }

        public IEnumerable<McpToolMetadata> GetTools()
        {
            EnsureToolsDiscovered(); // Ensure cache is warm before returning
            return _tools.Values;
        }

        public McpToolMetadata? GetTool(string name)
        {
            EnsureToolsDiscovered(); // Ensure cache is warm before returning
            return _tools.GetValueOrDefault(name);
        }

        /*
        private void DiscoverTools()
        {
            // Scans all classes in the current application domain assembly pool
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            foreach (var assembly in assemblies)
            {
                // Safety fix: Skips dynamic or system emit blocks that throw exceptions during startup sweeps
                if (assembly.IsDynamic) continue;

                try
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
                catch (ReflectionTypeLoadException)
                {
                    // Catch and pass any standard assembly reference truncation warning loops safely
                    continue;
                }
            }
        }
        */

        private void DiscoverTools()
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            foreach (var assembly in assemblies)
            {
                if (assembly.IsDynamic) continue;

                IEnumerable<Type> types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types.Where(t => t != null)!;
                }
                catch (Exception)
                {
                    continue;
                }

                var filteredTypes = types.Where(t => t.IsClass && !t.IsAbstract);
                foreach (var type in filteredTypes)
                {
                    try
                    {
                        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
                        {
                            // 🌟 THE FIX: Find the attribute safely by its class name string to bridge the namespace gap!
                            var customAttr = method.CustomAttributes
                                .FirstOrDefault(a => a.AttributeType.Name == "McpToolAttribute");

                            if (customAttr == null) continue;

                            // Extract the values constructor arguments directly from the metadata wrapper
                            string toolName = customAttr.ConstructorArguments.ElementAtOrDefault(0).Value?.ToString() ?? method.Name;
                            string toolDesc = customAttr.ConstructorArguments.ElementAtOrDefault(1).Value?.ToString() ?? "";

                            var properties = new JsonObject();
                            var requiredArray = new JsonArray();

                            foreach (var param in method.GetParameters())
                            {
                                string paramName = param.Name ?? "arg";
                                string jsonType = MapTypeToJsonType(param.ParameterType);

                                properties[paramName] = new JsonObject { ["type"] = jsonType };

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

                            _tools[toolName] = new McpToolMetadata(toolName, toolDesc, inputSchema, type, method.Name);
                        }
                    }
                    catch (Exception)
                    {
                        continue;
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
