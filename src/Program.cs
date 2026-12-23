using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace AiDesktopPets
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            // Tiny pixel-art stage does not need D3D9 GPU driver contexts (saves ~140MB+ RAM on Windows!)
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

            // Global crash guard so startup or runtime errors NEVER silently vanish!
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                WriteCrashLog("AppDomain.UnhandledException", e.ExceptionObject as Exception);
            };

            try
            {
                // Headless preview export mode for visual verification & CI smoke test
                if (args != null && args.Length >= 2 && string.Equals(args[0], "--render-preview", StringComparison.OrdinalIgnoreCase))
                {
                    MainWindow.RenderPreviewSheet(args[1]);
                    return 0;
                }

                // Headless animated GIF generator for README / docs showcase
                if (args != null && args.Length >= 2 && string.Equals(args[0], "--render-gifs", StringComparison.OrdinalIgnoreCase))
                {
                    MainWindow.RenderDemoGifs(args[1]);
                    return 0;
                }

                // Headless Music SMTC self-test
                if (args != null && args.Length >= 2 && string.Equals(args[0], "--check-music", StringComparison.OrdinalIgnoreCase))
                {
                    using (var mm = new MusicMonitor())
                    {
                        mm.Start();
                        Thread.Sleep(1200);
                        var snap = mm.GetSnapshot();
                        File.WriteAllText(args[1],
                            string.Format("HasSession={0} | IsPlaying={1} | Player={2} | App={3} | Track={4}",
                                snap.HasSession, snap.IsPlaying, snap.PlayerKind, snap.AppName, snap.DisplayTrack),
                            Encoding.UTF8);
                    }
                    return 0;
                }

                // Headless state monitor self-test (verifies Antigravity, Codex, Claude Code & DeepSeekHarness detection!)
                if (args != null && args.Length >= 2 && string.Equals(args[0], "--check-state", StringComparison.OrdinalIgnoreCase))
                {
                    using (var sm = new StateMonitor(0))
                    {
                        sm.Start();
                        Thread.Sleep(1800);
                        AgentSnapshot agy, codex, claude, deepseek;
                        sm.GetAllSnapshots(out agy, out codex, out claude, out deepseek);
                        File.WriteAllText(args[1],
                            string.Format(
                                "AGY: Activity={0} Proc={1} Ch={2} Last={3}\nCODEX: Activity={4} Proc={5} Ch={6} Last={7}\nCLAUDE: Activity={8} Proc={9} Ch={10} Last={11}\nDEEPSEEK: Activity={12} Proc={13} Ch={14} Last={15}",
                                agy.Activity, agy.ProcessRunning, agy.Channel, agy.LastEventLabel,
                                codex.Activity, codex.ProcessRunning, codex.Channel, codex.LastEventLabel,
                                claude.Activity, claude.ProcessRunning, claude.Channel, claude.LastEventLabel,
                                deepseek.Activity, deepseek.ProcessRunning, deepseek.Channel, deepseek.LastEventLabel),
                            Encoding.UTF8);
                    }
                    return 0;
                }

                var preloadSettings = AppSettings.Load();
                L10n.Apply((AppLanguage)preloadSettings.LanguageMode);

                bool createdNew;
                using (var mutex = new Mutex(true, @"Local\AiDesktopPets_SingleInstance_v1", out createdNew))
                {
                    if (!createdNew)
                    {
                        MessageBox.Show(
                            L10n.T(
                                "AI 桌宠已经在运行啦！请查看右下角系统托盘图标。",
                                "AI Desktop Pets is already running! Check the system tray icon."),
                            "AI Desktop Pets",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                        return 0;
                    }

                    var app = new Application
                    {
                        ShutdownMode = ShutdownMode.OnMainWindowClose
                    };
                    app.DispatcherUnhandledException += (s, e) =>
                    {
                        WriteCrashLog("DispatcherUnhandledException", e.Exception);
                        e.Handled = true;
                    };

                    var win = new MainWindow();
                    app.Run(win);
                }
            }
            catch (Exception ex)
            {
                string logPath = WriteCrashLog("StartupCrash", ex);
                try
                {
                    MessageBox.Show(
                        L10n.T(
                            "AI 桌宠启动遇到意外错误：\n" + ex.Message + "\n\n已保存诊断日志到：\n" + logPath + "\n\n欢迎将日志反馈到 GitHub Issues。",
                            "AI Desktop Pets encountered a startup error:\n" + ex.Message + "\n\nCrash log saved to:\n" + logPath),
                        "AI Desktop Pets v" + AppMeta.Version,
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
                catch { }
                return 1;
            }

            return 0;
        }

        private static string WriteCrashLog(string phase, Exception ex)
        {
            string logPath = "";
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "AiDesktopPets");
                Directory.CreateDirectory(dir);
                logPath = Path.Combine(dir, "crash.log");

                var sb = new StringBuilder();
                sb.AppendLine("=== AI Desktop Pets v" + AppMeta.Version + " Crash Report ===");
                sb.AppendLine("TimeUtc: " + DateTime.UtcNow.ToString("O"));
                sb.AppendLine("Phase:   " + phase);
                sb.AppendLine("OS:      " + Environment.OSVersion + " (64-bit=" + Environment.Is64BitOperatingSystem + ")");
                sb.AppendLine("CLR:     " + Environment.Version);
                sb.AppendLine(ex != null ? ex.ToString() : "(no exception object)");
                sb.AppendLine();
                File.WriteAllText(logPath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
            return logPath;
        }
    }
}
