using System;
using System.Threading;

namespace TappoHelper
{
    internal sealed class SynthOutcome
    {
        public bool Ok;
        public bool NotEnough;
        public int SuccessCount;
        public string Detail;
        public string LastReward;
    }

    /// <summary>
    /// 自动合成（十合一 / 升阶合成）：
    /// 每 10 个相同稀有度、同品类的收集物，可以随机合成 1 个更高一级稀有度的同品类收集物。
    /// 通过 CDP 操作 Tappo 的「功能面板 → 合成 → 升阶合成」界面：
    ///   一键选择 → 合成，循环直到材料不足。
    /// </summary>
    internal static class Synthesizer
    {
        private const string PanelUrlContains = "#/panel";
        private const int MaxSynthPerRun = 10;

        public static SynthOutcome Run(int port, Action<string> status)
        {
            SynthOutcome outcome = new SynthOutcome();
            Cdp cdp = null;
            bool openedByUs = false;
            try
            {
                CdpPage panel = WaitPanelLoaded(port, 1500);
                if (panel == null)
                {
                    openedByUs = true;
                    if (status != null) status("自动合成：正在打开 Tappo 功能面板...");
                    OpenPanel(port);
                    panel = WaitPanelLoaded(port, 7000);
                }
                if (panel == null)
                {
                    outcome.Detail = "自动合成失败：无法打开 Tappo 功能面板";
                    return outcome;
                }

                cdp = Cdp.Connect(panel, port, 4000);
                Evaluator eval = new Evaluator(cdp);

                // 切到「合成」页签，并确保处于「升阶合成」模式（默认就是升阶）
                eval.Run(ClickTabJs("合成"), "click tab");
                Thread.Sleep(700);

                for (int i = 0; i < MaxSynthPerRun; i++)
                {
                    eval.Run(ClickOneKeySelectJs, "one-key select");
                    Thread.Sleep(900);

                    string state = eval.Run(ReadStateJs, "read state");
                    bool enough = state != null && state.StartsWith("1|");
                    bool alreadyNotEnough = state != null && state.EndsWith("|1");
                    if (!enough || alreadyNotEnough)
                    {
                        if (outcome.SuccessCount == 0)
                        {
                            outcome.NotEnough = true;
                            outcome.Detail = "自动合成：材料不足（需要每 10 个相同稀有度、同品类的收集物）";
                        }
                        break;
                    }

                    eval.Run(ClickSynthJs, "click synth");
                    Thread.Sleep(2400);

                    string result = eval.Run(ReadResultJs, "read result");
                    if (!string.IsNullOrEmpty(result))
                    {
                        result = result.Trim();
                        if (result.Length > 60) result = result.Substring(0, 60) + "...";
                        outcome.LastReward = result;
                    }
                    string confirm = eval.Run(DismissPopupJs, "dismiss popup");
                    if (confirm != null && confirm.StartsWith("closed:"))
                    {
                        // 有结果弹窗，稍等它关闭
                        Thread.Sleep(900);
                    }

                    outcome.SuccessCount++;
                    if (status != null) status("自动合成：已完成 " + outcome.SuccessCount + " 次");
                    Thread.Sleep(600);
                }

                if (outcome.SuccessCount > 0)
                {
                    outcome.Ok = true;
                    outcome.Detail = "自动合成：成功合成 " + outcome.SuccessCount + " 次" +
                        (string.IsNullOrEmpty(outcome.LastReward) ? "" : "（最近获得：" + outcome.LastReward + "）");
                }
                else if (outcome.Detail == null)
                {
                    outcome.NotEnough = true;
                    outcome.Detail = "自动合成：材料不足（需要每 10 个相同稀有度、同品类的收集物）";
                }
            }
            catch (Exception ex)
            {
                outcome.Detail = "自动合成异常: " + ex.Message;
            }
            finally
            {
                try { if (openedByUs) ClosePanel(port); } catch { }
                try { if (cdp != null) cdp.Dispose(); } catch { }
            }
            return outcome;
        }

        // ---------------- panel / page helpers ----------------

        private sealed class Evaluator
        {
            private readonly Cdp _cdp;
            public Evaluator(Cdp cdp) { _cdp = cdp; }
            public string Run(string expression, string what)
            {
                try { return _cdp.EvaluateRaw(expression, 4000); }
                catch { return null; }
            }
        }

        private static CdpPage WaitPanelLoaded(int port, int timeoutMs)
        {
            int waited = 0;
            while (waited < timeoutMs)
            {
                CdpPage page = null;
                try { page = Cdp.FindPage(port, null, PanelUrlContains, 1500); } catch { }
                if (page != null && IsPanelLoaded(port, page))
                    return page;
                Thread.Sleep(250);
                waited += 250;
            }
            return null;
        }

