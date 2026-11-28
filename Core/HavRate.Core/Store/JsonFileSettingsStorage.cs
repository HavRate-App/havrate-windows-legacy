using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace HavRate.Core.Store
{
    public sealed class JsonFileSettingsStorage : ISettingsStorage
    {
        private readonly string _filePath;
        private readonly object _syncRoot = new object();
        private readonly Dictionary<string, string> _values;

        public string FilePath { get { return _filePath; } }

        public JsonFileSettingsStorage(string filePath)
        {
            if (filePath == null) throw new ArgumentNullException(nameof(filePath));
            _filePath = filePath;
            _values = LoadFromDisk(_filePath);
        }

        public string GetString(string key)
        {
            lock (_syncRoot)
            {
                string value;
                return _values.TryGetValue(key, out value) ? value : null;
            }
        }

        public void SetString(string key, string value)
        {
            lock (_syncRoot)
            {
                _values[key] = value ?? string.Empty;
                SaveToDisk();
            }
        }

        public bool? GetBool(string key)
        {
            string raw = GetString(key);
            if (raw == null) return null;
            bool parsed;
            return bool.TryParse(raw, out parsed) ? parsed : (bool?)null;
        }

        public void SetBool(string key, bool value)
        {
            SetString(key, value ? "true" : "false");
        }

        public int? GetInt(string key)
        {
            string raw = GetString(key);
            if (raw == null) return null;
            int parsed;
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ? parsed : (int?)null;
        }

        public void SetInt(string key, int value)
        {
            SetString(key, value.ToString(CultureInfo.InvariantCulture));
        }

        private static Dictionary<string, string> LoadFromDisk(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    return new Dictionary<string, string>(StringComparer.Ordinal);
                }
                string json = File.ReadAllText(path, Encoding.UTF8);
                return SimpleJson.DeserializeStringDictionary(json);
            }
            catch
            {
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }
        }

        private void SaveToDisk()
        {
            try
            {
                string dir = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = SimpleJson.SerializeStringDictionary(_values);
                string tempPath = _filePath + ".tmp";
                File.WriteAllText(tempPath, json, new UTF8Encoding(false));

                if (File.Exists(_filePath))
                {
                    File.Copy(tempPath, _filePath, true);
                    File.Delete(tempPath);
                }
                else
                {
                    File.Move(tempPath, _filePath);
                }
            }
            catch
            {
                // Ignore disk persistence errors to keep UI responsive.
            }
        }
    }
}
