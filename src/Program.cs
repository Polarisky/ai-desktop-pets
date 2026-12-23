using System;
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

            // Headless preview export mode for visual verification
            if (args != null && args.Length >= 2 && string.Equals(args[0], "--render-preview", StringComparison.OrdinalIgnoreCase))
            {
                MainWindow.RenderPreviewSheet(args[1]);
                return 0;
            }

            // Headless Soda Music SMTC self-test (writes snapshot text to file)
            if (args != null && args.Length >= 2 && string.Equals(args[0], "--check-music", StringComparison.OrdinalIgnoreCase))
            {
                using (var mm = new MusicMonitor())
                {
                    mm.Start();
                    Thread.Sleep(1200);
                    var snap = mm.GetSnapshot();
                    System.IO.File.WriteAllText(args[1],
                        string.Format("HasSession={0} | IsPlaying={1} | Player={2} | App={3} | Track={4}",
                            snap.HasSession, snap.IsPlaying, snap.PlayerKind, snap.AppName, snap.DisplayTrack),
                        System.Text.Encoding.UTF8);
                }
                return 0;
            }

            // Headless state monitor self-test (verifies real-time Antigravity & Codex detection!)
            if (args != null && args.Length >= 2 && string.Equals(args[0], "--check-state", StringComparison.OrdinalIgnoreCase))
            {
                using (var sm = new StateMonitor(0))
                {
                    sm.Start();
                    Thread.Sleep(1800);
                    AgentSnapshot agy, codex;
                    sm.GetSnapshots(out agy, out codex);
                    System.IO.File.WriteAllText(args[1],
                        string.Format("AGY: Activity={0} Proc={1} Ch={2} Last={3}\nCODEX: Activity={4} Proc={5} Ch={6} Last={7}",
                            agy.Activity, agy.ProcessRunning, agy.Channel, agy.LastEventLabel,
                            codex.Activity, codex.ProcessRunning, codex.Channel, codex.LastEventLabel),
                        System.Text.Encoding.UTF8);
                }
                return 0;
            }

            bool createdNew;
            using (var mutex = new Mutex(true, @"Local\AiDesktopPets_SingleInstance_v1", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show(
                        "AI 桌宠已经在运行啦！请查看右下角系统托盘图标。",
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
                    e.Handled = true;
                };

                var win = new MainWindow();
                app.Run(win);
            }

            return 0;
        }
    }
}
