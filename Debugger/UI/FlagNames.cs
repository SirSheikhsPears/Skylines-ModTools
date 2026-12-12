using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using ColossalFramework.Plugins;
using ModTools.Utils;
using FieldMap = System.Collections.Generic.Dictionary<System.Type, System.Collections.Generic.Dictionary<ulong, System.Reflection.FieldInfo>>;
using NameMap = System.Collections.Generic.Dictionary<System.Type, System.Collections.Generic.Dictionary<ulong, string>>;

namespace ModTools.UI
{
    internal static class FlagNames
    {
        private static volatile NameMap names;
        private static bool importing;

        private static bool IsVisible(GUIWindow window) => window != null && window.Visible;

        internal static void Invalidate(GUIWindow otherInspector = null)
        {
            if (!IsVisible(otherInspector)) names = null;
        }

        internal static Dictionary<ulong, string> For(Type type)
        {
            if (importing) return null;
            var map = names;
            if (map != null)
                return map.TryGetValue(type, out var bits) && map == names ? bits : null;

            var loader = LoadingManager.exists ? LoadingManager.instance : null;
            if (loader != null && !GUIMultiSelectComboBox.PopupActive)
            {
                map = new NameMap();
                names = map;
                loader.QueueLoadingAction(Import(map));
            }
            return null;
        }

        private static IEnumerator Import(NameMap map)
        {
            if (map != names) yield break;
            var main = MainWindow.Instance;
            if (main == null || (!IsVisible(main.SceneExplorer) && !IsVisible(main.Watches)) ||
                GUIMultiSelectComboBox.PopupActive)
            {
                Invalidate();
                yield break;
            }

            importing = true;
            try { Discover(map); }
            catch (Exception e)
            {
                map.Clear();
                UnityEngine.Debug.LogException(e);
            }
            finally { importing = false; }
        }

