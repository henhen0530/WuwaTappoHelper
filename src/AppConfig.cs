using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace TappoHelper
{
    /// <summary>User configuration persisted as JSON next to the executable (or in %APPDATA%).</summary>
    internal sealed class AppConfig
    {
        // ---- persisted fields (names must match config.json keys) ----
        public bool f15_enabled { get; set; }
        public int f15_interval_ms { get; set; }
        public bool auto_claim_enabled { get; set; }
        public int claim_check_interval_minutes { get; set; }
        public int debug_port { get; set; }
        public string tappo_exe_path { get; set; }
        public bool autostart { get; set; }
        public bool patch_consent { get; set; }
        public bool start_minimized { get; set; }
        public bool pause_while_typing { get; set; }
        public bool auto_synthesize_enabled { get; set; }
        public string ui_theme { get; set; }
        public int config_version { get; set; }

        [ScriptIgnore]
        public string ConfigPath { get; set; }

        public static AppConfig Defaults()
        {
            AppConfig c = new AppConfig();
            c.f15_enabled = true;
            c.f15_interval_ms = 1000;
            c.auto_claim_enabled = true;
            c.claim_check_interval_minutes = 1;
            c.debug_port = 9222;
            c.tappo_exe_path = "";
            c.autostart = false;
            c.patch_consent = false;
            c.start_minimized = true;
            c.pause_while_typing = true;
            c.auto_synthesize_enabled = false;
            c.ui_theme = "tappo";
            c.config_version = 4;
            return c;
        }

        public static string ResolveConfigDirectory()
        {
            string exeDir = null;
            try { exeDir = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath); }
            catch { }
            if (!string.IsNullOrEmpty(exeDir))
            {
                try
                {
                    string probe = Path.Combine(exeDir, ".write-probe");
                    File.WriteAllText(probe, "x");
                    File.Delete(probe);
                    return exeDir;
                }
                catch { }
            }
            string appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WuwaTappoHelper");
            return appData;
        }

        public static AppConfig Load()
        {
            string dir = ResolveConfigDirectory();
            string path = Path.Combine(dir, "config.json");
            AppConfig cfg = null;
            try
            {
                if (File.Exists(path))
                {
                    string text = File.ReadAllText(path, Encoding.UTF8);
                    var ser = new JavaScriptSerializer();
                    cfg = ser.Deserialize<AppConfig>(text);
                }
            }
            catch { cfg = null; }
            if (cfg == null) cfg = Defaults();
            if (cfg.config_version < 2)
            {
                cfg.pause_while_typing = true;
                cfg.config_version = 2;
            }
            if (cfg.config_version < 3)
            {
                if (string.IsNullOrEmpty(cfg.ui_theme)) cfg.ui_theme = "tappo";
                cfg.config_version = 3;
            }
            if (cfg.config_version < 4)
            {
                cfg.auto_synthesize_enabled = false;
                cfg.config_version = 4;
            }
            cfg.Normalize();
            cfg.ConfigPath = path;
            return cfg;
        }

        public void Normalize()
        {
            if (f15_interval_ms < 10) f15_interval_ms = 10;
            if (f15_interval_ms > 60000) f15_interval_ms = 60000;
            // 宝箱自动领取固定为常开、每 10 秒检测一次（界面/托盘均无设置；claim_check_interval_minutes 仅作兼容保留）
            auto_claim_enabled = true;
            claim_check_interval_minutes = 1;
            if (debug_port < 1024 || debug_port > 65535) debug_port = 9222;
            if (tappo_exe_path == null) tappo_exe_path = "";
            if (string.IsNullOrEmpty(ui_theme) || (ui_theme != "tappo" && ui_theme != "phrolova"))
                ui_theme = "tappo";
        }

        public void Save()
        {
            try
            {
                string path = ConfigPath;
                if (string.IsNullOrEmpty(path)) path = Path.Combine(ResolveConfigDirectory(), "config.json");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var ser = new JavaScriptSerializer();
                string text = ser.Serialize(this);
                // pretty print
                text = PrettyJson(text);
                File.WriteAllText(path, text, new UTF8Encoding(false));
                ConfigPath = path;
            }
            catch (Exception ex)
            {
                Log.Warn("保存配置失败: " + ex.Message);
            }
        }

        private static string PrettyJson(string json)
        {
            // tiny formatter for our flat config only
            var sb = new StringBuilder();
            var ser = new JavaScriptSerializer();
            var dict = ser.DeserializeObject(json) as System.Collections.Generic.Dictionary<string, object>;
            if (dict == null) return json;
            sb.AppendLine("{");
            int i = 0;
            foreach (var kv in dict)
            {
                sb.Append("  \"");
                sb.Append(kv.Key);
                sb.Append("\": ");
                object v = kv.Value;
                if (v == null) sb.Append("null");
                else if (v is bool) sb.Append(((bool)v) ? "true" : "false");
                else if (v is int) sb.Append(Convert.ToString(v, CultureInfo.InvariantCulture));
                else
                {
                    sb.Append("\"");
                    sb.Append(Convert.ToString(v, CultureInfo.InvariantCulture).Replace("\\", "\\\\").Replace("\"", "\\\""));
                    sb.Append("\"");
                }
                bool last = (i == dict.Count - 1);
                if (!last) sb.Append(",");
                sb.AppendLine();
                i++;
            }
            sb.Append("}");
            return sb.ToString();
        }
    }
}
