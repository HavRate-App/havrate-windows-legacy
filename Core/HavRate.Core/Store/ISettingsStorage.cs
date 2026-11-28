using System;
using System.Collections.Generic;
using System.Globalization;

namespace HavRate.Core.Store
{
    public interface ISettingsStorage
    {
        string GetString(string key);
        void SetString(string key, string value);
        bool? GetBool(string key);
        void SetBool(string key, bool value);
        int? GetInt(string key);
        void SetInt(string key, int value);
    }

    public sealed class InMemorySettingsStorage : ISettingsStorage
    {
        private readonly Dictionary<string, string> _data = new Dictionary<string, string>(StringComparer.Ordinal);

        public string GetString(string key)
        {
            string value;
            return _data.TryGetValue(key, out value) ? value : null;
        }

        public void SetString(string key, string value)
        {
            _data[key] = value ?? string.Empty;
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
            _data[key] = value ? "true" : "false";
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
            _data[key] = value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
