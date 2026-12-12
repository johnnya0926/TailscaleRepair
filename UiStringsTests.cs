// Run from the source directory. All samples are synthetic and stay in memory.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace LocalRepair
{
    internal static class UiStringsTests
    {
        private static int samples;

        private static void Require(bool passed, string reason)
        {
            if (!passed) throw new Exception(reason);
        }

        private static void Example(string original, string simplified, string english)
        {
            Require(UiStrings.Translate(original, UiLanguage.Traditional) == original, "Traditional: " + original);
            Require(UiStrings.Translate(original, UiLanguage.Simplified) == simplified, "Simplified: " + original);
            Require(UiStrings.Translate(original, UiLanguage.English) == english, "English: " + original);
            ++samples;
        }

        private static int CheckEngineText()
        {
            var original = File.ReadAllText("Engine.cs", Encoding.UTF8);
            // Treat a warning count as a single sample rather than two partial strings.
            string source = original.Replace("\" + p.Alerts + \"", "2");
            var labels = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match literal in Regex.Matches(source, "\"((?:\\\\.|[^\"\\\\\\r\\n])*)\""))
            {
                string label = Regex.Unescape(literal.Groups[1].Value);
                if (Regex.IsMatch(label, @"[\u3400-\u9fff]")) labels.Add(label);
            }
            Require(labels.Count >= 80 && labels.Contains("已上線，另有 2 項提醒"),
                "Engine source coverage is incomplete. Check the display text extraction.");
            foreach (string label in labels)
            {
                string english = UiStrings.Translate(label, UiLanguage.English);
                string simplified = UiStrings.Translate(label, UiLanguage.Simplified);
                Require(UiStrings.Translate(label, UiLanguage.Traditional) == label, "Original changed: " + label);
                Require(!String.IsNullOrWhiteSpace(english) && !Regex.IsMatch(english, @"[\u3400-\u9fff]"),
                    "Missing English translation: " + label);
                Require(!String.IsNullOrWhiteSpace(simplified) && simplified != label &&
                    Regex.IsMatch(simplified, @"[\u3400-\u9fff]"), "Missing Simplified translation: " + label);
                Require(english.Length <= 120, "Long English help: " + english);
            }
            return labels.Count;
        }

        public static int Main()
        {
            try
            {
                int count = CheckEngineText();
                Example("無法完成檢查", "无法完成检查", "Could not finish the check");
                Example("請關閉本工具，稍後重新開啟。", "请关闭本工具，稍后重新打开。", "Close this tool and open it again later.");
                Example("準備修復 Tailscale", "准备修复 Tailscale", "Ready to repair Tailscale");
                Example("Tailscale 連線正常", "Tailscale 连接正常", "Tailscale is online");
                Example("Tailscale 已恢復連線", "Tailscale 已恢复连接", "Connection restored");
                Example("Tailscale 尚未連線", "Tailscale 尚未连接", "Tailscale is disconnected");
                Example("已保留服務現況", "已保留当前服务状态", "Service left unchanged");
                Example("已上線", "已上线", "Online");
                Example("已上線   ·   ", "已上线", "Online");
                Example("已上線   ·   100.64.0.1", "已上线   ·   100.64.0.1", "Online   ·   100.64.0.1");
                Example("已上線   ·   fd7a:115c:a1e0::1", "已上线   ·   fd7a:115c:a1e0::1", "Online   ·   fd7a:115c:a1e0::1");
                Example("已上線，另有 1 項提醒", "已上线，另有 1 项提醒", "Online with 1 warning");
                Example("已上線，另有 2 項提醒", "已上线，另有 2 项提醒", "Online with 2 warnings");
                Example("已上線，另有 12 項提醒", "已上线，另有 12 项提醒", "Online with 12 warnings");
                Example("已上線，另有 0 項提醒", "已上线，另有 0 项提醒", "Online with 0 warnings");
                Example(null, null, null);
                Example("", "", "");
                Example("unknown", "unknown", "unknown");
                Console.WriteLine("PASS  {0} distinct Engine strings and {1} examples in all three languages.", count, samples);
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine("FAIL  " + ex.Message); return 1; }
        }
    }
}
