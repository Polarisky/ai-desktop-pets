using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace AiDesktopPets
{
    /// <summary>
    /// On-demand 4-tab Obsidian Preferences Control Center.
    /// Keeps the right-click menu ultra-clean while housing all advanced settings cleanly with zero scrolling.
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
        private readonly Action _onTestReminder;
        private readonly Action _onInstallHooks;
        private readonly Action _onUninstallHooks;
        private readonly Action _onOpenStats;
        private readonly Action _onCheckUpdate;

        private int _activeTab = 0;

        public SettingsWindow(
            AppSettings settings,
            Action onSettingsChanged,
            Action onScaleChanged,
            Action onLanguageChanged,
            Func<bool> getAutoStart,
            Action<bool> setAutoStart,
            Action onTestReminder,
            Action onInstallHooks,
            Action onUninstallHooks,
            Action onOpenStats,
            Action onCheckUpdate)
        {
            _settings = settings;
            _onSettingsChanged = onSettingsChanged;
            _onScaleChanged = onScaleChanged;
            _onLanguageChanged = onLanguageChanged;
            _getAutoStart = getAutoStart;
            _setAutoStart = setAutoStart;
            _onTestReminder = onTestReminder;
            _onInstallHooks = onInstallHooks;
            _onUninstallHooks = onUninstallHooks;
            _onOpenStats = onOpenStats;
            _onCheckUpdate = onCheckUpdate;

            Title = L10n.T("AI 桌宠 · 偏好设置", "AI Desktop Pets · Preferences");
            Width = 452;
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
                Background = new SolidColorBrush(Color.FromArgb(246, 18, 21, 33)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(195, 152, 134, 240)),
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
                Text = L10n.T("⚙️ 桌宠偏好设置", "⚙️ Preferences"),
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = L10n.T("v" + AppMeta.Version + " · 更改实时生效 · 关闭后零内存占用", "v" + AppMeta.Version + " · Live apply · 0 MB overhead when closed"),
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

            // Sleek 4-Tab Bar
            var tabBar = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            string[] tabTitles =
            {
                L10n.T("🐾 外观阵容", "🐾 Pets"),
                L10n.T("⚔️ 剧场串门", "⚔️ Theatre"),
                L10n.T("🎵 音乐专注", "🎵 Music"),
                L10n.T("🛠️ 系统监听", "🛠️ System")
            };
            for (int i = 0; i < tabTitles.Length; i++)
            {
                tabBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                int captured = i;
                bool active = (_activeTab == i);
                var tb = new Button
                {
                    Content = tabTitles[i],
                    Height = 28,
                    Margin = new Thickness(i == 0 ? 0 : 4, 0, 0, 0),
                    FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                    FontSize = 11.2,
                    FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = new SolidColorBrush(active ? Colors.White : Color.FromRgb(176, 186, 216)),
                    Background = new SolidColorBrush(active ? Color.FromRgb(86, 72, 156) : Color.FromRgb(30, 34, 52)),
                    BorderBrush = new SolidColorBrush(active ? Color.FromRgb(166, 146, 250) : Color.FromArgb(80, 110, 122, 162)),
                    BorderThickness = new Thickness(1),
                    Cursor = Cursors.Hand
                };
                tb.Click += (s, e) =>
                {
                    if (_activeTab != captured)
                    {
                        _activeTab = captured;
                        BuildUi();
                    }
                };
                Grid.SetColumn(tb, i);
                tabBar.Children.Add(tb);
            }
            root.Children.Add(tabBar);

            // Active Tab Content Card
            var contentCard = MakeCard();
            var body = new StackPanel { MinHeight = 250 };
            contentCard.Child = body;

            if (_activeTab == 0) BuildPetsStyleTab(body);
            else if (_activeTab == 1) BuildTheatreTab(body);
            else if (_activeTab == 2) BuildMusicFocusTab(body);
            else BuildSystemTab(body);

            root.Children.Add(contentCard);

            // Compact Footer
            var footer = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 8, 0, 0)
            };
            var statsBtn = MakeButton(L10n.T("📊 战报与体检", "📊 Stats & Health"), Color.FromRgb(46, 56, 86), Color.FromRgb(198, 218, 255), 116, 27);
            statsBtn.Margin = new Thickness(0, 0, 8, 0);
            statsBtn.Click += (s, e) => { if (_onOpenStats != null) _onOpenStats(); };
            footer.Children.Add(statsBtn);

            var doneBtn = MakeButton(L10n.T("完成", "Done"), Color.FromRgb(94, 78, 168), Colors.White, 76, 27);
            doneBtn.Click += (s, e) => Close();
            footer.Children.Add(doneBtn);
            root.Children.Add(footer);

            Content = outer;
        }

        private void BuildPetsStyleTab(StackPanel c1)
        {
            c1.Children.Add(ComboRow(
                L10n.T("舞台阵容模式", "Stage Roster"),
                new[]
                {
                    L10n.T("✨ 随用随现 (开几个AI出几只宠，1~4只)", "✨ Auto Dynamic (1 AI → 1 pet, up to 4)"),
                    L10n.T("🌟 四宠同台 (紫猫+白龙+小螃蟹+蓝鲸)", "🌟 All 4 Together (Cat+Dragon+Crab+Whale)"),
                    L10n.T("🐱 紫猫 + 🐉 白龙 (Antigravity + Codex)", "🐱 Cat + 🐉 Dragon"),
                    L10n.T("🦀 小螃蟹 + 🐉 白龙 (Claude + Codex)", "🦀 Crab + 🐉 Dragon"),
                    L10n.T("🐱 紫猫 + 🐋 蓝鲸 (Antigravity + DeepSeek)", "🐱 Cat + 🐋 Whale"),
                    L10n.T("🦀 小螃蟹 + 🐋 蓝鲸 (Claude + DeepSeek)", "🦀 Crab + 🐋 Whale")
                },
                _settings.CastMode,
                idx => { _settings.CastMode = idx; SaveAndNotify(); }));

            c1.Children.Add(ComboRow(
                L10n.T("🎀 宠物小衣橱", "🎀 Wardrobe"),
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
                L10n.T("🎨 氛围光环配色", "🎨 Aura Theme"),
                new[]
                {
                    L10n.T("✨ 黑曜紫金 (经典)", "✨ Obsidian Violet & Gold"),
                    L10n.T("🌸 樱花马卡龙 (温柔治愈)", "🌸 Sakura Macaron")
                },
                _settings.AuraThemeMode,
                idx => { _settings.AuraThemeMode = idx; _settings.ShowAura = true; SaveAndNotify(); }));

            c1.Children.Add(ComboRow(
                L10n.T("🔍 像素缩放倍率", "🔍 Pixel Scale"),
                new[] { "2x", "3x", L10n.T("4x (推荐)", "4x (Default)"), "5x" },
                Math.Max(0, Math.Min(3, _settings.PixelScale - 2)),
                idx =>
                {
                    _settings.PixelScale = idx + 2;
                    _settings.Save();
                    if (_onScaleChanged != null) _onScaleChanged();
                }));

            c1.Children.Add(ComboRow(
                L10n.T("🌐 语言 / Language", "🌐 Language"),
                new[] { L10n.T("跟随系统 (Auto)", "Auto (System)"), "简体中文", "English" },
                _settings.LanguageMode,
                idx =>
                {
                    _settings.LanguageMode = idx;
                    _settings.Save();
                    L10n.Apply((AppLanguage)idx);
                    if (_onLanguageChanged != null) _onLanguageChanged();
                    BuildUi();
                }));

            c1.Children.Add(Spacer(6));
            c1.Children.Add(CheckRow(L10n.T("🤝 单助手伴跑组队 (勾选后仅开1个AI也拉搭档陪跑)", "🤝 Solo Co-Pilot Mode (Summon partner even for 1 AI)"), _settings.SoloCompanionMode, v => { _settings.SoloCompanionMode = v; SaveAndNotify(); }));
            c1.Children.Add(CheckRow(L10n.T("✨ 显示脚底光环特效", "✨ Show Floor Aura Glow"), _settings.ShowAura, v => { _settings.ShowAura = v; SaveAndNotify(); }));
            c1.Children.Add(CheckRow(L10n.T("💬 显示头顶状态图标", "💬 Show Overhead Status Badges"), _settings.ShowStatusBadges, v => { _settings.ShowStatusBadges = v; SaveAndNotify(); }));
        }

        private void BuildTheatreTab(StackPanel c2)
        {
            c2.Children.Add(SubLabel(L10n.T("⚔️ 多宠协同作战剧场轮播开关（至少保留 1 项）", "⚔️ Co-Op Synergy Theatre Scenes (Keep at least 1)")));
            string[] sceneLabels =
            {
                L10n.T("⚔️ 代码世界御敌作战 (穿盔甲挥剑打 Bug)", "⚔️ Armored Bug Battle Squad"),
                L10n.T("🏗️ 联手像素建造工坊 (共同焊接发射火箭)", "🏗️ Pixel Rocket Workshop"),
                L10n.T("🔮 黑曜魔法阵炼金召唤 (悬浮棱镜水晶)", "🔮 Obsidian Alchemy Circle"),
                L10n.T("🏓 极限 Token 乒乓接力", "🏓 Token Ping-Pong Relay"),
                L10n.T("💻 多核并排爆肝敲代码", "💻 Side-by-Side Coding"),
                L10n.T("🌈 萌系叠叠乐高塔 + 彩虹极光披风", "🌈 Playful Stacking Tower + Cape")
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

            c2.Children.Add(Spacer(10));
            c2.Children.Add(SubLabel(L10n.T("🐧 QQ & 💬 微信前台停留互动（纯进程检测，不读聊天）", "🐧 QQ & 💬 WeChat Dwell Visits (Privacy-Safe)")));
            int[] dwellVals = { 10, 15, 30, 0 };
            int dwellIdx = Array.IndexOf(dwellVals, _settings.GuestTriggerSeconds);
            if (dwellIdx < 0) dwellIdx = 1;
            c2.Children.Add(ComboRow(
                L10n.T("触发停留时长", "Trigger Dwell"),
                new[]
                {
                    L10n.T("连续停留 10 秒触发", "After 10s dwell"),
                    L10n.T("连续停留 15 秒触发 (默认)", "After 15s dwell (Default)"),
                    L10n.T("连续停留 30 秒触发", "After 30s dwell"),
                    L10n.T("关闭 QQ/微信互动", "Disabled")
                },
                dwellIdx,
                idx => { _settings.GuestTriggerSeconds = dwellVals[idx]; SaveAndNotify(); }));
        }

        private void BuildMusicFocusTab(StackPanel c3)
        {
            c3.Children.Add(SubLabel(L10n.T("🎵 音乐联动（网易云 / 汽水 / QQ 音乐开箱原生支持）", "🎵 Music Integration (NetEase / Soda / QQ / SMTC)")));
            c3.Children.Add(ComboRow(
                L10n.T("音乐组件显隐", "Music Bar Mode"),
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
            c3.Children.Add(CheckRow(L10n.T("🔽 默认折叠为角落像素音符方块", "🔽 Collapse Bar to Pixel Note Cube"), _settings.MusicBarCollapsed, v => { _settings.MusicBarCollapsed = v; SaveAndNotify(); }));
            c3.Children.Add(CheckRow(L10n.T("🌐 兼容浏览器 / Spotify 等所有媒体播放器", "🌐 Allow Browser / Spotify / Any SMTC Player"), _settings.AllowAnyMediaPlayer, v => { _settings.AllowAnyMediaPlayer = v; SaveAndNotify(); }));

            c3.Children.Add(Spacer(10));
            c3.Children.Add(SubLabel(L10n.T("🍅 迷你番茄钟 & 💧 久坐喝水护眼提醒", "🍅 Mini Pomodoro & 💧 Health Reminders")));
            int[] healthVals = { 25, 30, 45, 60, 0 };
            int hIdx = Array.IndexOf(healthVals, _settings.HealthRemindMinutes);
            if (hIdx < 0) hIdx = 2;
            c3.Children.Add(ComboRow(
                L10n.T("提醒/专注间隔", "Timer Interval"),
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

            c3.Children.Add(CheckRow(L10n.T("🍅 在舞台右上角显示迷你番茄钟倒计时", "🍅 Show Mini Pomodoro Countdown Badge"), _settings.EnablePomodoro, v =>
            {
                _settings.EnablePomodoro = v;
                if (v && _settings.HealthRemindMinutes <= 0) _settings.HealthRemindMinutes = 25;
                SaveAndNotify();
            }));

            var testBtn = MakeButton(L10n.T("✨ 立即试看提醒气泡", "✨ Test Reminder Banner"), Color.FromRgb(42, 68, 66), Color.FromRgb(124, 245, 224), 156, 26);
            testBtn.HorizontalAlignment = HorizontalAlignment.Left;
            testBtn.Margin = new Thickness(0, 6, 0, 0);
            testBtn.Click += (s, e) => { if (_onTestReminder != null) _onTestReminder(); };
            c3.Children.Add(testBtn);
        }

        private void BuildSystemTab(StackPanel c4)
        {
            c4.Children.Add(SubLabel(L10n.T("💚 窗口行为与省电", "💚 Window Behavior & Power Saving")));
            c4.Children.Add(CheckRow(L10n.T("🎮 全屏游戏/电影时自动隐藏省电 (0% CPU)", "🎮 Auto-Hide & Pause During Fullscreen Apps"), _settings.AutoHideFullscreen, v => { _settings.AutoHideFullscreen = v; SaveAndNotify(); }));
            c4.Children.Add(CheckRow(L10n.T("📌 始终置顶显示", "📌 Always on Top"), _settings.Topmost, v => { _settings.Topmost = v; SaveAndNotify(); }));
            c4.Children.Add(CheckRow(L10n.T("👻 点击穿透 (防误触，双击托盘图标恢复)", "👻 Click-Through Mode (Double-click tray to exit)"), _settings.ClickThrough, v => { _settings.ClickThrough = v; SaveAndNotify(); }));
            c4.Children.Add(CheckRow(L10n.T("🚀 开机自动启动", "🚀 Launch at Windows Startup"), _getAutoStart != null && _getAutoStart(), v => { if (_setAutoStart != null) _setAutoStart(v); }));

            c4.Children.Add(Spacer(12));
            c4.Children.Add(SubLabel(L10n.T("🔧 AI Hooks 增强监听与版本更新", "🔧 AI Hooks & Manual Updates")));

            var hookRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            var instBtn = MakeButton(L10n.T("🔧 安装 / 更新 Hooks (4 AI)", "🔧 Setup Hooks (4 AIs)"), Color.FromRgb(64, 52, 108), Color.FromRgb(226, 216, 255), 178, 28);
            instBtn.Margin = new Thickness(0, 0, 8, 0);
            instBtn.Click += (s, e) => { if (_onInstallHooks != null) _onInstallHooks(); };
            hookRow.Children.Add(instBtn);

            var uninstBtn = MakeButton(L10n.T("🗑️ 卸载 Hooks", "🗑️ Uninstall Hooks"), Color.FromRgb(58, 44, 58), Color.FromRgb(242, 192, 206), 126, 28);
            uninstBtn.Click += (s, e) => { if (_onUninstallHooks != null) _onUninstallHooks(); };
            hookRow.Children.Add(uninstBtn);
            c4.Children.Add(hookRow);

            var updBtn = MakeButton(L10n.T("🔄 手动检查 GitHub 新版本 (默认纯离线)", "🔄 Check GitHub Updates (Manual Only)"), Color.FromRgb(40, 52, 78), Color.FromRgb(198, 224, 255), 252, 28);
            updBtn.HorizontalAlignment = HorizontalAlignment.Left;
            updBtn.Margin = new Thickness(0, 8, 0, 0);
            updBtn.Click += (s, e) => { if (_onCheckUpdate != null) _onCheckUpdate(); };
            c4.Children.Add(updBtn);
        }

        private void SaveAndNotify()
        {
            _settings.Save();
            if (_onSettingsChanged != null) _onSettingsChanged();
        }

        private static UIElement Spacer(double h)
        {
            return new Border { Height = h };
        }

        private static TextBlock SubLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.2,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(180, 192, 228)),
                Margin = new Thickness(0, 2, 0, 6)
            };
        }

        private static Border MakeCard()
        {
            return new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(Color.FromArgb(195, 26, 30, 46)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(95, 120, 134, 178)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 4)
            };
        }

        private static UIElement ComboRow(string label, string[] items, int selectedIdx, Action<int> onSelect)
        {
            var g = new Grid { Margin = new Thickness(0, 3.5, 0, 3.5) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(116) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var tb = new TextBlock
            {
                Text = label,
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(202, 210, 234))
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
                FontSize = 11.4,
                Foreground = new SolidColorBrush(Color.FromRgb(220, 226, 244)),
                Margin = new Thickness(0, 3.5, 0, 3.5),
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
