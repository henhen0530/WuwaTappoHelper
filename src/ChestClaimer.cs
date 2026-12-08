using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace TappoHelper
{
    internal sealed class ChestAnchor
    {
        public string Place;
        public bool HasButton;
        public bool Disabled;
        public bool Busy;
        public bool HitOk = true;
        public double X;
        public double Y;
        public string CountdownText;
    }

    internal sealed class PetSnapshot
    {
        public long Now;
        public long LeftChestAt;
        public long RightChestAt;
        public long TotalClick;
        public long TotalConsume;
        public long LocalClick;
        public string CountText;
        public int PopupCount;
        public bool LoggedIn = true;
        public List<ChestAnchor> Anchors = new List<ChestAnchor>();

        public string Describe()
        {
            var sb = new StringBuilder();
            if (!LoggedIn)
            {
                sb.Append("Tappo 未登录");
                return sb.ToString();
            }
            sb.Append("字符数 ").Append(CountText);
            sb.Append("，本地未上报 ").Append(LocalClick);
            string left = DescribeChest("左", LeftChestAt, Now, Anchors, "left");
            string right = DescribeChest("右", RightChestAt, Now, Anchors, "right");
            sb.Append("，").Append(left);
            sb.Append("，").Append(right);
            return sb.ToString();
        }

        private static string DescribeChest(string label, long at, long now, List<ChestAnchor> anchors, string place)
        {
            ChestAnchor anchor = null;
            foreach (ChestAnchor a in anchors) if (a.Place == place) anchor = a;
            if (anchor != null && anchor.HasButton && !anchor.Disabled && !anchor.Busy)
                return label + "箱可领取";
            if (anchor != null && anchor.HasButton && anchor.Busy)
                return label + "箱领取中";
            if (at > 0 && now > 0 && at > now)
            {
                TimeSpan remain = TimeSpan.FromMilliseconds(at - now);
                return string.Format(CultureInfo.InvariantCulture, "{0}箱倒计时 {1:00}:{2:00}", label, (int)remain.TotalMinutes, remain.Seconds);
            }
            if (at > 0 && now > 0)
                return label + "箱已到期";
            return label + "箱未知";
        }
    }

    internal sealed class ClaimOutcome
    {
        public int Clicked;
        public int Succeeded;
        public bool AnyChest;
        public string Detail;
    }

    internal static class ChestClaimer
    {
        private const string SnapshotJs = @"(function(){try{
var o={t:Date.now(),anchors:[]};
var el=document.querySelector('#app');
var pin=el&&el.__vue_app__&&el.__vue_app__.config.globalProperties.$pinia;
var st=pin&&pin.state.value.GlobalState;
o.logged=!!(st&&st.userInfo);if(st&&st.userInfo){o.left=st.userInfo.left_treasure_chest;o.right=st.userInfo.right_treasure_chest;o.total=st.userInfo.total_click_count;o.consume=st.userInfo.total_click_consume;o.local=st.localClickCount;}
o.text=(document.querySelector('.pet-info .text')||{}).textContent;
var as=document.querySelectorAll('.reward-anchor');
for(var i=0;i<as.length;i++){var a=as[i];var b=a.querySelector('.reward-btn');var it={place:a.className.indexOf('--left')>=0?'left':'right',btn:!!b};
if(b){it.disabled=!!b.disabled;it.busy=b.getAttribute('aria-busy');var r=b.getBoundingClientRect();it.x=r.left+r.width/2;it.y=r.top+r.height/2;var hp=document.elementFromPoint(it.x,it.y);it.hit=!!(hp&&hp.closest&&hp.closest('.reward-btn'));}
var t=a.querySelector('.reward-countdown__text');if(t)it.cd=t.textContent;o.anchors.push(it);}
o.popup=document.querySelectorAll('.chest-reward-popup-layer *').length;
return JSON.stringify(o);}catch(e){return 'ERR '+e;}})()";

        private const string ClickFallbackJs = @"(function(){try{
