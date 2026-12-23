using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace AiDesktopPets
{
    /// <summary>
    /// Sleek on-demand Obsidian-themed Health, Diagnostics &amp; Daily Work Stats window.
    /// Instantiated only when opened and fully closed/collected afterward (0 MB overhead when closed!).
    /// </summary>
    public class StatsWindow : Window
    {
        public StatsWindow(
            DailyStats stats,
            AgentSnapshot agy,
            AgentSnapshot codex,
            AgentSnapshot claude,
            AgentSnapshot deepseek,
            MusicSnapshot music,
            StateMonitor monitor,
            AppSettings settings,
            Action onInstallHooks,
            Action onTrimMemory,
            Action onCheckUpdate)
        {
            Title = L10n.T("AI 桌宠 · 今日战报与健康体检", "AI Desktop Pets · Daily Stats & Diagnostics");
            Width = 392;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;

            var outer = new Border
            {
                CornerRadius = new CornerRadius(14),
                Background = new SolidColorBrush(Color.FromArgb(244, 18, 21, 33)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(190, 152, 134, 240)),
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(8)
            };

            var root = new StackPanel();
            outer.Child = root;

            // Draggable Header
            var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleStack = new StackPanel();
            titleStack.Children.Add(new TextBlock
            {
                Text = L10n.T("AI 桌宠 · 今日战报与健康体检", "AI Desktop Pets · Stats & Diagnostics"),
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = "v" + AppMeta.Version + " Portable · " + L10n.T("统计日期 ", "Date ") + stats.DateKey,
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 10.5,
                Foreground = new SolidColorBrush(Color.FromRgb(150, 160, 192)),
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(titleStack, 0);
            headerGrid.Children.Add(titleStack);

            var closeBtn = MakeButton("✕", Color.FromRgb(54, 58, 82), Colors.White, 26, 24);
            closeBtn.Click += (s, e) => Close();
            Grid.SetColumn(closeBtn, 1);
            headerGrid.Children.Add(closeBtn);

            headerGrid.MouseLeftButtonDown += (s, e) => { try { DragMove(); } catch { } };
            root.Children.Add(headerGrid);

            // Section 1: Daily AI Work Stats
            root.Children.Add(SectionLabel(L10n.T("⚔️ 今日 AI 协作战报", "⚔️ Daily AI Activity")));
            var statsCard = MakeCard();
            var statsStack = new StackPanel();
            statsCard.Child = statsStack;
            statsStack.Children.Add(MetricRow(
                L10n.T("🐱 Antigravity 紫猫", "🐱 Antigravity Cat"),
                L10n.FormatDuration(stats.AgyWorkSeconds) + L10n.T("  (" + stats.AgyCompletedCount + " 次完成)", "  (" + stats.AgyCompletedCount + " done)"),
                Color.FromRgb(186, 164, 255)));
            statsStack.Children.Add(MetricRow(
                L10n.T("🐉 Codex 白龙", "🐉 Codex Dragon"),
                L10n.FormatDuration(stats.CodexWorkSeconds) + L10n.T("  (" + stats.CodexCompletedCount + " 次完成)", "  (" + stats.CodexCompletedCount + " done)"),
                Color.FromRgb(255, 214, 118)));
            statsStack.Children.Add(MetricRow(
                L10n.T("🦀 Claude 小螃蟹", "🦀 Claude Crab"),
                L10n.FormatDuration(stats.ClaudeWorkSeconds) + L10n.T("  (" + stats.ClaudeCompletedCount + " 次完成)", "  (" + stats.ClaudeCompletedCount + " done)"),
                Color.FromRgb(255, 152, 118)));
            statsStack.Children.Add(MetricRow(
                L10n.T("🐋 DeepSeek 蓝鲸", "🐋 DeepSeek Whale"),
                L10n.FormatDuration(stats.DeepSeekWorkSeconds) + L10n.T("  (" + stats.DeepSeekCompletedCount + " 次完成)", "  (" + stats.DeepSeekCompletedCount + " done)"),
                Color.FromRgb(118, 196, 255)));
            statsStack.Children.Add(MetricRow(
                L10n.T("🔥 双核并肩作战时长", "🔥 Co-Op Synergy Time"),
                L10n.FormatDuration(stats.DualSynergySeconds),
                Color.FromRgb(94, 234, 212)));
            statsStack.Children.Add(MetricRow(
                L10n.T("👾 消灭 Bug / 🚀 发射火箭", "👾 Bugs Fixed / 🚀 Rockets"),
                L10n.T(stats.BugsDefeated + " 只  ·  " + stats.RocketsLaunched + " 枚", stats.BugsDefeated + " bugs  ·  " + stats.RocketsLaunched + " launches"),
                Color.FromRgb(255, 168, 198)));
            statsStack.Children.Add(MetricRow(
                L10n.T("💖 摸头互动 / 🍓 投喂零食", "💖 Head Pats / 🍓 Snacks Fed"),
                L10n.T(stats.HeadPats + " 次  ·  " + stats.SnacksFed + " 次", stats.HeadPats + " pats  ·  " + stats.SnacksFed + " snacks"),
                Color.FromRgb(255, 182, 164)));
            root.Children.Add(statsCard);

            // Section 2: Program Health Diagnostics
            root.Children.Add(SectionLabel(L10n.T("💚 程序健康与通道体检", "💚 Health & Channel Diagnostics")));
            var healthCard = MakeCard();
            var healthStack = new StackPanel();
            healthCard.Child = healthStack;

            double privMb = 0, wsMb = 0;
            try
            {
                using (var p = Process.GetCurrentProcess())
                {
                    privMb = Math.Round(p.PrivateMemorySize64 / (1024.0 * 1024.0), 1);
                    wsMb = Math.Round(p.WorkingSet64 / (1024.0 * 1024.0), 1);
                }
            }
            catch { }

            string memLabel = L10n.T(privMb + " MB 私有 / " + wsMb + " MB 工作集", privMb + " MB Private / " + wsMb + " MB WS");
            var memRow = MetricRow(L10n.T("🧠 内存占用 (SoftwareOnly)", "🧠 Memory (SoftwareOnly)"), memLabel, Color.FromRgb(118, 236, 168));
            healthStack.Children.Add(memRow);
            healthStack.Children.Add(MetricRow(
                L10n.T("📡 Hooks UDP 通道", "📡 Hooks UDP Channel"),
                monitor.UdpBoundSuccessfully
                    ? L10n.T("正常 (已收 " + monitor.HookPacketsReceived + " 条)", "OK (" + monitor.HookPacketsReceived + " events)")
                    : L10n.T("日志兜底 (端口被占)", "Log Fallback (Port busy)"),
                Color.FromRgb(166, 206, 255)));
            healthStack.Children.Add(MetricRow(
                L10n.T("🐱/🐉/🦀/🐋 监听通道", "🐱/🐉/🦀/🐋 Channels"),
                string.Format("🐱{0} 🐉{1} 🦀{2} 🐋{3}", agy.Channel, codex.Channel, claude.Channel, deepseek.Channel),
                Color.FromRgb(210, 218, 238)));
            healthStack.Children.Add(MetricRow(
                L10n.T("🎵 音乐联动 (SMTC)", "🎵 Music (SMTC)"),
                music.IsAppRunning
                    ? (music.AppName + (music.IsPlaying ? L10n.T(" (播放中)", " (Playing)") : L10n.T(" (已暂停)", " (Paused)")))
                    : L10n.T("未运行 (自动隐藏)", "Inactive (Auto-hidden)"),
                Color.FromRgb(94, 234, 212)));
            root.Children.Add(healthCard);

            // Action Buttons (2 compact rows)
            var btnRow1 = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 0)
            };

            var gcBtn = MakeButton(L10n.T("🧹 整理内存", "🧹 Trim RAM"), Color.FromRgb(42, 68, 66), Color.FromRgb(124, 245, 224), 92, 27);
            gcBtn.Margin = new Thickness(0, 0, 6, 0);
            gcBtn.Click += (s, e) =>
            {
                if (onTrimMemory != null) onTrimMemory();
                try
                {
                    using (var p = Process.GetCurrentProcess())
                    {
                        double p2 = Math.Round(p.PrivateMemorySize64 / (1024.0 * 1024.0), 1);
                        double w2 = Math.Round(p.WorkingSet64 / (1024.0 * 1024.0), 1);
                        ((TextBlock)((Grid)memRow).Children[1]).Text = L10n.T(p2 + " MB 私有 / " + w2 + " MB 工作集", p2 + " MB Private / " + w2 + " MB WS");
                    }
                }
                catch { }
            };
            btnRow1.Children.Add(gcBtn);

            var copyBtn = MakeButton(L10n.T("📋 复制诊断报告", "📋 Copy Diagnostics"), Color.FromRgb(46, 56, 86), Color.FromRgb(198, 218, 255), 124, 27);
            copyBtn.Margin = new Thickness(0, 0, 6, 0);
            copyBtn.Click += (s, e) =>
            {
                try
                {
                    string report = BuildSanitizedDiagnostics(agy, codex, claude, deepseek, music, monitor, settings);
                    Clipboard.SetText(report);
                    copyBtn.Content = L10n.T("✅ 已复制!", "✅ Copied!");
                }
                catch { }
            };
            btnRow1.Children.Add(copyBtn);

            var hookBtn = MakeButton(L10n.T("🔧 安装 Hooks", "🔧 Setup Hooks"), Color.FromRgb(64, 52, 108), Color.FromRgb(226, 216, 255), 104, 27);
            hookBtn.Click += (s, e) => { if (onInstallHooks != null) onInstallHooks(); };
            btnRow1.Children.Add(hookBtn);
            root.Children.Add(btnRow1);

            var btnRow2 = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 6, 0, 0)
            };
            var updBtn = MakeButton(L10n.T("🔄 检查 GitHub 新版本 (手动)", "🔄 Check GitHub Updates"), Color.FromRgb(40, 48, 72), Color.FromRgb(210, 224, 255), 186, 26);
            updBtn.Click += (s, e) => { if (onCheckUpdate != null) onCheckUpdate(); };
            btnRow2.Children.Add(updBtn);
            root.Children.Add(btnRow2);

            Content = outer;
            KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
        }

        public static string BuildSanitizedDiagnostics(
            AgentSnapshot agy,
            AgentSnapshot codex,
            AgentSnapshot claude,
            AgentSnapshot deepseek,
            MusicSnapshot music,
            StateMonitor monitor,
            AppSettings settings)
        {
            double privMb = 0, wsMb = 0;
            int handles = 0;
            try
            {
                using (var p = Process.GetCurrentProcess())
                {
                    privMb = Math.Round(p.PrivateMemorySize64 / (1024.0 * 1024.0), 1);
                    wsMb = Math.Round(p.WorkingSet64 / (1024.0 * 1024.0), 1);
                    handles = p.HandleCount;
                }
            }
            catch { }

            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            bool agyHook = File.Exists(Path.Combine(home, ".gemini", "config", "hooks.json"));
            bool codexHook = File.Exists(Path.Combine(home, ".codex", "hooks.json"));
            bool claudeHook = File.Exists(Path.Combine(home, ".claude", "settings.json"));
            string dshEnv = Environment.GetEnvironmentVariable("DSH_HOME");
            string dshRoot = (!string.IsNullOrWhiteSpace(dshEnv)) ? dshEnv.Trim() : Path.Combine(home, ".dsh");
            bool dshHook = File.Exists(Path.Combine(dshRoot, "hooks.json"));

            var sb = new StringBuilder();
            sb.AppendLine("```text");
            sb.AppendLine("AI Desktop Pets Diagnostics (Privacy-Safe)");
            sb.AppendLine("Version:      v" + AppMeta.Version);
            sb.AppendLine("OS:           " + Environment.OSVersion + " (64-bit=" + Environment.Is64BitOperatingSystem + ")");
            sb.AppendLine(".NET Runtime: " + Environment.Version);
            sb.AppendLine("Memory:       " + privMb + " MB Private / " + wsMb + " MB WS / " + handles + " handles");
            sb.AppendLine("UDP Hook:     Bound=" + monitor.UdpBoundSuccessfully + " Port=" + settings.UdpPort + " Packets=" + monitor.HookPacketsReceived);
            sb.AppendLine("Hook Files:   Agy=" + agyHook + " Codex=" + codexHook + " Claude=" + claudeHook + " DeepSeek=" + dshHook);
            sb.AppendLine("Antigravity:  Activity=" + agy.Activity + " Proc=" + agy.ProcessRunning + " Ch=" + agy.Channel + " Last=" + agy.LastEventLabel);
            sb.AppendLine("Codex:        Activity=" + codex.Activity + " Proc=" + codex.ProcessRunning + " Ch=" + codex.Channel + " Last=" + codex.LastEventLabel);
            sb.AppendLine("Claude Code:  Activity=" + claude.Activity + " Proc=" + claude.ProcessRunning + " Ch=" + claude.Channel + " Last=" + claude.LastEventLabel);
            sb.AppendLine("DeepSeek:     Activity=" + deepseek.Activity + " Proc=" + deepseek.ProcessRunning + " Ch=" + deepseek.Channel + " Last=" + deepseek.LastEventLabel);
            sb.AppendLine("Music SMTC:   Running=" + music.IsAppRunning + " Playing=" + music.IsPlaying + " Kind=" + music.PlayerKind + " AnyPlayer=" + settings.AllowAnyMediaPlayer);
            sb.AppendLine("Settings:     Scale=" + settings.PixelScale + "x Cast=" + (PetCastPreset)settings.CastMode + " Solo=" + settings.SoloCompanionMode + " FullscreenPause=" + settings.AutoHideFullscreen);
            sb.AppendLine("```");
            return sb.ToString();
        }

        private static TextBlock SectionLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(190, 198, 226)),
                Margin = new Thickness(2, 6, 0, 5)
            };
        }

        private static Border MakeCard()
        {
            return new Border
            {
                CornerRadius = new CornerRadius(9),
                Background = new SolidColorBrush(Color.FromArgb(190, 28, 32, 48)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(95, 120, 134, 178)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 6)
            };
        }

        private static UIElement MetricRow(string left, string right, Color valueColor)
        {
            var g = new Grid { Margin = new Thickness(0, 2, 0, 2) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var l = new TextBlock
            {
                Text = left,
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(186, 194, 218))
            };
            var r = new TextBlock
            {
                Text = right,
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Right,
                Foreground = new SolidColorBrush(valueColor)
            };
            Grid.SetColumn(l, 0);
            Grid.SetColumn(r, 1);
            g.Children.Add(l);
            g.Children.Add(r);
            return g;
        }

        private static Button MakeButton(string text, Color bg, Color fg, double width, double height)
        {
            return new Button
            {
                Content = text,
                Width = width,
                Height = height,
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.0,
                Foreground = new SolidColorBrush(fg),
                Background = new SolidColorBrush(bg),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
        }
    }
}
