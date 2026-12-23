using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace AiDesktopPets
{
    /// <summary>
    /// On-demand sleek Obsidian Preferences window.
    /// Created ONLY when opened and fully garbage-collected upon close (0 bytes idle RAM overhead!).
    /// </summary>
    public class SettingsWindow : Window
    {
        private readonly AppSettings _settings;
        private readonly Action _onSettingsChanged;
        private readonly Action _onScaleChanged;
        private readonly Action _onLanguageChanged;
        private readonly Func<bool> _getAutoStart;
        private readonly Action<bool> _setAutoStart;
        private readonly Action _onOpenStats;
        private readonly Action _onCheckUpdate;

        public SettingsWindow(
            AppSettings settings,
            Action onSettingsChanged,
            Action onScaleChanged,
            Action onLanguageChanged,
            Func<bool> getAutoStart,
            Action<bool> setAutoStart,
            Action onOpenStats,
            Action onCheckUpdate)
        {
            _settings = settings;
            _onSettingsChanged = onSettingsChanged;
            _onScaleChanged = onScaleChanged;
            _onLanguageChanged = onLanguageChanged;
            _getAutoStart = getAutoStart;
            _setAutoStart = setAutoStart;
            _onOpenStats = onOpenStats;
            _onCheckUpdate = onCheckUpdate;

            Title = L10n.T("AI 桌宠 · 偏好设置", "AI Desktop Pets · Preferences");
            Width = 438;
            MaxHeight = 620;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;

            BuildUi();
            KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
        }

        private void BuildUi()
        {
            var outer = new Border
            {
                CornerRadius = new CornerRadius(14),
                Background = new SolidColorBrush(Color.FromArgb(245, 18, 21, 33)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(195, 152, 134, 240)),
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(8)
            };

            var root = new StackPanel();
            outer.Child = root;

            // Header
            var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleStack = new StackPanel();
            titleStack.Children.Add(new TextBlock
            {
                Text = L10n.T("⚙️ 偏好设置", "⚙️ Preferences"),
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = L10n.T("v" + AppMeta.Version + " · 更改实时生效 · 关闭窗口后零内存驻留", "v" + AppMeta.Version + " · Live apply · 0 MB overhead when closed"),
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

            var scroller = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MaxHeight = 475,
                Padding = new Thickness(0, 0, 4, 0)
            };
            var body = new StackPanel();
            scroller.Content = body;
            root.Children.Add(scroller);

            // 1. Cast, Language & Scale
            body.Children.Add(SectionLabel(L10n.T("🐾 角色阵容、外观与语言", "🐾 Pets, Style & Language")));
            var card1 = MakeCard();
            var c1 = new StackPanel();
            card1.Child = c1;

            c1.Children.Add(ComboRow(
                L10n.T("主宠阵容", "Pet Duo Cast"),
                new[]
                {
                    L10n.T("✨ 智能随动 (自动切换活跃 Agent)", "✨ Auto Smart (Swaps to active Agent)"),
                    L10n.T("🐱 紫猫 + 🐉 白龙 (Antigravity + Codex)", "🐱 Cat + 🐉 Dragon (Antigravity + Codex)"),
                    L10n.T("🦀 小螃蟹 + 🐉 白龙 (Claude + Codex)", "🦀 Crab + 🐉 Dragon (Claude + Codex)"),
                    L10n.T("🐱 紫猫 + 🦀 小螃蟹 (Antigravity + Claude)", "🐱 Cat + 🦀 Crab (Antigravity + Claude)")
                },
                _settings.CastMode,
                idx => { _settings.CastMode = idx; SaveAndNotify(); }));

            c1.Children.Add(ComboRow(
                L10n.T("宠物小衣橱", "Wardrobe"),
                new[]
                {
                    L10n.T("无头饰 (原版经典)", "None (Classic)"),
                    L10n.T("🎀 樱花粉蝴蝶结", "🎀 Sakura Pink Bow"),
                    L10n.T("🌸 头顶嫩芽小花", "🌸 Sprout Blossom"),
                    L10n.T("👑 迷你小皇冠", "👑 Mini Golden Crown"),
                    L10n.T("🎧 萌宠耳麦", "🎧 Pastel Headphones")
                },
                _settings.AccessoryMode,
                idx => { _settings.AccessoryMode = idx; SaveAndNotify(); }));

            c1.Children.Add(ComboRow(
                L10n.T("氛围光环配色", "Aura Theme"),
                new[]
                {
                    L10n.T("✨ 黑曜紫金 (经典)", "✨ Obsidian Violet & Gold"),
                    L10n.T("🌸 樱花马卡龙 (温柔治愈)", "🌸 Sakura Macaron")
                },
                _settings.AuraThemeMode,
                idx => { _settings.AuraThemeMode = idx; _settings.ShowAura = true; SaveAndNotify(); }));

            c1.Children.Add(ComboRow(
                L10n.T("像素缩放倍率", "Pixel Scale"),
                new[] { "2x", "3x", L10n.T("4x (推荐)", "4x (Default)"), "5x" },
                Math.Max(0, Math.Min(3, _settings.PixelScale - 2)),
                idx =>
                {
                    _settings.PixelScale = idx + 2;
                    _settings.Save();
                    if (_onScaleChanged != null) _onScaleChanged();
                }));

            c1.Children.Add(ComboRow(
                L10n.T("界面语言 / Language", "Language / 界面语言"),
                new[]
                {
                    L10n.T("跟随系统 (Auto)", "Auto (System)"),
                    "简体中文",
                    "English"
                },
                _settings.LanguageMode,
                idx =>
                {
                    _settings.LanguageMode = idx;
                    _settings.Save();
                    L10n.Apply((AppLanguage)idx);
                    if (_onLanguageChanged != null) _onLanguageChanged();
                    BuildUi(); // Refresh this Preferences window instantly in new language!
                }));

            c1.Children.Add(CheckRow(L10n.T("🤝 单助手伴跑组队 (仅装一个 AI 工具也触发双宠大戏)", "🤝 Solo Co-Pilot Mode (Partner teams up when using 1 AI)"), _settings.SoloCompanionMode, v => { _settings.SoloCompanionMode = v; SaveAndNotify(); }));
            c1.Children.Add(CheckRow(L10n.T("✨ 显示脚底光环特效", "✨ Show Floor Aura Glow"), _settings.ShowAura, v => { _settings.ShowAura = v; SaveAndNotify(); }));
            c1.Children.Add(CheckRow(L10n.T("💬 显示头顶状态图标", "💬 Show Overhead Status Badges"), _settings.ShowStatusBadges, v => { _settings.ShowStatusBadges = v; SaveAndNotify(); }));
            body.Children.Add(card1);

            // 2. Synergy Theatre 6 Scenes
            body.Children.Add(SectionLabel(L10n.T("⚔️ 双开作战剧场轮播开关", "⚔️ Co-Op Synergy Theatre Scenes")));
            var card2 = MakeCard();
            var c2 = new StackPanel();
            card2.Child = c2;
            string[] sceneLabels =
            {
                L10n.T("⚔️ 代码世界御敌作战 (穿盔甲打 Bug)", "⚔️ Armored Bug Battle"),
                L10n.T("🏗️ 联手像素建造工坊 (发射小火箭)", "🏗️ Pixel Rocket Workshop"),
                L10n.T("🔮 黑曜魔法阵炼金召唤 (棱镜水晶)", "🔮 Obsidian Alchemy Circle"),
                L10n.T("🏓 极限 Token 乒乓接力", "🏓 Token Ping-Pong Relay"),
                L10n.T("💻 双核并排爆肝敲代码", "💻 Side-by-Side Coding"),
                L10n.T("🌈 萌系叠叠乐 + 彩虹极光披风", "🌈 Playful Stacking + Aurora Cape")
            };
            for (int i = 0; i < 6; i++)
            {
                var sc = (SynergyScene)i;
                CheckBox cb = null;
                cb = CheckRow(sceneLabels[i], _settings.IsSceneEnabled(sc), v =>
                {
                    _settings.ToggleScene(sc);
                    if (cb != null) cb.IsChecked = _settings.IsSceneEnabled(sc);
                    SaveAndNotify();
                });
                c2.Children.Add(cb);
            }
            body.Children.Add(card2);

            // 3. Music & Companion Apps
            body.Children.Add(SectionLabel(L10n.T("🎵 音乐联动 & 🐧 聊天串门", "🎵 Music & Companion Apps")));
            var card3 = MakeCard();
            var c3 = new StackPanel();
            card3.Child = c3;

            c3.Children.Add(ComboRow(
                L10n.T("音乐组件显隐", "Music Widget"),
                new[]
                {
                    L10n.T("随音乐软件自动显隐 (推荐)", "Auto-show when player open"),
                    L10n.T("始终显示", "Always visible"),
                    L10n.T("仅悬停时显示", "Show on hover only"),
                    L10n.T("彻底隐藏", "Hidden")
                },
                _settings.MusicBarMode,
                idx => { _settings.MusicBarMode = idx; SaveAndNotify(); }));

            c3.Children.Add(CheckRow(L10n.T("💃 放歌时宠物跟节拍跳舞", "💃 Pets Dance to Music Beat"), _settings.EnableMusicDance, v => { _settings.EnableMusicDance = v; SaveAndNotify(); }));
            c3.Children.Add(CheckRow(L10n.T("🌐 兼容浏览器 / Spotify 等所有媒体播放器", "🌐 Allow Browser / Spotify / Any SMTC Player"), _settings.AllowAnyMediaPlayer, v => { _settings.AllowAnyMediaPlayer = v; SaveAndNotify(); }));

            int[] dwellVals = { 10, 15, 30, 0 };
            int dwellIdx = Array.IndexOf(dwellVals, _settings.GuestTriggerSeconds);
            if (dwellIdx < 0) dwellIdx = 1;
            c3.Children.Add(ComboRow(
                L10n.T("QQ / 微信串门触发", "QQ / WeChat Visit"),
                new[]
                {
                    L10n.T("停留 10 秒触发", "After 10s dwell"),
                    L10n.T("停留 15 秒触发 (默认)", "After 15s dwell (Default)"),
                    L10n.T("停留 30 秒触发", "After 30s dwell"),
                    L10n.T("关闭 QQ/微信互动", "Disabled")
                },
                dwellIdx,
                idx => { _settings.GuestTriggerSeconds = dwellVals[idx]; SaveAndNotify(); }));
            body.Children.Add(card3);

            // 4. Power, Focus & System
            body.Children.Add(SectionLabel(L10n.T("💚 省电、番茄专注与系统", "💚 Power, Focus & System")));
            var card4 = MakeCard();
            var c4 = new StackPanel();
            card4.Child = c4;

            int[] healthVals = { 25, 30, 45, 60, 0 };
            int hIdx = Array.IndexOf(healthVals, _settings.HealthRemindMinutes);
            if (hIdx < 0) hIdx = 2;
            c4.Children.Add(ComboRow(
                L10n.T("喝水/番茄专注间隔", "Health / Focus Timer"),
                new[]
                {
                    L10n.T("每 25 分钟 (标准番茄钟)", "Every 25 min (Pomodoro)"),
                    L10n.T("每 30 分钟轻柔提醒", "Every 30 min"),
                    L10n.T("每 45 分钟轻柔提醒 (默认)", "Every 45 min (Default)"),
                    L10n.T("每 60 分钟轻柔提醒", "Every 60 min"),
                    L10n.T("关闭提醒", "Off")
                },
                hIdx,
                idx => { _settings.HealthRemindMinutes = healthVals[idx]; SaveAndNotify(); }));

            c4.Children.Add(CheckRow(L10n.T("🍅 在舞台右上角显示迷你番茄钟倒计时", "🍅 Show Mini Pomodoro Countdown Badge"), _settings.EnablePomodoro, v =>
            {
                _settings.EnablePomodoro = v;
                if (v && _settings.HealthRemindMinutes <= 0) _settings.HealthRemindMinutes = 25;
                SaveAndNotify();
            }));
            c4.Children.Add(CheckRow(L10n.T("🎮 全屏游戏/电影时自动隐藏省电 (0% CPU)", "🎮 Auto-Hide & Pause During Fullscreen Apps"), _settings.AutoHideFullscreen, v => { _settings.AutoHideFullscreen = v; SaveAndNotify(); }));
            c4.Children.Add(CheckRow(L10n.T("📌 始终置顶显示", "📌 Always on Top"), _settings.Topmost, v => { _settings.Topmost = v; SaveAndNotify(); }));
            c4.Children.Add(CheckRow(L10n.T("👻 点击穿透 (防误触，双击托盘图标恢复)", "👻 Click-Through Mode (Double-click tray to exit)"), _settings.ClickThrough, v => { _settings.ClickThrough = v; SaveAndNotify(); }));
            c4.Children.Add(CheckRow(L10n.T("🚀 开机自动启动", "🚀 Launch at Windows Startup"), _getAutoStart != null && _getAutoStart(), v => { if (_setAutoStart != null) _setAutoStart(v); }));
            body.Children.Add(card4);

            // Footer action buttons
            var footer = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 0)
            };
            var statsBtn = MakeButton(L10n.T("📊 战报与体检", "📊 Stats & Health"), Color.FromRgb(46, 56, 86), Color.FromRgb(198, 218, 255), 116, 28);
            statsBtn.Margin = new Thickness(0, 0, 8, 0);
            statsBtn.Click += (s, e) => { if (_onOpenStats != null) _onOpenStats(); };
            footer.Children.Add(statsBtn);

            var updBtn = MakeButton(L10n.T("🔄 检查更新", "🔄 Check Updates"), Color.FromRgb(42, 68, 66), Color.FromRgb(124, 245, 224), 110, 28);
            updBtn.Margin = new Thickness(0, 0, 8, 0);
            updBtn.Click += (s, e) => { if (_onCheckUpdate != null) _onCheckUpdate(); };
            footer.Children.Add(updBtn);

            var doneBtn = MakeButton(L10n.T("完成", "Done"), Color.FromRgb(94, 78, 168), Colors.White, 74, 28);
            doneBtn.Click += (s, e) => Close();
            footer.Children.Add(doneBtn);
            root.Children.Add(footer);

            Content = outer;
        }

        private void SaveAndNotify()
        {
            _settings.Save();
            if (_onSettingsChanged != null) _onSettingsChanged();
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
                Margin = new Thickness(2, 6, 0, 4)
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
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 0, 0, 6)
            };
        }

        private static UIElement ComboRow(string label, string[] items, int selectedIdx, Action<int> onSelect)
        {
            var g = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(126) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var tb = new TextBlock
            {
                Text = label,
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(200, 208, 232))
            };
            var cb = new ComboBox
            {
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.0,
                Height = 24
            };
            for (int i = 0; i < items.Length; i++) cb.Items.Add(items[i]);
            cb.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, selectedIdx));
            cb.SelectionChanged += (s, e) =>
            {
                if (cb.SelectedIndex >= 0 && onSelect != null) onSelect(cb.SelectedIndex);
            };

            Grid.SetColumn(tb, 0);
            Grid.SetColumn(cb, 1);
            g.Children.Add(tb);
            g.Children.Add(cb);
            return g;
        }

        private static CheckBox CheckRow(string label, bool initial, Action<bool> onToggle)
        {
            var cb = new CheckBox
            {
                Content = label,
                IsChecked = initial,
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.3,
                Foreground = new SolidColorBrush(Color.FromRgb(218, 224, 242)),
                Margin = new Thickness(0, 3, 0, 3),
                Cursor = Cursors.Hand
            };
            cb.Click += (s, e) =>
            {
                if (onToggle != null) onToggle(cb.IsChecked == true);
            };
            return cb;
        }

        private static Button MakeButton(string text, Color bg, Color fg, double width, double height)
        {
            return new Button
            {
                Content = text,
                Width = width,
                Height = height,
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.2,
                Foreground = new SolidColorBrush(fg),
                Background = new SolidColorBrush(bg),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
        }
    }
}