        private static void Discover(NameMap result)
        {
            if (!PluginManager.exists) return;
            var plugins = PluginManager.instance.GetPluginsInfo().ToArray();
            var self = typeof(FlagNames).Assembly;
            var imported = new FieldMap();
            Assembly[] loaded = null;
            foreach (var plugin in plugins)
            {
                FieldMap document;
                try
                {
                    if (!plugin.isEnabled) continue;
                    bool central = plugin.ContainsAssembly(self) &&
                        !plugins.Any(p => p != plugin && p.ContainsAssembly(self));
                    var groups = ReadFile(plugin.modPath, central);
                    if (groups == null) continue;
                    loaded ??= AppDomain.CurrentDomain.GetAssemblies();
                    var owned = (central
                        ? plugins.Where(p => p.isEnabled).SelectMany(p => p.GetAssemblies())
                        : plugin.GetAssemblies()).Where(a => a?.GetType() == typeof(Assembly)).ToArray();
                    document = new FieldMap();
                    foreach (var group in groups)
                    {
                        try
                        {
                            var source = FindType(owned, group.AssemblyName, group.TypeName);
                            var owner = source.Assembly;
                            if (!source.IsVisible || source.Module != owner.ManifestModule ||
                                plugins.Count(p => p.ContainsAssembly(owner)) != 1)
                                throw new FormatException();

                            var target = FindType(loaded, group.TargetAssembly, group.TargetType);
                            if (!target.IsEnum || !TypeUtil.IsBitmaskEnum(target)) throw new FormatException();
                            var storage = Enum.GetUnderlyingType(target);
                            if (!storage.IsInteger()) throw new FormatException();
                            bool signed = storage.IsSigned();
                            ulong mask = EnumUtil.FullMask(EnumUtil.HexDigits(storage));
                            var bits = new Dictionary<ulong, FieldInfo>();
                            foreach (var name in group.Fields)
                            {
                                var field = source.GetField(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
                                if (field == null || !field.IsLiteral || field.FieldType != storage ||
                                    !(field.GetRawConstantValue() is IConvertible raw) || raw.GetType() != storage)
                                    throw new FormatException();
                                ulong bit = EnumUtil.ToUInt64(raw, signed, mask);
                                if (!EnumUtil.IsPow2(bit) || bits.ContainsKey(bit)) throw new FormatException();
                                bits.Add(bit, Enum.IsDefined(target, raw) ? null : field);
                            }
                            if (!central && document.TryGetValue(target, out var previous) &&
                                bits.Keys.Any(previous.ContainsKey)) throw new FormatException();
                            Merge(document, target, bits);
                        }
                        catch (Exception e)
                        {
                            if (!central) throw;
                            if (!(e is FormatException)) UnityEngine.Debug.LogException(e);
                        }
                    }
                }
                catch (Exception e)
                {
                    if (!(e is FormatException)) UnityEngine.Debug.LogException(e);
                    continue;
                }

                foreach (var entry in document)
                    Merge(imported, entry.Key, entry.Value);
            }

            foreach (var entry in imported)
            {
                var bits = new Dictionary<ulong, string>();
                foreach (var flag in entry.Value)
                {
                    var field = flag.Value;
                    bits.Add(flag.Key, field == null ? null : field.DeclaringType.Assembly.GetName().Name + "." + field.Name);
                }
                result.Add(entry.Key, bits);
            }
        }

        private static void Merge(FieldMap map, Type target, Dictionary<ulong, FieldInfo> bits)
        {
            if (!map.TryGetValue(target, out var existing))
                map.Add(target, bits);
            else
                foreach (var flag in bits)
                {
                    if (!existing.TryGetValue(flag.Key, out var field))
                        existing.Add(flag.Key, flag.Value);
                    else if (field == null || flag.Value == null || field.DeclaringType != flag.Value.DeclaringType ||
                        field.Name != flag.Value.Name)
                        existing[flag.Key] = null;
                }
        }

        private static Type FindType(IEnumerable<Assembly> assemblies, string assemblyName, string typeName)
        {
            Type found = null;
            foreach (var assembly in assemblies)
            {
                if (assembly.GetName().Name != assemblyName) continue;
                var type = assembly.GetType(typeName);
                if (type == null || type.Assembly != assembly || type.FullName != typeName) continue;
                if (found != null && found != type) throw new FormatException();
                found = type;
            }
            return found != null && !found.IsGenericType ? found : throw new FormatException();
        }

        private static List<Group> ReadFile(string directory, bool central)
        {
            if (string.IsNullOrEmpty(directory)) return null;
            var path = Path.Combine(directory, "MT.Flags.ini");
            if (!File.Exists(path)) return null;
            if (central) return Parse(File.ReadAllBytes(path), true);
            byte[] data;
            using (var reader = new BinaryReader(File.OpenRead(path)))
                data = reader.ReadBytes(8193);
            return Parse(data, false);
        }

        private sealed class Group
        {
            internal string AssemblyName, TypeName, TargetAssembly, TargetType;
            internal readonly List<string> Fields = new List<string>();
        }

        private static List<Group> Parse(byte[] data, bool central)
        {
            if (!central && data.Length > 8192) throw new FormatException();
            string text = Encoding.ASCII.GetString(data);
            string eol = text.IndexOf('\r') >= 0 ? "\r\n" : "\n";
            var lines = text.Split(new[] { eol }, StringSplitOptions.None)
                .Where(line => !line.StartsWith(";", StringComparison.Ordinal)).ToArray();
            int end = lines.Length - 2;
            if (end < 2 || lines[0] != "[Format]" || lines[1] != "Version=1" ||
                lines[end] != "[End]" || lines[end + 1] != "") throw new FormatException();

            const string id = "[A-Za-z_][A-Za-z0-9_]*";
            const string assembly = @"\AAssembly=" + id + "(?:[.-]" + id + @")*\z";
            const string type = @"\AType=" + id + @"(?:\." + id + @")*(?:\+" + id + @")*\z";
            int pos = 2, fields = 0;
            string Name(string pattern, int limit)
            {
                string line = lines[pos++];
                int prefixLength = line.IndexOf('=') + 1;
                if (line.Length > prefixLength + limit || !Regex.IsMatch(line, pattern)) throw new FormatException();
                return line.Substring(prefixLength);
            }

            var groups = new List<Group>();
            do
            {
                if (end - pos < 8 || (!central && groups.Count == 8) || lines[pos++] != "[Source]") throw new FormatException();
                var group = new Group { AssemblyName = Name(assembly, 64), TypeName = Name(type, 128) };
                if (lines[pos++] != "[Target]") throw new FormatException();
                group.TargetAssembly = Name(assembly, 64);
                group.TargetType = Name(type, 128);
                if (lines[pos++] != "[Flags]" || (!central && groups.Exists(other => other.AssemblyName == group.AssemblyName &&
                    other.TypeName == group.TypeName && other.TargetAssembly == group.TargetAssembly &&
                    other.TargetType == group.TargetType))) throw new FormatException();
                do
                {
                    string field = lines[pos++];
                    if ((!central && (++fields > 64 || group.Fields.Count == 32)) || field.Length > 64 ||
                        !Regex.IsMatch(field, @"\A" + id + @"\z") || group.Fields.Contains(field))
                        throw new FormatException();
                    group.Fields.Add(field);
                } while (pos < end && lines[pos] != "[Source]");
                groups.Add(group);
            } while (pos < end);
            return groups;
        }
    }
}
