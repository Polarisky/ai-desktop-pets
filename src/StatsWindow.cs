using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace AiDesktopPets
{
    /// <summary>
    /// Sleek on-demand Obsidian-themed Health & Daily Work Stats window.
    /// Instantiated only when the user opens it and fully closed/collected afterward (0 MB overhead when closed!).
    /// </summary>
    public class StatsWindow : Window
    {
        public StatsWindow(
            DailyStats stats,
            AgentSnapshot agy,
            AgentSnapshot codex,
            MusicSnapshot music,
            StateMonitor monitor,
            Action onInstallHooks,
            Action onTrimMemory)
        {
            Title = "AI 桌宠 · 今日战报与健康体检";
            Width = 356;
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
                Background = new SolidColorBrush(Color.FromArgb(242, 18, 21, 33)),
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
                Text = "AI 桌宠 · 今日战报与程序健康",
                FontFamily = new FontFamily("Microsoft YaHei UI"),
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = "v2.2.1 Portable · 统计日期 " + stats.DateKey,
                FontFamily = new FontFamily("Microsoft YaHei UI"),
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
            root.Children.Add(SectionLabel("⚔️ 今日 AI 协作战报"));
            var statsCard = MakeCard();
            var statsStack = new StackPanel();
            statsCard.Child = statsStack;
            statsStack.Children.Add(MetricRow("🐱 Antigravity 紫猫工作", FormatDuration(stats.AgyWorkSeconds) + "  (" + stats.AgyCompletedCount + " 次完成)", Color.FromRgb(186, 164, 255)));
            statsStack.Children.Add(MetricRow("🐉 Codex 白龙工作", FormatDuration(stats.CodexWorkSeconds) + "  (" + stats.CodexCompletedCount + " 次完成)", Color.FromRgb(255, 214, 118)));
            statsStack.Children.Add(MetricRow("🔥 双核并肩作战时长", FormatDuration(stats.DualSynergySeconds), Color.FromRgb(94, 234, 212)));
            statsStack.Children.Add(MetricRow("👾 消灭 Bug / 发射火箭", stats.BugsDefeated + " 只 Bug  ·  " + stats.RocketsLaunched + " 枚火箭", Color.FromRgb(255, 168, 198)));
            statsStack.Children.Add(MetricRow("💖 摸头互动 / 🍓 投喂零食", stats.HeadPats + " 次摸头  ·  " + stats.SnacksFed + " 次投喂", Color.FromRgb(255, 182, 164)));
            root.Children.Add(statsCard);

            // Section 2: Program Health Diagnostics
            root.Children.Add(SectionLabel("💚 程序健康与通道体检"));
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

            string memLabel = privMb + " MB 私有 / " + wsMb + " MB 工作集";
            var memRow = MetricRow("🧠 内存占用 (SoftwareOnly)", memLabel, Color.FromRgb(118, 236, 168));
            healthStack.Children.Add(memRow);
            healthStack.Children.Add(MetricRow("📡 Hooks UDP 通道", monitor.UdpBoundSuccessfully ? ("正常 (已收 " + monitor.HookPacketsReceived + " 条事件)") : "日志兜底模式 (端口已占)", Color.FromRgb(166, 206, 255)));
            healthStack.Children.Add(MetricRow("🐱/🐉 实时通道", "紫猫:" + agy.Channel + "  |  白龙:" + codex.Channel, Color.FromRgb(210, 218, 238)));
            healthStack.Children.Add(MetricRow("🎵 音乐联动", music.IsAppRunning ? (music.AppName + (music.IsPlaying ? " (播放中)" : " (已暂停)")) : "未运行 (已自动隐藏)", Color.FromRgb(94, 234, 212)));
            root.Children.Add(healthCard);

            // Action Buttons
            var btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 12, 0, 0)
            };

            var gcBtn = MakeButton("🧹 整理内存", Color.FromRgb(42, 68, 66), Color.FromRgb(124, 245, 224), 94, 28);
            gcBtn.Margin = new Thickness(0, 0, 8, 0);
            gcBtn.Click += (s, e) =>
            {
                if (onTrimMemory != null) onTrimMemory();
                try
                {
                    using (var p = Process.GetCurrentProcess())
                    {
                        double p2 = Math.Round(p.PrivateMemorySize64 / (1024.0 * 1024.0), 1);
                        double w2 = Math.Round(p.WorkingSet64 / (1024.0 * 1024.0), 1);
                        ((TextBlock)((Grid)memRow).Children[1]).Text = p2 + " MB 私有 / " + w2 + " MB 工作集";
                    }
                }
                catch { }
            };
            btnRow.Children.Add(gcBtn);

            var hookBtn = MakeButton("🔧 检测/安装 Hooks", Color.FromRgb(64, 52, 108), Color.FromRgb(226, 216, 255), 132, 28);
            hookBtn.Click += (s, e) => { if (onInstallHooks != null) onInstallHooks(); };
            btnRow.Children.Add(hookBtn);

            root.Children.Add(btnRow);

            Content = outer;
            KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
        }

        private static TextBlock SectionLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontFamily = new FontFamily("Microsoft YaHei UI"),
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
                FontFamily = new FontFamily("Microsoft YaHei UI"),
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(186, 194, 218))
            };
            var r = new TextBlock
            {
                Text = right,
                FontFamily = new FontFamily("Microsoft YaHei UI"),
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
                FontFamily = new FontFamily("Microsoft YaHei UI"),
                FontSize = 11.5,
                Foreground = new SolidColorBrush(fg),
                Background = new SolidColorBrush(bg),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
        }

        private static string FormatDuration(double seconds)
        {
            int totalMin = (int)Math.Floor(seconds / 60.0);
            int sec = (int)Math.Floor(seconds % 60.0);
            if (totalMin >= 60)
            {
                return (totalMin / 60) + "小时 " + (totalMin % 60) + "分";
            }
            if (totalMin > 0)
            {
                return totalMin + "分 " + sec + "秒";
            }
            return sec + "秒";
        }
    }
}
