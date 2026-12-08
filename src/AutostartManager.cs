using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace TappoHelper
{
    /// <summary>Registers the helper as an elevated logon scheduled task (no UAC prompt at logon).</summary>
    internal static class AutostartManager
    {
        public const string TaskName = "WuwaTappoHelper";

        public static bool IsEnabled()
        {
            return RunSchtasks("/Query /TN \"" + TaskName + "\"", 8000, false) == 0;
        }

        public static bool Enable(out string message)
        {
            message = null;
            string exe = Application.ExecutablePath;
            string args = "/Create /SC ONLOGON /TN \"" + TaskName + "\" /TR \"\\\"" + exe + "\\\"\" /RL HIGHEST /F";
            int code = RunSchtasks(args, 15000, true);
            if (code != 0)
            {
                message = "创建开机自启任务失败（退出码 " + code + "），可以手动把本程序加入计划任务或启动项。";
                return false;
            }
            message = "已创建开机自启计划任务（管理员权限运行，登录后自动启动）。";
            return true;
        }

        public static bool Disable(out string message)
        {
            message = null;
            int code = RunSchtasks("/Delete /TN \"" + TaskName + "\" /F", 10000, true);
            if (code != 0 && code != 1)
            {
                message = "删除开机自启任务失败（退出码 " + code + "）。";
                return false;
            }
            message = "已取消开机自启。";
            return true;
        }

        private static int RunSchtasks(string arguments, int timeoutMs, bool logWarning)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "schtasks.exe";
                psi.Arguments = arguments;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    string stdout = p.StandardOutput.ReadToEnd();
                    string stderr = p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(timeoutMs))
                    {
                        try { p.Kill(); } catch { }
                        return -1;
                    }
                    if (p.ExitCode != 0 && logWarning) Log.Warn("schtasks " + arguments + " -> " + p.ExitCode + " " + (stdout + stderr).Trim());
                    return p.ExitCode;
                }
            }
            catch (Exception ex)
            {
                Log.Warn("schtasks 调用失败: " + ex.Message);
                return -2;
            }
        }
    }
}
