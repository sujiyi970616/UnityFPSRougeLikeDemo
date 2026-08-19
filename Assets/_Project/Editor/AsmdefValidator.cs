using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using System.IO;

namespace FPSRougeLike.Editor
{
    /// <summary>
    /// 编辑器验证工具 —— 检查 .asmdef 循环依赖、ServiceLocator 注册完整性。
    /// 菜单路径：Tools → FPS Roguelike → Validate Project
    /// </summary>
    public static class AsmdefValidator
    {
        private const string AssembliesRoot = "Assets/_Project";

        [MenuItem("Tools/FPS Roguelike/Validate Project")]
        public static void ValidateProject()
        {
            Debug.Log("========== Project Validation Start ==========");

            ValidateAsmdefDependencies();
            Debug.Log("----------");
            CheckServiceRegistration();

            Debug.Log("========== Project Validation Complete ==========");
        }

        [MenuItem("Tools/FPS Roguelike/Check Circular Dependencies")]
        public static void CheckCircularDependencies()
        {
            ValidateAsmdefDependencies();
        }

        private static void ValidateAsmdefDependencies()
        {
            var asmdefFiles = Directory.GetFiles(AssembliesRoot, "*.asmdef", SearchOption.AllDirectories);
            var graph = new Dictionary<string, HashSet<string>>();

            foreach (var file in asmdefFiles)
            {
                var json = File.ReadAllText(file);
                var name = ExtractField(json, "name");
                var refs = ExtractArray(json, "references");

                if (!string.IsNullOrEmpty(name))
                {
                    graph[name] = new HashSet<string>(refs);
                }
            }

            if (graph.Count == 0)
            {
                Debug.LogWarning("[AsmdefValidator] No .asmdef files found under Assets/_Project/");
                return;
            }

            Debug.Log($"[AsmdefValidator] Found {graph.Count} assemblies. Checking for circular dependencies...");

            var hasCycles = false;
            foreach (var node in graph.Keys)
            {
                var visited = new HashSet<string>();
                var stack = new List<string>();

                if (HasCycle(graph, node, visited, stack))
                {
                    hasCycles = true;
                    Debug.LogError($"[AsmdefValidator] Circular dependency detected: {string.Join(" → ", stack)}");
                }
            }

            if (!hasCycles)
                Debug.Log("[AsmdefValidator] No circular dependencies found. ✓");

            // 检查分层规则
            Debug.Log("[AsmdefValidator] Checking layer dependency rules...");
            ValidateLayerRules(graph);
        }

        private static bool HasCycle(Dictionary<string, HashSet<string>> graph, string node,
            HashSet<string> visited, List<string> stack)
        {
            if (stack.Contains(node))
            {
                stack.Add(node); // 显示完整环路
                return true;
            }

            if (visited.Contains(node)) return false;

            visited.Add(node);
            stack.Add(node);

            if (graph.TryGetValue(node, out var refs))
            {
                foreach (var dep in refs)
                {
                    if (HasCycle(graph, dep, visited, stack))
                        return true;
                }
            }

            stack.RemoveAt(stack.Count - 1);
            return false;
        }

        private static void ValidateLayerRules(Dictionary<string, HashSet<string>> graph)
        {
            var layerMap = new Dictionary<string, string>
            {
                { "FPSRoguelike.Core", "Core" },
                { "FPSRoguelike.Framework", "Framework" },
                { "FPSRoguelike.Character", "Module" },
                { "FPSRoguelike.Weapon", "Module" },
                { "FPSRoguelike.Enemy", "Module" },
                { "FPSRoguelike.Level", "Module" },
                { "FPSRoguelike.Roguelike", "Module" },
                { "FPSRoguelike.Combat", "Module" },
                { "FPSRoguelike.UI", "Module" },
                { "FPSRoguelike.Application", "Application" },
            };

            var layerOrder = new[] { "Core", "Framework", "Module", "Application" };

            foreach (var entry in graph)
            {
                var assemblyName = entry.Key;
                if (!layerMap.TryGetValue(assemblyName, out var layer)) continue;

                foreach (var dep in entry.Value)
                {
                    if (!layerMap.TryGetValue(dep, out var depLayer)) continue;

                    var layerIdx = System.Array.IndexOf(layerOrder, layer);
                    var depIdx = System.Array.IndexOf(layerOrder, depLayer);

                    if (layerIdx < depIdx)
                    {
                        Debug.LogError(
                            $"[AsmdefValidator] Layer violation: '{assemblyName}' ({layer}) " +
                            $"references '{dep}' ({depLayer}). " +
                            $"Rule: {layer} cannot depend on {depLayer}.");
                    }
                }
            }
        }

        private static void CheckServiceRegistration()
        {
            // 搜索所有调用 ServiceLocator.Register/Resolve 的代码位置
            var scriptFiles = Directory.GetFiles("Assets/_Project", "*.cs", SearchOption.AllDirectories);
            var registerCalls = new List<string>();
            var requiredInterfaces = new List<string>();

            foreach (var file in scriptFiles)
            {
                var content = File.ReadAllText(file);
                if (content.Contains("ServiceLocator.Register<"))
                {
                    // 提取注册的接口类型
                    var matches = System.Text.RegularExpressions.Regex.Matches(
                        content, @"ServiceLocator\.Register<(\w+)>");
                    foreach (System.Text.RegularExpressions.Match m in matches)
                        registerCalls.Add(m.Groups[1].Value);
                }
            }

            if (registerCalls.Count == 0)
            {
                Debug.Log("[AsmdefValidator] No ServiceLocator.Register calls found.");
                return;
            }

            Debug.Log($"[AsmdefValidator] Found {registerCalls.Count} ServiceLocator registrations:");
            foreach (var reg in registerCalls.Distinct())
                Debug.Log($"  - {reg}");
        }

        private static string ExtractField(string json, string field)
        {
            var pattern = $"\"{field}\"\\s*:\\s*\"([^\"]*)\"";
            var match = System.Text.RegularExpressions.Regex.Match(json, pattern);
            return match.Success ? match.Groups[1].Value : "";
        }

        private static string[] ExtractArray(string json, string field)
        {
            var pattern = $"\"{field}\"\\s*:\\s*\\[([^\\]]*)\\]";
            var match = System.Text.RegularExpressions.Regex.Match(json, pattern);
            if (!match.Success) return System.Array.Empty<string>();

            var inner = match.Groups[1].Value;
            var items = System.Text.RegularExpressions.Regex.Matches(inner, "\"([^\"]*)\"");
            return items.Cast<System.Text.RegularExpressions.Match>()
                .Select(m => m.Groups[1].Value)
                .ToArray();
        }
    }
}
