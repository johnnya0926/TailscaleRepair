using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace LocalRepair
{
    internal enum UiLanguage { Traditional, Simplified, English }

    internal static class LanguagePreference
    {
        internal static UiLanguage FromCulture(CultureInfo ui)
        {
            if (ui.TwoLetterISOLanguageName != "zh") return UiLanguage.English;
            for (CultureInfo current = ui; current.Name.Length > 0; current = current.Parent)
            {
                switch (current.Name.ToLowerInvariant())
                {
                    case "zh-hans": case "zh-chs": case "zh-cn": case "zh-sg":
                        return UiLanguage.Simplified;
                    case "zh-hant": case "zh-cht": case "zh-tw": case "zh-hk": case "zh-mo":
                        return UiLanguage.Traditional;
                }
            }
            return UiLanguage.Traditional;
        }

        internal static string Folder
        {
            get
            {
                try
                {
                    string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    if (!String.IsNullOrWhiteSpace(root)) return Path.Combine(root, "TailscaleRepair");
                }
                catch (Exception) { }
                return null;
            }
        }

        internal static UiLanguage Load(string folder, CultureInfo ui)
        {
            UiLanguage fallback = FromCulture(ui);
            if (String.IsNullOrEmpty(folder)) return fallback;
            try
            {
                using (var file = File.OpenRead(Path.Combine(folder, "language.txt")))
                {
                    if (file.Length > 32) return fallback;
                    using (var reader = new StreamReader(file, Encoding.UTF8))
                    {
                        switch (reader.ReadToEnd().Trim())
                        {
                            case "zh-Hant": return UiLanguage.Traditional;
                            case "zh-Hans": return UiLanguage.Simplified;
                            case "en": return UiLanguage.English;
                        }
                    }
                }
            }
            catch (Exception) { }
            return fallback;
        }

        // Save only the selected language. A read-only profile still allows switching in memory.
        internal static bool Save(string folder, UiLanguage value)
        {
            if (String.IsNullOrEmpty(folder)) return false;
            try
            {
                var path = Path.Combine(folder, "language.txt");
                Directory.CreateDirectory(folder);
                if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0) return false;
                if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return false;
                var tag = value == UiLanguage.English ? "en" : value == UiLanguage.Simplified ? "zh-Hans" : "zh-Hant";
                File.WriteAllText(path, tag, new UTF8Encoding(false));
                return true;
            }
            catch (Exception) { return false; }
        }
    }
}
