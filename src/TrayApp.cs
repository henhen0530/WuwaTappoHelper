using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

namespace TappoHelper
{
    internal sealed class TrayApp : ApplicationContext
    {
        private readonly AppConfig _config;
        private readonly TappoManager _tappo;
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _menu;
        private readonly Control _marshal;
        private readonly Icon _icon;

        private readonly ToolStripMenuItem _statusItem;
        private readonly ToolStripMenuItem _f15Item;
        private readonly ToolStripMenuItem _f15SpeedItem;
        private readonly ToolStripMenuItem _pauseItem;
        private readonly ToolStripMenuItem _themeItem;
        private readonly ToolStripMenuItem _themeTappoItem;
        private readonly ToolStripMenuItem _themePhrolovaItem;

        private readonly ToolStripMenuItem _repairItem;
        private readonly ToolStripMenuItem _settingsItem;
        private readonly ToolStripMenuItem _logItem;
        private readonly ToolStripMenuItem _restoreItem;
        private readonly ToolStripMenuItem _exitItem;

        private readonly KeyScheduler _keys;
        private readonly InputActivity _activity;
        private readonly System.Windows.Forms.Timer _chestTimer;

        private volatile bool _claimBusy;
        private volatile bool _synthBusy;
        private volatile bool _repairBusy;
        private bool _exiting;
        private DateTime _lastUpdateNotice = DateTime.MinValue;
        private DateTime _lastAutoRepair = DateTime.MinValue;

