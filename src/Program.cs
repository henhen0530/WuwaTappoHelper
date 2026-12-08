using System;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("鸣潮桌宠助手")]
[assembly: AssemblyDescription("Wuwa Tappo 桌宠增强助手：F15 自动连按 + 宝箱自动领取")]
[assembly: AssemblyProduct("WuwaTappoHelper")]
[assembly: AssemblyCompany("")]
[assembly: AssemblyVersion("1.7.2.0")]
[assembly: AssemblyFileVersion("1.7.2.0")]

namespace TappoHelper
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Global\\WuwaTappoHelper-8F2C1D90", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("鸣潮桌宠助手已经在运行了。", "Wuwa Tappo 助手",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                try
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);

                    string dir = AppConfig.ResolveConfigDirectory();
                    Log.Init(System.IO.Path.Combine(dir, "logs"));
                    Log.Info("启动 鸣潮桌宠助手 v" + Application.ProductVersion);

                    AppConfig config = AppConfig.Load();
                    Application.Run(new TrayApp(config, args));
                }
                catch (Exception ex)
                {
                    try { Log.Error("启动失败: " + ex); } catch { }
                    MessageBox.Show("启动失败: " + ex.Message, "Wuwa Tappo 助手",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