        private static bool IsPanelLoaded(int port, CdpPage page)
        {
            try
            {
                using (Cdp cdp = Cdp.Connect(page, port, 2500))
                {
                    string text = cdp.EvaluateRaw("(document.body && document.body.innerText || '')", 3000);
                    if (string.IsNullOrEmpty(text)) return false;
                    // 面板未打开时页面只显示 Loading…
                    return text.IndexOf("合成", StringComparison.Ordinal) >= 0 ||
                           text.IndexOf("背包", StringComparison.Ordinal) >= 0;
                }
            }
            catch { return false; }
        }

        private static void OpenPanel(int port)
        {
            try
            {
                CdpPage main = Cdp.FindPage(port, TappoManager.MainPageUrl, null, 2000);
                if (main == null) return;
                using (Cdp cdp = Cdp.Connect(main, port, 3000))
                {
                    cdp.EvaluateRaw(
                        "(function(){var b=document.querySelector('.settings-btn');if(b){b.click();return 'ok';}return 'missing';})()",
                        3000);
                }
            }
            catch { }
        }

        private static void ClosePanel(int port)
        {
            try
            {
                CdpPage page = null;
                try { page = Cdp.FindPage(port, null, PanelUrlContains, 1500); } catch { }
                if (page == null) return;
                using (Cdp cdp = Cdp.Connect(page, port, 3000))
                {
                    cdp.EvaluateRaw(
                        "(function(){var b=document.querySelector('.panel-close');if(b){b.click();return 'ok';}return 'missing';})()",
                        3000);
                }
            }
            catch { }
        }

        // ---------------- page scripts ----------------

        private static string ClickTabJs(string label)
        {
            return "(function(){var bs=Array.prototype.slice.call(document.querySelectorAll('button.tab-btn'));" +
                   "for(var i=0;i<bs.length;i++){if((bs[i].innerText||'').trim()==='" + label + "'){bs[i].click();return 'ok';}}return 'notfound';})()";
        }

        private const string ClickOneKeySelectJs =
            "(function(){var bs=Array.prototype.slice.call(document.querySelectorAll('button'));" +
            "for(var i=0;i<bs.length;i++){var t=(bs[i].innerText||'').trim();" +
            "if(t==='一键选择' && (bs[i].className||'').indexOf('common-btn')>=0){bs[i].click();return 'ok';}}return 'notfound';})()";

        private const string ClickSynthJs =
            "(function(){var bs=Array.prototype.slice.call(document.querySelectorAll('button'));" +
            "for(var i=0;i<bs.length;i++){var t=(bs[i].innerText||'').trim();var c=(bs[i].className||'');" +
            "if(t==='合成' && c.indexOf('common-btn')>=0 && c.indexOf('disabled')<0){bs[i].click();return 'ok';}}return 'notfound';})()";

        /// <summary>返回 "可合成|页签激活|上次成功文本|材料不足提示"。</summary>
        private const string ReadStateJs =
            "(function(){var bs=Array.prototype.slice.call(document.querySelectorAll('button'));" +
            "var sel=null,syn=null,tab=null;" +
            "for(var i=0;i<bs.length;i++){var t=(bs[i].innerText||'').trim();var c=(bs[i].className||'');" +
            "if(t==='一键选择'&&c.indexOf('common-btn')>=0)sel=bs[i];" +
            "if(t==='合成'&&c.indexOf('common-btn')>=0)syn=bs[i];" +
            "if(t==='合成'&&c.indexOf('tab-btn')>=0)tab=bs[i];}" +
            "var enough=!!(syn&&(syn.className||'').indexOf('disabled')<0);" +
            "var active=!!(tab&&(tab.className||'').indexOf('tab-btn--active')>=0);" +
            "var succ=document.querySelector('.synthesis-success');var st=succ&&succ.innerText?succ.innerText:'';" +
            "st=st.replace(/[\\r\\n|]+/g,' ').slice(0,100);" +
            "var body=document.body.innerText||'';var no=body.indexOf('缺乏足够用于合成的收集物')>=0?'1':'0';" +
            "return (enough?'1':'0')+'|'+(active?'1':'0')+'|'+st+'|'+no;})()";

        private const string ReadResultJs =
            "(function(){var e=document.querySelector('.synthesis-success');" +
            "if(e&&e.innerText&&e.innerText.trim())return e.innerText.trim().replace(/[\\r\\n]+/g,' ');" +
            "var t=document.body.innerText||'';var m=t.match(/获得[^\\n]{0,40}/);return m?m[0]:'';})()";

        private const string DismissPopupJs =
            "(function(){var ts=['确定','确认','好的','知道了'];var bs=Array.prototype.slice.call(document.querySelectorAll('button'));" +
            "for(var i=0;i<bs.length;i++){var t=(bs[i].innerText||'').trim();" +
            "if(ts.indexOf(t)>=0&&bs[i].offsetParent!==null&&bs[i].getBoundingClientRect().width>0){bs[i].click();return 'closed:'+t;}}return 'none';})()";
    }
}