var as=document.querySelectorAll('.reward-anchor .reward-btn');
for(var i=0;i<as.length;i++){if(!as[i].disabled){as[i].click();return 'clicked['+i+']';}}
return 'none';}catch(e){return 'ERR '+e;}})()";

        public static string PageUrl { get { return TappoManager.MainPageUrl; } }

        public static PetSnapshot ReadSnapshot(Cdp cdp)
        {
            string raw = cdp.EvaluateRaw(SnapshotJs, 8000);
            if (raw == null) throw new InvalidOperationException("读取页面状态失败");
            if (raw.StartsWith("ERR", StringComparison.Ordinal)) throw new InvalidOperationException(raw);
            var ser = new JavaScriptSerializer();
            var d = ser.DeserializeObject(raw) as Dictionary<string, object>;
            if (d == null) throw new InvalidOperationException("页面状态解析失败");
            var s = new PetSnapshot();
            s.Now = ToLong(d, "t");
            s.LeftChestAt = ToLong(d, "left");
            s.RightChestAt = ToLong(d, "right");
            s.TotalClick = ToLong(d, "total");
            s.TotalConsume = ToLong(d, "consume");
            s.LocalClick = ToLong(d, "local");
            s.PopupCount = (int)ToLong(d, "popup");
            object logged;
            if (d.TryGetValue("logged", out logged) && logged != null) s.LoggedIn = Convert.ToBoolean(logged, CultureInfo.InvariantCulture);
            object text;
            if (d.TryGetValue("text", out text) && text != null) s.CountText = Convert.ToString(text, CultureInfo.InvariantCulture);
            object anchorsObj;
            if (d.TryGetValue("anchors", out anchorsObj) && anchorsObj is object[])
            {
                foreach (object item in (object[])anchorsObj)
                {
                    var ad = item as Dictionary<string, object>;
                    if (ad == null) continue;
                    var a = new ChestAnchor();
                    object v;
                    if (ad.TryGetValue("place", out v) && v != null) a.Place = Convert.ToString(v, CultureInfo.InvariantCulture);
                    if (ad.TryGetValue("btn", out v) && v != null) a.HasButton = Convert.ToBoolean(v, CultureInfo.InvariantCulture);
                    if (ad.TryGetValue("disabled", out v) && v != null) a.Disabled = Convert.ToBoolean(v, CultureInfo.InvariantCulture);
                    if (ad.TryGetValue("busy", out v) && v != null) a.Busy = Convert.ToString(v, CultureInfo.InvariantCulture) == "true";
                    if (ad.TryGetValue("hit", out v) && v != null) a.HitOk = Convert.ToBoolean(v, CultureInfo.InvariantCulture);
                    if (ad.TryGetValue("x", out v) && v != null) a.X = Convert.ToDouble(v, CultureInfo.InvariantCulture);
                    if (ad.TryGetValue("y", out v) && v != null) a.Y = Convert.ToDouble(v, CultureInfo.InvariantCulture);
                    if (ad.TryGetValue("cd", out v) && v != null) a.CountdownText = Convert.ToString(v, CultureInfo.InvariantCulture);
                    s.Anchors.Add(a);
                }
            }
            return s;
        }

        /// <summary>
        /// Detects available chests and claims them through the app's real reward buttons.
        /// </summary>
        public static ClaimOutcome Run(AppConfig config, Action<string> status)
        {
            var outcome = new ClaimOutcome();
            int port = config.debug_port;
            CdpPage page = Cdp.FindPage(port, PageUrl, null, 3000);
            if (page == null)
            {
                outcome.Detail = "未找到桌宠页面，Tappo 可能未运行";
                return outcome;
            }

            using (Cdp cdp = Cdp.Connect(page, port, 5000))
            {
                PetSnapshot snap = ReadSnapshot(cdp);
                Log.Info("宝箱检测: " + snap.Describe());
                if (status != null) status(snap.Describe());

                if (!snap.LoggedIn)
                {
                    outcome.AnyChest = false;
                    outcome.Detail = "Tappo 未登录，无法领取宝箱";
                    Log.Warn("宝箱检测: Tappo 未登录");
                    return outcome;
                }

                List<ChestAnchor> openable = OpenableAnchors(snap);
                if (openable.Count == 0)
                {
                    outcome.AnyChest = false;
                    bool blocked = false;
                    foreach (ChestAnchor a in snap.Anchors)
                    {
                        if (a.HasButton && (a.Disabled || a.Busy)) blocked = true;
                    }
                    outcome.Detail = blocked ? "宝箱已到期但暂时无法开启（字符数不足或正在处理）" : "暂无可领取宝箱";
                    return outcome;
                }

                outcome.AnyChest = true;
                long lastConsume = snap.TotalConsume;
                for (int round = 0; round < 4; round++)
                {
                    PetSnapshot current = ReadSnapshot(cdp);
                    openable = OpenableAnchors(current);
                    if (openable.Count == 0) break;
                    lastConsume = current.TotalConsume;

                    ChestAnchor anchor = openable[0];
                    string placeText = anchor.Place == "left" ? "左侧" : "右侧";
                    Log.Info("尝试领取" + placeText + "宝箱，点击坐标 " + anchor.X.ToString("F0") + "," + anchor.Y.ToString("F0"));
                    if (status != null) status("正在领取" + placeText + "宝箱...");

                    outcome.Clicked++;
                    string clickError = null;
                    if (!anchor.HitOk)
                    {
                        Log.Warn(placeText + "按钮中心被其他元素遮挡，改用 DOM 点击");
                        try { cdp.EvaluateRaw(ClickFallbackJs, 6000); }
                        catch (Exception ex) { clickError = ex.Message; }
                    }
                    else
                    {
                        try { cdp.ClickAt(anchor.X, anchor.Y, 8000); }
                        catch (Exception ex) { clickError = ex.Message; }
                    }

                    bool verified = false;
                    for (int i = 0; i < 12; i++)
                    {
                        Thread.Sleep(1000);
                        try
                        {
                            PetSnapshot after = ReadSnapshot(cdp);
                            if (after.TotalConsume > lastConsume)
                            {
                                verified = true;
                                Log.Info(placeText + "宝箱领取成功，剩余字符数: " + after.CountText);
                                break;
                            }
                        }
                        catch (Exception ex) { clickError = ex.Message; }
                    }

                    if (!verified)
                    {
                        // fallback: DOM click
                        try
                        {
                            string r = cdp.EvaluateRaw(ClickFallbackJs, 6000);
                            Log.Warn("可信点击未确认成功，尝试 DOM 点击: " + r);
                            for (int i = 0; i < 8; i++)
                            {
                                Thread.Sleep(1000);
                                PetSnapshot after = ReadSnapshot(cdp);
                                if (after.TotalConsume > lastConsume) { verified = true; break; }
                            }
                        }
                        catch (Exception ex) { clickError = ex.Message; }
                    }

                    if (verified)
                    {
                        outcome.Succeeded++;
                    }
                    else
                    {
                        Log.Warn(placeText + "宝箱点击后未能确认成功" + (clickError != null ? " (" + clickError + ")" : ""));
                        break;
                    }

                    // let the UI settle before the next chest
                    Thread.Sleep(1500);
                }

                try
                {
                    PetSnapshot final = ReadSnapshot(cdp);
                    outcome.Detail = (outcome.Succeeded > 0 ? ("已领取 " + outcome.Succeeded + " 个宝箱") : "未领取成功")
                        + "，" + final.Describe();
                }
                catch
                {
                    outcome.Detail = outcome.Succeeded > 0 ? ("已领取 " + outcome.Succeeded + " 个宝箱") : "未领取成功";
                }
                return outcome;
            }
        }

        public static List<ChestAnchor> OpenableAnchors(PetSnapshot snap)
        {
            var list = new List<ChestAnchor>();
            foreach (ChestAnchor a in snap.Anchors)
            {
                if (!a.HasButton) continue;
                if (a.Disabled) continue;
                if (a.Busy) continue;
                if (a.X <= 0 || a.Y <= 0) continue;
                list.Add(a);
            }
            return list;
        }

        private static long ToLong(Dictionary<string, object> d, string key)
        {
            object v;
            if (!d.TryGetValue(key, out v) || v == null) return 0;
            try { return Convert.ToInt64(v, CultureInfo.InvariantCulture); }
            catch { return 0; }
        }
    }
}
