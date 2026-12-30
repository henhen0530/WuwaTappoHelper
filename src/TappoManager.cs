using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace TappoHelper
{
    internal enum PatchState
    {
        Unknown = 0,
        NotFound = 1,
        Unsupported = 2,
        Unpatched = 3,
        Patched = 4
    }

    /// <summary>
    /// Locates Wuwa Tappo, patches it (equal-length byte patch that enables the local
    /// WebView2 debugging port) and keeps it running so the helper can talk to it via CDP.
    /// </summary>
    internal sealed class TappoManager
    {
        public const string MainPageUrl = "http://tauri.localhost/#/";
        public const string PatchNeedle = "--disable-features=msWebOOUI,msPdfOOUI,msSmartScreenProtection";
        public const string PatchMarker = "--remote-debugging-port=";

        private readonly AppConfig _config;
        private readonly Func<bool> _confirmPatch;
        private readonly Action<string> _status;

        public TappoManager(AppConfig config, Func<bool> confirmPatch, Action<string> status)
        {
            _config = config;
            _confirmPatch = confirmPatch;
            _status = status;
        }

        private void Status(string text)
        {
            try { if (_status != null) _status(text); }
            catch { }
        }

        // ---------------- path discovery ----------------

        public string ResolveExePath()
        {
            if (_config != null && !string.IsNullOrEmpty(_config.tappo_exe_path) && File.Exists(_config.tappo_exe_path))
                return _config.tappo_exe_path;

            // 1) running process
            try
            {
                foreach (Process p in Process.GetProcessesByName("WuwaTappo"))
                {
                    try
                    {
                        if (!string.IsNullOrEmpty(p.MainModule.FileName) && File.Exists(p.MainModule.FileName))
                            return p.MainModule.FileName;
                    }
                    catch { }
                }
            }
            catch { }

            // 2) uninstall registry entries
            string fromRegistry = FindFromRegistry();
            if (fromRegistry != null) return fromRegistry;

            // 3) desktop shortcut
            string fromShortcut = FindFromDesktopShortcut();
            if (fromShortcut != null) return fromShortcut;

            // 4) common install locations
            string[] candidates = new string[]
            {
                @"E:\WuwaTappo\WuwaTappo.exe",
                @"D:\WuwaTappo\WuwaTappo.exe",
                @"C:\WuwaTappo\WuwaTappo.exe",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"WuwaTappo\WuwaTappo.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"WuwaTappo\WuwaTappo.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\WuwaTappo\WuwaTappo.exe")
            };
            foreach (string c in candidates)
            {
                if (File.Exists(c)) return c;
            }
            return null;
        }

        private static string FindFromRegistry()
        {
            string[] uninstallRoots = new string[]
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };
            RegistryKey[] roots = new RegistryKey[] { Registry.CurrentUser, Registry.LocalMachine };
            foreach (RegistryKey root in roots)
            {
                foreach (string sub in uninstallRoots)
                {
                    try
                    {
                        using (RegistryKey key = root.OpenSubKey(sub))
                        {
                            if (key == null) continue;
                            foreach (string name in key.GetSubKeyNames())
                            {
                                using (RegistryKey app = key.OpenSubKey(name))
                                {
                                    if (app == null) continue;
                                    string displayName = app.GetValue("DisplayName") as string;
                                    if (displayName == null || displayName.IndexOf("Wuwa Tappo", StringComparison.OrdinalIgnoreCase) < 0)
                                        continue;
                                    string icon = CleanPath(app.GetValue("DisplayIcon") as string);
                                    if (icon != null && File.Exists(icon)) return icon;
                                    string location = CleanPath(app.GetValue("InstallLocation") as string);
                                    if (location != null)
                                    {
                                        string exe = Path.Combine(location, "WuwaTappo.exe");
                                        if (File.Exists(exe)) return exe;
                                    }
                                }
                            }
                        }
                    }
                    catch { }
                }
            }
            return null;
        }

        private static string CleanPath(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            string s = raw.Trim();
            if (s.StartsWith("\"", StringComparison.Ordinal))
            {
                int end = s.IndexOf('"', 1);
                if (end > 0) s = s.Substring(1, end - 1);
            }
            else
            {
                // strip ",0" index suffix
                int comma = s.IndexOf(',');
                if (comma > 0) s = s.Substring(0, comma);
                s = s.Trim();
            }
            return File.Exists(s) ? s : null;
        }

        private static string FindFromDesktopShortcut()
        {
            try
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string common = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
                foreach (string dir in new string[] { desktop, common })
                {
                    if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
                    foreach (string file in Directory.GetFiles(dir, "*.lnk"))
                    {
                        try
                        {
                            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                            if (shellType == null) return null;
                            object shell = Activator.CreateInstance(shellType);
                            dynamic shortcut = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { file });
                            string target = Convert.ToString(shortcut.TargetPath, CultureInfo.InvariantCulture);
                            if (!string.IsNullOrEmpty(target) && File.Exists(target) &&
                                string.Equals(Path.GetFileName(target), "WuwaTappo.exe", StringComparison.OrdinalIgnoreCase))
                                return target;
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return null;
        }

        // ---------------- patch handling ----------------

        public PatchState InspectPatch(string exePath, out int patchedPort)
        {
            patchedPort = 0;
            if (exePath == null || !File.Exists(exePath)) return PatchState.NotFound;
            byte[] bytes;
            try { bytes = File.ReadAllBytes(exePath); }
            catch { return PatchState.Unknown; }

            byte[] marker = Encoding.ASCII.GetBytes(PatchMarker);
            int m = IndexOfBytes(bytes, marker, 0);
            if (m >= 0)
            {
                int i = m + marker.Length;
                int start = i;
                while (i < bytes.Length && bytes[i] >= (byte)'0' && bytes[i] <= (byte)'9') i++;
                if (i > start)
                {
                    try { patchedPort = int.Parse(Encoding.ASCII.GetString(bytes, start, i - start), CultureInfo.InvariantCulture); }
                    catch { patchedPort = 0; }
                }
                return PatchState.Patched;
            }

            byte[] needle = Encoding.ASCII.GetBytes(PatchNeedle);
            if (IndexOfBytes(bytes, needle, 0) >= 0) return PatchState.Unpatched;
            return PatchState.Unsupported;
        }

        private bool ApplyPatch(string exePath, int port, out string error)
        {
            error = null;
            try
            {
                byte[] bytes = File.ReadAllBytes(exePath);
                byte[] needle = Encoding.ASCII.GetBytes(PatchNeedle);
                int idx = IndexOfBytes(bytes, needle, 0);
                if (idx < 0) { error = "未找到可写入的补丁位置（Tappo 版本可能已更新）"; return false; }

                byte[] replacement = Encoding.ASCII.GetBytes(PatchMarker + port.ToString(CultureInfo.InvariantCulture));
                if (replacement.Length > needle.Length)
                {
                    error = "调试端口号过长";
                    return false;
                }
                for (int i = 0; i < needle.Length; i++)
                    bytes[idx + i] = i < replacement.Length ? replacement[i] : (byte)0x20;

                FileAttributes attrs = File.GetAttributes(exePath);
                if ((attrs & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                    File.SetAttributes(exePath, attrs & ~FileAttributes.ReadOnly);

                File.WriteAllBytes(exePath, bytes);
                return true;
            }
            catch (Exception ex)
            {
                error = "写入补丁失败: " + ex.Message;
                return false;
            }
        }

        private bool ReversePatch(string exePath, string backupPath, out string error)
        {
            error = null;
            try
            {
                byte[] bytes = File.ReadAllBytes(exePath);
                byte[] original = Encoding.ASCII.GetBytes(PatchNeedle);
                byte[] marker = Encoding.ASCII.GetBytes(PatchMarker);
                int m = IndexOfBytes(bytes, marker, 0);
                if (m >= 0 && m + original.Length <= bytes.Length)
                {
                    // our patch keeps the same total length: marker + port digits + spaces
                    int end = m + original.Length;
                    bool pad = true;
                    for (int i = m + marker.Length; i < end; i++)
                    {
                        byte b = bytes[i];
                        bool ok = (b >= (byte)'0' && b <= (byte)'9') || b == 0x20;
                        if (!ok) { pad = false; break; }
                    }
                    if (pad)
                    {
                        for (int i = 0; i < original.Length; i++) bytes[m + i] = original[i];
                        File.WriteAllBytes(exePath, bytes);
                        return true;
                    }
                }
                if (backupPath != null && File.Exists(backupPath))
                {
                    File.Copy(backupPath, exePath, true);
                    return true;
                }
                error = "无法还原: 未找到补丁位置或备份文件";
                return false;
            }
            catch (Exception ex)
            {
                error = "还原失败: " + ex.Message;
                return false;
            }
        }

        private string GetBackupPath(string exePath)
        {
            string version = "unknown";
            try
            {
                FileVersionInfo info = FileVersionInfo.GetVersionInfo(exePath);
                if (!string.IsNullOrEmpty(info.FileVersion)) version = info.FileVersion;
            }
            catch { }
            foreach (char c in Path.GetInvalidFileNameChars())
                version = version.Replace(c, '_');
            return exePath + ".wuwa-helper." + version + ".bak";
        }

        /// <summary>Finds an existing backup for the current exe version (if any).</summary>
        private string FindBackupPath(string exePath)
        {
            string exact = GetBackupPath(exePath);
            if (File.Exists(exact)) return exact;
            return null;
        }

        // ---------------- process control ----------------

        private string ExeName(string exePath)
        {
            return Path.GetFileNameWithoutExtension(exePath);
        }

        public bool IsTappoRunning(string exePath)
        {
            if (exePath == null) return false;
            string name = ExeName(exePath);
            try
            {
                foreach (Process p in Process.GetProcessesByName(name)) return true;
            }
            catch { }
            return false;
        }

        public void ShutdownTappo(string exePath)
        {
            if (exePath == null) return;
            string name = ExeName(exePath);
            List<Process> procs = new List<Process>();
            try
            {
                foreach (Process p in Process.GetProcessesByName(name)) procs.Add(p);
            }
            catch { }
            if (procs.Count == 0) return;

            Status("正在关闭 Tappo...");
            foreach (Process p in procs)
            {
                try
                {
                    foreach (IntPtr hWnd in NativeMethods.FindProcessWindows(p.Id))
                    {
                        string title = NativeMethods.GetWindowTitle(hWnd);
                        if (!string.IsNullOrEmpty(title)) NativeMethods.PostMessage(hWnd, NativeMethods.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    }
                }
                catch { }
            }
            // wait up to 4 seconds for graceful exit
            for (int i = 0; i < 40; i++)
            {
                if (!IsTappoRunning(exePath)) return;
                Thread.Sleep(100);
            }
            foreach (Process p in procs)
            {
                try { if (!p.HasExited) p.Kill(); } catch { }
            }
            for (int i = 0; i < 50; i++)
            {
                if (!IsTappoRunning(exePath)) return;
                Thread.Sleep(100);
            }
            Log.Warn("Tappo 进程似乎仍在运行");
        }

        public void StartTappo(string exePath)
        {
            Status("正在启动 Tappo...");
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = exePath;
            psi.WorkingDirectory = Path.GetDirectoryName(exePath);
            psi.UseShellExecute = true;
            Process.Start(psi);
            Thread.Sleep(1200);
        }

        // ---------------- orchestration ----------------

        /// <summary>
        /// Makes sure the patch is in place, Tappo is running and the CDP debug endpoint answers.
        /// Returns the debug port in use, or 0 on failure.
        /// </summary>
        public int EnsureReady(out string error)
        {
            error = null;
            string exe = ResolveExePath();
            if (exe == null)
            {
                error = "未找到 WuwaTappo.exe，请在设置里手动指定安装路径";
                return 0;
            }
            if (string.IsNullOrEmpty(_config.tappo_exe_path) || !File.Exists(_config.tappo_exe_path))
            {
                // 配置里的路径为空或已失效（换了设备 / Tappo 换了安装位置）时，保存自动探测到的路径
                _config.tappo_exe_path = exe;
                _config.Save();
            }

            int port;
            PatchState state = InspectPatch(exe, out port);
            Status("检查 Tappo 补丁状态...");
            Log.Info("Tappo 路径: " + exe + "，补丁状态: " + state.ToString());

            if (state == PatchState.NotFound || state == PatchState.Unknown)
            {
                error = "无法读取 Tappo 程序文件";
                return 0;
            }
            if (state == PatchState.Unsupported)
            {
                error = "当前 Tappo 版本不支持自动打补丁（版本可能已更新，请反馈日志）";
                return 0;
            }

            if (state == PatchState.Unpatched)
            {
                if (!_config.patch_consent)
                {
                    bool ok = _confirmPatch != null && _confirmPatch();
                    if (!ok)
                    {
                        error = "未同意给 Tappo 打补丁，自动领取功能无法使用";
                        return 0;
                    }
                    _config.patch_consent = true;
                    _config.Save();
                }
                if (IsTappoRunning(exe))
                {
                    Status("需要重启 Tappo 以应用补丁...");
                    ShutdownTappo(exe);
                    if (IsTappoRunning(exe)) Log.Warn("关闭 Tappo 未成功，仍尝试继续打补丁...");
                }
                string backup = GetBackupPath(exe);
                try
                {
                    if (!File.Exists(backup)) File.Copy(exe, backup);
                }
                catch (Exception ex)
                {
                    Log.Warn("备份 Tappo 失败: " + ex.Message);
                }
                string patchError;
                if (!ApplyPatch(exe, _config.debug_port, out patchError))
                {
                    error = PatchErrorHint(patchError);
                    return 0;
                }
                Log.Info("已为 Tappo 写入调试端口补丁: " + _config.debug_port);
                port = _config.debug_port;
                int verifyPort;
                if (InspectPatch(exe, out verifyPort) != PatchState.Patched)
                {
                    error = "补丁写入后校验失败，请检查文件权限";
                    return 0;
                }
            }
            else if (state == PatchState.Patched && port != _config.debug_port)
            {
                Status("更新调试端口补丁...");
                if (IsTappoRunning(exe)) ShutdownTappo(exe);
                string reverseError;
                ReversePatch(exe, FindBackupPath(exe), out reverseError);
                string patchError;
                if (!ApplyPatch(exe, _config.debug_port, out patchError))
                {
                    error = PatchErrorHint(patchError);
                    return 0;
                }
                port = _config.debug_port;
            }

            if (!IsTappoRunning(exe)) StartTappo(exe);

            Status("连接 Tappo...");
            if (!WaitForMainPage(port, 20000, out error))
            {
                Log.Warn("首次连接失败: " + error + "，尝试重启 Tappo");
                if (IsTappoRunning(exe)) ShutdownTappo(exe);
                StartTappo(exe);
                if (!WaitForMainPage(port, 45000, out error)) return 0;
            }
            Log.Info("已连接到 Tappo 调试端口 " + port);
            return port;
        }

        public bool WaitForMainPage(int port, int timeoutMs, out string error)
        {
            error = null;
            DateTime deadline = DateTime.Now.AddMilliseconds(timeoutMs);
            Exception last = null;
            while (DateTime.Now < deadline)
            {
                try
                {
                    List<CdpPage> pages = Cdp.ListPages(port, 1200);
                    foreach (CdpPage p in pages)
                    {
                        if (p.Url == MainPageUrl) return true;
                    }
                }
                catch (Exception ex) { last = ex; }
                Thread.Sleep(600);
            }
            error = "调试端口未就绪" + (last != null ? "（" + last.Message + "）" : "");
            return false;
        }

        public bool RestoreOriginal(out string error)
        {
            error = null;
            string exe = ResolveExePath();
            if (exe == null) { error = "未找到 WuwaTappo.exe"; return false; }
            int port;
            PatchState state = InspectPatch(exe, out port);
            if (state != PatchState.Patched) { error = "当前没有补丁需要还原"; return false; }
            bool wasRunning = IsTappoRunning(exe);
            if (wasRunning) ShutdownTappo(exe);
            if (!ReversePatch(exe, FindBackupPath(exe), out error)) return false;
            Log.Info("已还原 Tappo 原始程序文件");
            if (wasRunning) StartTappo(exe);
            return true;
        }

        private static string PatchErrorHint(string error)
        {
            if (string.IsNullOrEmpty(error)) return error;
            if (error.IndexOf("拒绝") >= 0 || error.IndexOf("denied", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return error + "（权限不足：请右键「以管理员身份运行」助手；若仍失败，请把助手复制到普通目录如 D:\\WuwaTappoHelper 后再试，不要在受限沙箱目录里运行）";
            }
            return error;
        }

        // ---------------- helpers ----------------

        private static int IndexOfBytes(byte[] haystack, byte[] needle, int start)
        {
            if (haystack == null || needle == null || needle.Length == 0) return -1;
            int limit = haystack.Length - needle.Length;
            if (start < 0) start = 0;
            byte first = needle[0];
            for (int i = start; i <= limit; i++)
            {
                if (haystack[i] != first) continue;
                bool match = true;
                for (int j = 1; j < needle.Length; j++)
                {
                    if (haystack[i + j] != needle[j]) { match = false; break; }
                }
                if (match) return i;
            }
            return -1;
        }
    }
}
