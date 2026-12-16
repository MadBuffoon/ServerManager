using System.Text;

namespace ServerManager
{
    // Reads Pal\Saved\Config\WindowsServer\PalWorldSettings.ini next to a Palworld server exe.
    // The interesting values sit inside one long OptionSettings=(...) line.
    internal static class PalWorldSettings
    {
        internal sealed class Values
        {
            public string Path { get; init; } = string.Empty;
            public bool? RestEnabled { get; init; }
            public int? RestPort { get; init; }
            public string? AdminPassword { get; init; }
        }

        public static string? Find(string? exePath)
        {
            string? dir = string.IsNullOrWhiteSpace(exePath) ? null : Path.GetDirectoryName(exePath);
            for (int i = 0; i < 6 && !string.IsNullOrEmpty(dir); i++)
            {
                string candidate = Path.Combine(dir, "Pal", "Saved", "Config", "WindowsServer", "PalWorldSettings.ini");
                if (File.Exists(candidate))
                    return candidate;
                dir = Path.GetDirectoryName(dir);
            }

            return null;
        }

        public static Values? Read(string? exePath)
        {
            string? path = Find(exePath);
            if (path == null)
                return null;

            string text;
            try
            {
                text = File.ReadAllText(path);
            }
            catch (Exception)
            {
                return new Values { Path = path };
            }

            int start = text.IndexOf("OptionSettings=(", StringComparison.OrdinalIgnoreCase);
            if (start < 0)
                return new Values { Path = path };

            start += "OptionSettings=(".Length;
            int end = text.LastIndexOf(')');
            if (end < start)
                return new Values { Path = path };

            bool? enabled = null;
            int? port = null;
            string? password = null;
            foreach ((string key, string value) in SplitPairs(text[start..end]))
            {
                if (key.Equals("RESTAPIEnabled", StringComparison.OrdinalIgnoreCase))
                    enabled = value.Equals("True", StringComparison.OrdinalIgnoreCase);
                else if (key.Equals("RESTAPIPort", StringComparison.OrdinalIgnoreCase) && int.TryParse(value, out int parsed))
                    port = parsed;
                else if (key.Equals("AdminPassword", StringComparison.OrdinalIgnoreCase))
                    password = value;
            }

            return new Values { Path = path, RestEnabled = enabled, RestPort = port, AdminPassword = password };
        }

        // A clear sentence when the ini itself says the API is off. Null when we cannot tell.
        public static string? DisabledMessage(string? exePath)
        {
            Values? values = Read(exePath);
            if (values?.RestEnabled == false)
                return "Palworld REST API is turned off in " + values.Path + " (RESTAPIEnabled=False). Set RESTAPIEnabled=True, restart the game server, then try again.";
            return null;
        }

        private static IEnumerable<(string key, string value)> SplitPairs(string inner)
        {
            var current = new StringBuilder();
            bool inQuotes = false;
            foreach (char c in inner)
            {
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                    continue;
                }

                if (c == ',' && !inQuotes)
                {
                    if (TryPair(current.ToString(), out string key, out string value))
                        yield return (key, value);
                    current.Clear();
                    continue;
                }

                current.Append(c);
            }

            if (TryPair(current.ToString(), out string lastKey, out string lastValue))
                yield return (lastKey, lastValue);
        }

        private static bool TryPair(string item, out string key, out string value)
        {
            key = string.Empty;
            value = string.Empty;
            int eq = item.IndexOf('=');
            if (eq <= 0)
                return false;
            key = item[..eq].Trim();
            value = item[(eq + 1)..].Trim();
            return key.Length > 0;
        }
    }
}
