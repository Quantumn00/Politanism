using System;

namespace Politanism.Core
{
    /// <summary>Optional command line: <c>--page editor</c>, <c>--theme sakura</c>.</summary>
    public sealed class StartupOptions
    {
        public int Page;
        public string Theme;

        public static StartupOptions Parse(string[] args)
        {
            StartupOptions options = new StartupOptions();
            if (args == null) return options;

            for (int i = 0; i < args.Length; i++)
            {
                string key = (args[i] ?? string.Empty).Trim().ToLowerInvariant();
                string value = i + 1 < args.Length ? args[i + 1] : null;

                if (string.Equals(key, "--page", StringComparison.Ordinal) ||
                    string.Equals(key, "-page", StringComparison.Ordinal))
                {
                    if (value != null)
                    {
                        options.Page = PageIndex(value);
                        i++;
                    }
                }
                else if (string.Equals(key, "--theme", StringComparison.Ordinal) ||
                         string.Equals(key, "-theme", StringComparison.Ordinal))
                {
                    if (value != null)
                    {
                        options.Theme = value;
                        i++;
                    }
                }
            }

            return options;
        }

        public static int PageIndex(string name)
        {
            string key = (name ?? string.Empty).Trim().ToLowerInvariant();
            switch (key)
            {
                case "home": return 0;
                case "editor":
                case "scripts": return 1;
                case "console": return 2;
                case "settings":
                case "theme": return 3;
            }

            int parsed;
            if (int.TryParse(key, out parsed) && parsed >= 0 && parsed <= 3) return parsed;
            return 0;
        }
    }
}