        public TrayApp(AppConfig config, string[] args)
        {
            _config = config;
            _config.Normalize();
            Theme.SetTheme(_config.ui_theme);

            _marshal = new Control();
            IntPtr forceHandle = _marshal.Handle;

            _tappo = new TappoManager(_config, ConfirmPatch, SetStatus);

            _icon = LoadIcon();
            _notifyIcon = new NotifyIcon();
            _notifyIcon.Icon = _icon;
            _notifyIcon.Text = "鸣潮桌宠助手";
            _notifyIcon.Visible = true;
            _notifyIcon.DoubleClick += delegate { ShowSettings(); };

            _menu = new ContextMenuStrip();
            _menu.Renderer = new PastelMenuRenderer();
            _menu.BackColor = Theme.Panel;
            _menu.ForeColor = Theme.Text;
            _menu.Font = Theme.FontBody;


            _menu.Padding = new Padding(4, 5, 4, 5);
            _menu.DropShadowEnabled = true;

            _statusItem = new ToolStripMenuItem("状态: 启动中...");
            _statusItem.Enabled = false;
            _statusItem.ForeColor = Theme.TextSub;
            _statusItem.Font = Theme.FontSmall;

            _f15Item = new ToolStripMenuItem("F15 自动连按（模拟键盘输入）");
            _f15Item.Checked = _config.f15_enabled;
            _f15Item.Click += delegate { ToggleF15(); };

            _f15SpeedItem = new ToolStripMenuItem("F15 连按速度");
            int[] presetSpeeds = new int[] { 10, 20, 50, 100, 200, 500, 1000 };
            foreach (int preset in presetSpeeds)
            {
                int interval = preset;
                ToolStripMenuItem speedItem = new ToolStripMenuItem(SpeedLabel(interval));
                speedItem.Tag = interval;
                speedItem.Click += delegate { SetF15Speed(interval); };
                _f15SpeedItem.DropDownItems.Add(speedItem);
            }
            _f15SpeedItem.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem customSpeed = new ToolStripMenuItem("自定义（打开设置）...");
            customSpeed.Click += delegate { ShowSettings(); };
            _f15SpeedItem.DropDownItems.Add(customSpeed);

            _pauseItem = new ToolStripMenuItem("安全连按（键鼠活动时自动降速）");
            _pauseItem.Checked = _config.pause_while_typing;
            _pauseItem.Click += delegate { TogglePauseWhileTyping(); };

            _themeTappoItem = new ToolStripMenuItem("旧版 · Tappo 暖棕");
            _themeTappoItem.Click += delegate { SwitchTheme(UiTheme.Tappo); };
            _themePhrolovaItem = new ToolStripMenuItem("新版 · 弗洛洛 彼岸花");
            _themePhrolovaItem.Click += delegate { SwitchTheme(UiTheme.Phrolova); };
            _themeItem = new ToolStripMenuItem("界面风格");
            _themeItem.DropDownItems.Add(_themeTappoItem);
            _themeItem.DropDownItems.Add(_themePhrolovaItem);
            _themeItem.DropDownOpening += delegate { RefreshThemeChecks(); };



            _repairItem = new ToolStripMenuItem("修复 / 重启 Tappo 连接");
            _repairItem.Click += delegate { StartRepair(); };

            _settingsItem = new ToolStripMenuItem("设置...");
            _settingsItem.Click += delegate { ShowSettings(); };

            _logItem = new ToolStripMenuItem("打开日志文件夹");
            _logItem.Click += delegate { OpenLogFolder(); };

            _restoreItem = new ToolStripMenuItem("还原 Tappo 原文件（取消补丁）");
            _restoreItem.Click += delegate { RestoreTappo(); };

            _exitItem = new ToolStripMenuItem("退出");
            _exitItem.Click += delegate { ExitApp(); };

            _menu.Items.Add(_statusItem);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_f15Item);
            _menu.Items.Add(_f15SpeedItem);
            _menu.Items.Add(_pauseItem);
            _menu.Items.Add(_themeItem);
            _menu.Items.Add(_repairItem);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_settingsItem);
            _menu.Items.Add(_logItem);
            _menu.Items.Add(_restoreItem);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_exitItem);
            _notifyIcon.ContextMenuStrip = _menu;

            _activity = new InputActivity();
            _activity.Enabled = _config.pause_while_typing;
            _activity.Start();
            _keys = new KeyScheduler(delegate(long count) { Log.Info("F15 连按已累计注入 " + count + " 次"); }, _activity);
            _keys.Start();

            _chestTimer = new System.Windows.Forms.Timer();
            _chestTimer.Tick += delegate { StartChestCheck(false); };

            ApplyTimers();
            RefreshTrayText();
            RefreshThemeChecks();

            ThreadPool.QueueUserWorkItem(delegate(object state) { InitSequence(); });

            if (args != null)
            {
                if (Array.IndexOf(args, "--settings") >= 0)
                    OnUi(delegate { ShowSettings(); });
                if (Array.IndexOf(args, "--check") >= 0)
                    OnUi(delegate { StartChestCheck(true); });
                if (Array.IndexOf(args, "--synth") >= 0)
                    OnUi(delegate { StartSynthCheck(true); });
            }
        }

        // ---------------- startup ----------------

        private void SwitchTheme(UiTheme theme)
        {
            if (Theme.Current == theme) return;
            Theme.SetTheme(theme);
            _config.ui_theme = Theme.ThemeId;
            _config.Save();
            _menu.BackColor = Theme.MenuBg;
            _menu.ForeColor = Theme.Text;
            RefreshThemeChecks();
            RefreshTrayText();
            SetStatus(Theme.IsPhrolova ? "界面风格：弗洛洛 · 彼岸花" : "界面风格：Tappo · 暖棕");
            Log.Info("界面风格切换: " + (Theme.IsPhrolova ? "phrolova" : "tappo"));
        }

        private void RefreshThemeChecks()
        {
            if (_themeTappoItem == null || _themePhrolovaItem == null) return;
            _themeTappoItem.Checked = !Theme.IsPhrolova;
            _themePhrolovaItem.Checked = Theme.IsPhrolova;
        }

        private void InitSequence()
        {
            try
            {
                Log.CleanupOldLogs(Log.DirectoryPath, 7);
                string integrity = NativeMethods.GetCurrentIntegrityLevel();
                Log.Info("助手进程完整性级别: " + integrity);
                if (integrity == "Low" || integrity == "Untrusted")
                    Log.Warn("助手正以低完整性级别运行（可能位于受限目录），可能无法写入 Tappo 目录；请把助手移到普通目录后重新运行");
                SetStatus("准备就绪");
                SetStatus("正在连接 Tappo...");
                string error;
                int port = _tappo.EnsureReady(out error);
                if (port <= 0)
                {
                    Log.Warn("自动领取未就绪: " + error);
                    SetStatus("自动领取未就绪: " + error);
                    Balloon("自动领取未就绪", error, ToolTipIcon.Warning);
                    return;
                }
                SetStatus("已连接 Tappo（端口 " + port + "）");
                Thread.Sleep(2500);
                RunChestCheck(false);
            }
            catch (Exception ex)
            {
                Log.Error("初始化失败: " + ex);
                SetStatus("初始化失败: " + ex.Message);
            }
        }

        // ---------------- menu actions ----------------

        private void ToggleF15()
        {
            _config.f15_enabled = !_config.f15_enabled;
            _f15Item.Checked = _config.f15_enabled;
            _config.Save();
            ApplyTimers();
            RefreshTrayText();
            SetStatus(_config.f15_enabled ? "F15 连按已开启" : "F15 连按已关闭");
            Log.Info("F15 连按: " + (_config.f15_enabled ? "开启，间隔 " + _config.f15_interval_ms + "ms" : "关闭"));
        }

        private void TogglePauseWhileTyping()
        {
            _config.pause_while_typing = !_config.pause_while_typing;
            _pauseItem.Checked = _config.pause_while_typing;
            _config.Save();
            ApplyTimers();
            SetStatus(_config.pause_while_typing ? "安全连按已开启（键鼠活动时自动降速）" : "安全连按已关闭（持续连按，可能与键鼠输入冲突）");
            Log.Info("安全连按: " + (_config.pause_while_typing ? "开启" : "关闭"));
            if (!_config.pause_while_typing)
            {
                Balloon("安全连按已关闭", "F15 将持续连按，可能与你打字/玩游戏抢按键，建议重新开启。", ToolTipIcon.Warning);
            }
        }

        private static string SpeedLabel(int ms)
        {
            double times = 1000.0 / ms;
            string text = times >= 1 ? times.ToString("0.#", CultureInfo.InvariantCulture) : times.ToString("0.##", CultureInfo.InvariantCulture);
            return text + " 次/秒（" + ms + "ms）";
        }

        private void SetF15Speed(int intervalMs)
        {
            _config.f15_interval_ms = intervalMs;
            _config.Normalize();
            _config.Save();
            ApplyTimers();
            RefreshSpeedMenu();
            RefreshTrayText();
            SetStatus("F15 连按速度已调整为 " + SpeedLabel(_config.f15_interval_ms));
            Log.Info("F15 连按速度改为 " + SpeedLabel(_config.f15_interval_ms));
        }

        private void RefreshSpeedMenu()
        {
            foreach (ToolStripItem item in _f15SpeedItem.DropDownItems)
            {
                ToolStripMenuItem mi = item as ToolStripMenuItem;
                if (mi == null || mi.Tag == null) continue;
                int ms = Convert.ToInt32(mi.Tag, CultureInfo.InvariantCulture);
                mi.Checked = (ms == _config.f15_interval_ms);
            }
        }

        private void StartRepair()
        {
            SetStatus("正在修复 Tappo 连接...");
            ThreadPool.QueueUserWorkItem(delegate(object state)
            {
                string error;
                int port = _tappo.EnsureReady(out error);
                if (port <= 0)
                {
                    SetStatus("修复失败: " + error);
                    Balloon("修复失败", error, ToolTipIcon.Error);
                    return;
                }
                SetStatus("已连接 Tappo（端口 " + port + "）");
                Balloon("连接成功", "已连接到 Tappo 调试端口 " + port, ToolTipIcon.Info);
                RunChestCheck(true);
            });
        }

        private void RestoreTappo()
        {
            object answer = OnUiSync(delegate
            {
                return (object)MessageBox.Show(
                    "将关闭 Tappo、还原 WuwaTappo.exe 原始文件，然后重新启动 Tappo。\n\n还原后自动领取宝箱功能将不可用（F15 连按不受影响）。\n\n是否继续？",
                    "还原 Tappo 原文件", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            });
            if (answer == null || (DialogResult)answer != DialogResult.Yes) return;
            SetStatus("正在还原 Tappo...");
            ThreadPool.QueueUserWorkItem(delegate(object state)
            {
                string error;
                if (_tappo.RestoreOriginal(out error))
                {
                    _config.Save();
                    SetStatus("已还原 Tappo 原文件（重新打补丁后自动恢复宝箱领取）");
                    Balloon("已还原", "Tappo 原始文件已恢复。重新打补丁后会自动恢复宝箱领取。", ToolTipIcon.Info);
                }
                else
                {
                    SetStatus("还原失败: " + error);
                    Balloon("还原失败", error, ToolTipIcon.Error);
                }
            });
        }

        private void ShowSettings()
        {
            using (SettingsForm form = new SettingsForm(_config, _tappo))
            {
                DialogResult r = form.ShowDialog();
                if (r != DialogResult.OK) return;
                _config.Save();
                Theme.SetTheme(_config.ui_theme);
                _menu.BackColor = Theme.MenuBg;
                _menu.ForeColor = Theme.Text;
                _f15Item.Checked = _config.f15_enabled;
                _pauseItem.Checked = _config.pause_while_typing;

                RefreshThemeChecks();
                _menu.Refresh();
                ApplyTimers();
                RefreshTrayText();
                Log.Info("设置已保存: F15=" + _config.f15_enabled + " 间隔=" + _config.f15_interval_ms
                    + "ms 端口=" + _config.debug_port);
                ThreadPool.QueueUserWorkItem(delegate(object state)
                {
                    string error;
                    int port = _tappo.EnsureReady(out error);
                    if (port <= 0) SetStatus("自动领取未就绪: " + error);
                    else { SetStatus("已连接 Tappo（端口 " + port + "）"); RunChestCheck(false); }
                });
            }
        }

        private void OpenLogFolder()
        {
            try
            {
                string dir = Log.DirectoryPath;
                if (string.IsNullOrEmpty(dir)) dir = AppConfig.ResolveConfigDirectory();
                if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch (Exception ex) { Log.Warn("打开日志目录失败: " + ex.Message); }
        }

        private void ExitApp()
        {
            if (_exiting) return;
            _exiting = true;
            try { _keys.Dispose(); } catch { }
            try { if (_activity != null) _activity.Dispose(); } catch { }
            try { _chestTimer.Stop(); } catch { }
            try { _notifyIcon.Visible = false; _notifyIcon.Dispose(); } catch { }
            Log.Info("助手退出");
            ExitThread();
        }

        // ---------------- timers ----------------

        private void ApplyTimers()
        {
            try
            {
                _keys.IntervalMs = _config.f15_interval_ms;
                _keys.Enabled = _config.f15_enabled;
                if (_activity != null) _activity.Enabled = _config.pause_while_typing;

                // 宝箱自动领取：每 10 秒检测一次（固定，无设置项）
                _chestTimer.Interval = 10000;
                _chestTimer.Start();
            }
            catch (Exception ex) { Log.Warn("应用定时器失败: " + ex.Message); }
        }


        private void StartSynthCheck(bool manual)
        {
            if (_synthBusy) return;
            if (!manual && !_config.auto_synthesize_enabled) return;
            ThreadPool.QueueUserWorkItem(delegate(object state) { RunSynthCheck(manual); });
        }

        private void RunSynthCheck(bool manual)
        {
            if (_synthBusy) return;
            _synthBusy = true;
            try
            {
                // 自动合成需要 Tappo 已连接；定时检查不会主动重启 Tappo，避免打断游戏
                bool ready = false;
                try { ready = Cdp.FindPage(_config.debug_port, TappoManager.MainPageUrl, null, 2000) != null; }
                catch { ready = false; }
                if (!ready)
                {
                    if (!manual)
                    {
                        Log.Warn("自动合成跳过: 未连接 Tappo（调试端口 " + _config.debug_port + "）");
                        return;
                    }
                    SetStatus("未连接 Tappo，正在尝试恢复...");
                    string error;
                    int port = _tappo.EnsureReady(out error);
                    if (port <= 0)
                    {
                        Log.Warn("自动合成失败（连接）: " + error);
                        SetStatus("自动合成失败: " + error);
                        return;
                    }
                    SetStatus("已连接 Tappo（端口 " + port + "）");
                }

                SetStatus("自动合成：检查中...");
                SynthOutcome outcome = Synthesizer.Run(_config.debug_port, SetStatus);
                Log.Info(outcome.Detail ?? "自动合成：完成");
                SetStatus(outcome.Detail ?? "自动合成：完成");
                if (outcome.SuccessCount > 0)
                    Balloon("自动合成完成", outcome.Detail, ToolTipIcon.Info);
                else if (manual || outcome.NotEnough)
                    Balloon("自动合成", outcome.Detail, ToolTipIcon.Info);
            }
            catch (Exception ex)
            {
                Log.Error("自动合成异常: " + ex);
                SetStatus("自动合成异常: " + ex.Message);
            }
            finally
            {
                _synthBusy = false;
            }
        }

        /// <summary>检测到 Tappo 更新覆盖了补丁后，自动重新打补丁并重启 Tappo。</summary>
        private void AutoRepairAfterUpdate()
        {
            if (_repairBusy) return;
            _repairBusy = true;
            try
            {
                string error;
                int port = _tappo.EnsureReady(out error);
                if (port > 0)
                {
                    Log.Info("Tappo 更新已自动适配，重新连接端口 " + port);
                    SetStatus("Tappo 已更新并自动重新打补丁（端口 " + port + "）");
                    Balloon("Tappo 更新已自动适配", "已自动重新打补丁并重启 Tappo，宝箱检测已恢复。", ToolTipIcon.Info);
                    _lastUpdateNotice = DateTime.MinValue;
                    Thread.Sleep(3000);
                    StartChestCheck(false);
                }
                else
                {
                    Log.Warn("Tappo 更新后自动修复失败: " + error);
                    SetStatus("Tappo 更新后自动修复失败: " + error);
                    Balloon("Tappo 更新后需要手动修复", error, ToolTipIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                Log.Error("Tappo 更新自动修复异常: " + ex);
                SetStatus("Tappo 更新自动修复异常: " + ex.Message);
            }
            finally { _repairBusy = false; }
        }

        private void StartChestCheck(bool manual)
        {
            if (_claimBusy) return;
            ThreadPool.QueueUserWorkItem(delegate(object state) { RunChestCheck(manual); });
        }

        private void RunChestCheck(bool manual)
        {
            if (_claimBusy) return;
            _claimBusy = true;
            try
            {

                bool pageReady = false;
                try
                {
                    CdpPage page = Cdp.FindPage(_config.debug_port, TappoManager.MainPageUrl, null, 2000);
                    pageReady = page != null;
                }
                catch { pageReady = false; }

                if (!pageReady)
                {
                    if (!manual)
                    {
                        string exePath = _tappo.ResolveExePath();
                        PatchState patch = PatchState.Unknown;
                        if (!string.IsNullOrEmpty(exePath))
                        {
                            int patchedPort;
                            patch = _tappo.InspectPatch(exePath, out patchedPort);
                        }
                        if (patch == PatchState.Unpatched)
                        {
                            Log.Warn("检测到 Tappo 程序未打补丁（可能刚刚更新过），自动领取已暂停");
                            if (_config.patch_consent && !_repairBusy && (DateTime.Now - _lastAutoRepair).TotalSeconds > 90)
                            {
                                _lastAutoRepair = DateTime.Now;
                                Log.Info("检测到 Tappo 更新，触发自动重新打补丁");
                                SetStatus("检测到 Tappo 已更新，正在自动重新打补丁...");
                                ThreadPool.QueueUserWorkItem(delegate(object state) { AutoRepairAfterUpdate(); });
                            }
                            else if (!_repairBusy)
                            {
                                SetStatus("检测到 Tappo 已更新，需要重新打补丁");
                                if ((DateTime.Now - _lastUpdateNotice).TotalMinutes > 5)
                                {
                                    _lastUpdateNotice = DateTime.Now;
                                    Balloon("Tappo 似乎更新了",
                                        "自动领取需要重新打补丁：右键托盘 →「修复 / 重启 Tappo 连接」；或重新打开助手即可自动处理。",
                                        ToolTipIcon.Warning);
                                }
                            }
                        }
                        else
                        {
                            SetStatus("Tappo 未运行或未连接，跳过本次宝箱检测");
                        }
                        Log.Warn("宝箱检测跳过: 未找到 Tappo 页面（调试端口 " + _config.debug_port + "）");
                        return;
                    }
                    SetStatus("未连接 Tappo，正在尝试恢复...");
                    string error;
                    int port = _tappo.EnsureReady(out error);
                    if (port <= 0)
                    {
                        SetStatus("自动领取失败: " + error);
                        Log.Warn("宝箱检测失败（连接）: " + error);
                        return;
                    }
                }

                ClaimOutcome outcome = ChestClaimer.Run(_config, SetStatus);
                Log.Info("宝箱检测结果: " + outcome.Detail);
                SetStatus(outcome.Detail);
                if (outcome.Succeeded > 0)
                {
                    Balloon("宝箱已自动领取", outcome.Detail, ToolTipIcon.Info);
                    if (_config.auto_synthesize_enabled)
                    {
                        Log.Info("宝箱领取成功，触发自动合成检测");
                        StartSynthCheck(false);
                    }
                }
                else if (outcome.AnyChest)
                    Balloon("宝箱领取异常", outcome.Detail, ToolTipIcon.Warning);
            }
            catch (Exception ex)
            {
                Log.Error("宝箱检测异常: " + ex);
                SetStatus("宝箱检测异常: " + ex.Message);
            }
            finally
            {
                _claimBusy = false;
            }
        }

        // ---------------- ui helpers ----------------

        private bool ConfirmPatch()
        {
            object r = OnUiSync(delegate
            {
                return (object)(MessageBox.Show(
                    "自动领取宝箱需要给 WuwaTappo.exe 打一个『等长字节补丁』，在本机开启 WebView2 调试端口（仅监听 127.0.0.1）。\n\n" +
                    "· 修改前会自动备份为 WuwaTappo.exe.wuwa-helper.bak\n" +
                    "· 菜单里可随时『还原 Tappo 原文件』\n" +
                    "· Tappo 更新后需要重新打补丁\n" +
                    "· 打补丁需要重启 Tappo（会短暂关闭桌宠）\n\n是否继续？",
                    "Wuwa Tappo 助手", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button1) == DialogResult.Yes);
            });
            return r != null && (bool)r;
        }

        private void SetStatus(string text)
        {
            if (text == null) return;
            OnUi(delegate
            {
                string shown = text;
                if (shown.Length > 90) shown = shown.Substring(0, 90) + "...";
                _statusItem.Text = "状态: " + shown;
                RefreshTrayText();
                RefreshTrayTooltip(shown);
            });
        }

        private void RefreshTrayText()
        {
            string f15 = _config.f15_enabled ? ("开 " + (1000.0 / _config.f15_interval_ms).ToString("0.#", CultureInfo.InvariantCulture) + "次/秒") : "关";
            string chest = "10秒自动";
            string text = "鸣潮桌宠助手 | F15 " + f15 + " | 宝箱 " + chest;
            if (text.Length > 63) text = "桌宠助手 | F15 " + f15 + " | 宝箱 " + chest;
            try { _notifyIcon.Text = text; } catch { }
        }

        private void RefreshTrayTooltip(string status)
        {
            try
            {
                string text = "鸣潮桌宠助手 | " + status;
                if (text.Length > 63) text = text.Substring(0, 60) + "...";
                _notifyIcon.Text = text;
            }
            catch { }
        }

        private void Balloon(string title, string text, ToolTipIcon icon)
        {
            OnUi(delegate
            {
                try
                {
                    if (text != null && text.Length > 250) text = text.Substring(0, 250) + "...";
                    _notifyIcon.ShowBalloonTip(4000, title, text, icon);
                }
                catch { }
            });
        }

        private void OnUi(System.Windows.Forms.MethodInvoker action)
        {
            try
            {
                if (_marshal.IsHandleCreated) _marshal.BeginInvoke(action);
                else action();
            }
            catch { }
        }

        private object OnUiSync(Func<object> func)
        {
            try
            {
                if (_marshal.IsHandleCreated && _marshal.InvokeRequired) return _marshal.Invoke(func);
                return func();
            }
            catch { return null; }
        }

        private static Icon LoadIcon()
        {
            try
            {
                Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (icon != null) return icon;
            }
            catch { }
            return SystemIcons.Application;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { _notifyIcon.Dispose(); } catch { }
                try { _menu.Dispose(); } catch { }
                try { _marshal.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }
    }
}
