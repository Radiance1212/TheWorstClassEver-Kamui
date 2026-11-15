using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace BepInEx.Logging
{
    public class ManualLogSource
    {
        private readonly Action<string> _write;

        public ManualLogSource(Action<string> write)
        {
            _write = write;
        }

        public void LogInfo(object data) => _write?.Invoke("[Info] " + data);
        public void LogWarning(object data) => _write?.Invoke("[Warning] " + data);
        public void LogError(object data) => _write?.Invoke("[Error] " + data);
    }
}

namespace BepInEx
{
    public static class Paths
    {
        public static string PluginPath = "";
    }
}

namespace BepInEx.Configuration
{
    public class ConfigEntry<T>
    {
        private T _value;
        private readonly Action<T> _changed;

        public ConfigEntry(T value, Action<T> changed)
        {
            _value = value;
            _changed = changed;
        }

        public T Value
        {
            get => _value;
            set
            {
                _value = value;
                _changed?.Invoke(value);
            }
        }
    }

    public class ConfigFile
    {
        private readonly string _path;
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public ConfigFile(string path)
        {
            _path = path;
            Load();
        }

        public ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, string description = null)
        {
            string full = section + "." + key;
            T value = defaultValue;
            if (_values.TryGetValue(full, out string raw))
            {
                try { value = (T)Parse(raw, typeof(T)); }
                catch { value = defaultValue; }
            }

            return new ConfigEntry<T>(value, v =>
            {
                _values[full] = Format(v);
                Save();
            });
        }

        private void Load()
        {
            try
            {
                if (!File.Exists(_path)) return;

                string section = "";
                foreach (string line in File.ReadAllLines(_path))
                {
                    string t = line.Trim();
                    if (t.Length == 0 || t.StartsWith("#") || t.StartsWith(";")) continue;

                    if (t.StartsWith("[") && t.EndsWith("]"))
                    {
                        section = t.Substring(1, t.Length - 2).Trim();
                        continue;
                    }

                    int eq = t.IndexOf('=');
                    if (eq <= 0) continue;

                    string key = t.Substring(0, eq).Trim();
                    string val = t.Substring(eq + 1).Trim();
                    _values[section + "." + key] = val;
                }
            }
            catch
            {
                // A broken config must never stop the mod from loading.
            }
        }

        public void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                var sections = new SortedDictionary<string, List<KeyValuePair<string, string>>>(StringComparer.OrdinalIgnoreCase);
                foreach (var kv in _values)
                {
                    int dot = kv.Key.IndexOf('.');
                    if (dot <= 0) continue;
                    string section = kv.Key.Substring(0, dot);
                    string key = kv.Key.Substring(dot + 1);

                    if (!sections.TryGetValue(section, out var list))
                    {
                        list = new List<KeyValuePair<string, string>>();
                        sections[section] = list;
                    }
                    list.Add(new KeyValuePair<string, string>(key, kv.Value));
                }

                using (var w = new StreamWriter(_path, false))
                {
                    foreach (var section in sections)
                    {
                        w.WriteLine("[" + section.Key + "]");
                        foreach (var kv in section.Value) w.WriteLine(kv.Key + " = " + kv.Value);
                        w.WriteLine();
                    }
                }
            }
            catch
            {
                // Read-only folders are fine: values still live in memory.
            }
        }

        private static string Format(object value)
        {
            if (value is bool b) return b ? "true" : "false";
            if (value is float f) return f.ToString("0.###", CultureInfo.InvariantCulture);
            if (value is double d) return d.ToString("0.###", CultureInfo.InvariantCulture);
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static object Parse(string raw, Type type)
        {
            if (type == typeof(string)) return raw;
            if (type == typeof(bool)) return bool.Parse(raw);
            if (type == typeof(int)) return int.Parse(raw, CultureInfo.InvariantCulture);
            if (type == typeof(float)) return float.Parse(raw, CultureInfo.InvariantCulture);
            if (type == typeof(double)) return double.Parse(raw, CultureInfo.InvariantCulture);
            if (type.IsEnum) return Enum.Parse(type, raw, true);
            return Convert.ChangeType(raw, type, CultureInfo.InvariantCulture);
        }
    }
}

namespace PerfectVanish
{
    internal static class Plugin
    {
        public const string Guid = "com.deepseek.perfectvanish";
        public static BepInEx.Logging.ManualLogSource Log;
    }
}
