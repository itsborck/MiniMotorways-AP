using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

namespace APMenu
{
    public partial class Menu
    {
        private Text debugButton;
        private Text debugStatus;

        private void BuildDebugMenu(Transform card)
        {
            debugButton = ButtonAt(card, "Enable Debug", 0, -216, 162, ink, Color.white, ToggleDebug);
            debugButton.fontSize = 17;
            debugStatus = Label(card, "", 14, 0, -254, 460, 24, ink);
            debugStatus.alignment = TextAnchor.MiddleCenter;
            RefreshDebugButton();
        }

        private void RefreshDebugButton()
        {
            debugButton.text = APLog.Enabled
                ? "Export Logs"
                : "Enable Debug";

            var background = debugButton.transform.parent.GetComponent<Image>();

            if (background != null)
            {
                background.color = APLog.Enabled
                    ? new Color(0.95f, 0.65f, 0.25f)
                    : ink;
            }

            debugButton.color = APLog.Enabled
                ? ink
                : Color.white;
        }

        private void ToggleDebug()
        {
            if (!APLog.Enabled)
            {
                APLog.Enable();

                debugStatus.text = "Debug enabled. Reproduce the issue, then export.";

                RefreshDebugButton();
                return;
            }

            ExportDebugLogs();
        }

        private void ExportDebugLogs()
        {
            try
            {
                string gameDirectory =
                    Path.GetDirectoryName(Application.dataPath);

                string logPath = Path.Combine(
                    gameDirectory,
                    "MelonLoader",
                    "Latest.log"
                );

                if (!File.Exists(logPath))
                {
                    debugStatus.text = "MelonLoader log not found.";
                    MelonLogger.Warning("[AP DEBUG] Latest.log not found.");
                    return;
                }

                string desktop = Environment.GetFolderPath(
                    Environment.SpecialFolder.DesktopDirectory
                );

                if (string.IsNullOrEmpty(desktop) ||
                    !Directory.Exists(desktop))
                {
                    debugStatus.text = "Desktop folder unavailable.";
                    return;
                }

                string timestamp =
                    DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff");

                string fileName =
                    $"MiniMotorwaysAP_Debug_{timestamp}.log";

                string exportPath =
                    Path.Combine(desktop, fileName);

                var report = new StringBuilder();

                report.AppendLine("Mini Motorways Archipelago");
                report.AppendLine("Diagnostic Report");
                report.AppendLine("==============================");
                report.AppendLine($"Generated: {DateTime.Now}");
                report.AppendLine($"Game: {Application.version}");
                report.AppendLine($"Unity: {Application.unityVersion}");
                report.AppendLine($"OS: {Environment.OSVersion}");
                report.AppendLine($"Client running: {Bridge.child != null}");
                report.AppendLine("==============================");
                report.AppendLine();

                using (var stream = new FileStream(
                    logPath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete))
                using (var reader = new StreamReader(stream))
                {
                    string line;

                    while ((line = reader.ReadLine()) != null)
                    {
                        report.AppendLine(SanitizeLog(line));
                    }
                }

                File.WriteAllText(
                    exportPath,
                    report.ToString(),
                    Encoding.UTF8
                );

                MelonLogger.Msg("[AP DEBUG] Diagnostic report exported.");

                APLog.Disable();

                debugStatus.text = "Debug log saved to your Desktop.";

                RefreshDebugButton();
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP DEBUG] Export failed: " + ex.Message
                );

                debugStatus.text = "Export failed. Click to retry.";
            }
        }

        private static string SanitizeLog(string line)
        {
            // Hide Windows profile names.
            line = Regex.Replace(
                line,
                @"(?i)([a-z]:\\Users\\)[^\\]+",
                "$1[REDACTED]"
            );

            // Hide common password and token fields.
            line = Regex.Replace(
                line,
                @"(?i)(password|token|authorization)\s*[:=]\s*.*",
                "$1=[REDACTED]"
            );

            // Hide Steam account IDs.
            line = Regex.Replace(
                line,
                @"\b7656119\d{10}\b",
                "[STEAM_ID]"
            );

            return line;
        }
    }
}