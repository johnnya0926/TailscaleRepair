// Offline WinForms checks. Never show the main form: its Shown event starts a real inspection.
// Only the language selectors are changed. No button clicks, clipboard reads or service calls.
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace LocalRepair
{
    internal static class AppTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string TestTime = "2001/02/03 04:05:06";
        private static readonly UiLanguage[] Choices = {
            UiLanguage.Traditional, UiLanguage.Simplified, UiLanguage.English
        };
        private static readonly string[] Tags = { "zh-Hant", "zh-Hans", "en" };
        private static readonly string[] Titles = {
            "Tailscale 一鍵修復工具（非官方）", "Tailscale 一键修复工具（非官方）", "Tailscale One-Click Repair (Unofficial)"
        };
        private static readonly string[][] Captions = {
            new[] { "複製結果", "使用須知", "再檢查一次", "完成" },
            new[] { "复制结果", "使用须知", "重新检查", "完成" },
            new[] { "Copy results", "Usage notes", "Check again", "Done" }
        };
        private static int checks;

        private static void Require(bool condition, string reason)
        {
            if (!condition) throw new Exception(reason);
            ++checks;
        }
        private static T Field<T>(RepairForm view, string key)
        {
            return (T)typeof(RepairForm).GetField(key, Private).GetValue(view);
        }
        private static string Summary(RepairForm view)
        {
            return (string)typeof(RepairForm).GetMethod("Summary", Private).Invoke(view, null);
        }
        private static void SelectLanguage(RepairForm view, UiLanguage lang)
        {
            var choice = (RadioButton)view.Controls["language" + lang];
            choice.Checked = true;
        }
        private static void CheckView(RepairForm view, UiLanguage lang, Display snapshot)
        {
            int i = (int)lang;
            Require(!view.Visible && !Field<Stopwatch>(view, "watch").IsRunning &&
                !Field<Timer>(view, "pulse").Enabled, "Language selection started an inspection");
            Require(Object.ReferenceEquals(view.Current, snapshot), "The result was replaced");
            Require(view.Text == Titles[i], "Incorrect title for " + lang);
            foreach (UiLanguage option in Choices)
            {
                var button = (RadioButton)view.Controls["language" + option];
                Require(button.Checked == (option == lang), "Wrong selected language: " + option);
            }
            string[] names = { "copy", "notice", "retry", "close" };
            for (int n = 0; n < names.Length; ++n)
                Require(Field<Button>(view, names[n]).Text == Captions[i][n], "Button translation: " + names[n]);
            string summary = Summary(view);
            Require(summary.Contains(UiStrings.Translate(snapshot.Title, lang)), "Missing status title");
            Require(summary.Contains(UiStrings.Translate(snapshot.Help, lang)), "Missing help");
            Require(summary.Contains(new[] { "Windows 服務", "Windows 服务", "Windows service" }[i]) &&
                    summary.Contains(new[] { "修復動作", "修复操作", "Repair action" }[i]) &&
                    summary.Contains(new[] { "Tailscale 連線", "Tailscale 连接", "Tailscale status" }[i]),
                    "Incomplete summary labels");
        }

        private static void CheckDefaults(string folder)
        {
            string[][] regions = {
                new[] { "zh-TW", "zh-HK", "zh-MO", "zh-Hant" },
                new[] { "zh-CN", "zh-SG", "zh-Hans" },
                new[] { "en-US", "en-GB", "ja-JP", "de-DE" }
            };
            foreach (UiLanguage lang in Choices)
            {
                foreach (string name in regions[(int)lang])
                    Require(LanguagePreference.Load(folder, CultureInfo.GetCultureInfo(name)) == lang,
                        "Unexpected default for " + name);
                using (var view = new RepairForm(lang, folder))
                    CheckView(view, lang, view.Current);
            }
            Require(!File.Exists(Path.Combine(folder, "language.txt")), "Initializing the form saved a preference");
        }

        private static void CheckSwitching(string folder)
        {
            using (var view = new RepairForm(UiLanguage.Traditional, folder))
            {
                var checking = new Display();
                checking.Marks[0] = Mark.Working;
                checking.Values[0] = "正在等候本機回應";
                view.Render(checking);
                foreach (UiLanguage lang in new[] { UiLanguage.English, UiLanguage.Simplified, UiLanguage.Traditional })
                {
                    SelectLanguage(view, lang);
                    CheckView(view, lang, checking);
                    Require(!view.Current.Done && checking.Marks[0] == Mark.Working &&
                        Field<string>(view, "stamp") == "", "A working check became a result");
                    Require(Summary(view).Contains(UiStrings.Translate("正在等候本機回應", lang)), "Working row");
                    Require(File.ReadAllText(Path.Combine(folder, "language.txt")) == Tags[(int)lang],
                        "Preference must contain only a language tag");
                    var fallback = CultureInfo.GetCultureInfo(lang == UiLanguage.English ? "zh-TW" : "en-US");
                    Require(LanguagePreference.Load(folder, fallback) == lang, "Choice did not persist");
                }

                foreach (string ip in new[] { "100.64.0.1", "fd7a:115c:a1e0::1" })
                {
                    var done = new Display {
                        Title = "Tailscale 連線正常",
                        Help = "服務與連線都正常。已保留目前的連線與設定。",
                        Values = new[] { "服務回應正常", "無須重啟服務", "已上線   ·   " + ip },
                        Marks = new[] { Mark.Ok, Mark.Ok, Mark.Ok },
                        Level = Mark.Ok, Done = true, ExitCode = 0
                    };
                    view.Render(done);
                    Require(!String.IsNullOrEmpty(Field<string>(view, "stamp")), "Completion time not set");
                    // Use an unmistakable timestamp so that a same-second redraw cannot conceal an update.
                    typeof(RepairForm).GetField("stamp", Private).SetValue(view, TestTime);
                    foreach (UiLanguage lang in new[] { UiLanguage.Simplified, UiLanguage.English, UiLanguage.Traditional })
                    {
                        SelectLanguage(view, lang);
                        CheckView(view, lang, done);
                        string summary = Summary(view);
                        Require(done.Done && done.ExitCode == 0 && done.Values[2] == "已上線   ·   " + ip,
                            "The completed result was modified");
                        Require(Field<string>(view, "stamp") == TestTime && summary.Contains(TestTime),
                            "The result time changed or disappeared");
                        Require(view.AccessibleDescription.Contains(ip) && !summary.Contains(ip) &&
                            !summary.Contains("·") && summary.Contains(UiStrings.Translate("已上線", lang)),
                            "Address handling in the displayed or copied result");
                    }
                }
            }
        }

        private static void CheckFallback(string folder, string path)
        {
            CultureInfo locale = CultureInfo.GetCultureInfo("zh-CN");
            foreach (string data in new[] { "", "unknown", "en\nzh-Hant", "en" + new string(' ', 40) })
            {
                File.WriteAllText(path, data);
                Require(LanguagePreference.Load(folder, locale) == UiLanguage.Simplified, "Invalid tag accepted");
            }
            Require(!LanguagePreference.Save(null, UiLanguage.Traditional) &&
                LanguagePreference.Load(null, locale) == UiLanguage.Simplified, "Missing profile");
            File.WriteAllText(path, "zh-Hant");
            // Lock the fixture instead of changing permissions on any real profile.
            using (var locked = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Require(!LanguagePreference.Save(folder, UiLanguage.English), "Unexpected write to locked file");
                UiLanguage initial = LanguagePreference.Load(folder, locale);
                Require(initial == UiLanguage.Simplified, "Locked preference ignored the system language");
                using (var view = new RepairForm(initial, folder))
                {
                    Display original = view.Current;
                    SelectLanguage(view, UiLanguage.English);
                    CheckView(view, UiLanguage.English, original);
                }
            }
            Require(File.ReadAllText(path) == "zh-Hant", "Locked preference was overwritten");
        }

        [STAThread]
        public static int Main()
        {
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "app-language-test-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(folder, "language.txt");
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Directory.CreateDirectory(folder);
                CheckDefaults(folder);
                CheckSwitching(folder);
                CheckFallback(folder, path);
                Console.WriteLine("PASS  {0} offline language, preference, form and privacy checks.", checks);
                return 0;
            }
            catch (Exception e) { Console.Error.WriteLine("FAIL  " + e.Message); return 1; }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
                if (Directory.Exists(folder)) Directory.Delete(folder, false);
            }
        }
    }
}
