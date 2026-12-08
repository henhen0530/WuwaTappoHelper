using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace TappoHelper
{
    public sealed class CdpPage
    {
        public string Id;
        public string Title;
        public string Url;
        public string WebSocketDebuggerUrl;
    }

    /// <summary>Minimal Chrome DevTools Protocol client over WebSocket.</summary>
    public sealed class Cdp : IDisposable
    {
        private ClientWebSocket _ws;
        private int _nextId;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private readonly int _port;

        private Cdp(int port)
        {
            _port = port;
            _nextId = 0;
        }

        public static List<CdpPage> ListPages(int port, int timeoutMs)
        {
            string text = HttpGet("http://127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture) + "/json/list", timeoutMs);
            var raw = new JavaScriptSerializer().DeserializeObject(text) as object[];
            var result = new List<CdpPage>();
            if (raw == null) return result;
            foreach (object item in raw)
            {
                var d = item as Dictionary<string, object>;
                if (d == null) continue;
                var p = new CdpPage();
                p.Id = Str(d, "id");
                p.Title = Str(d, "title");
                p.Url = Str(d, "url");
                p.WebSocketDebuggerUrl = Str(d, "webSocketDebuggerUrl");
                result.Add(p);
            }
            return result;
        }

        public static CdpPage FindPage(int port, string exactUrl, string urlContains, int timeoutMs)
        {
            List<CdpPage> pages = ListPages(port, timeoutMs);
            foreach (var p in pages)
            {
                if (!string.IsNullOrEmpty(exactUrl) && string.Equals(p.Url, exactUrl, StringComparison.OrdinalIgnoreCase))
                    return p;
            }
            if (!string.IsNullOrEmpty(urlContains))
            {
                foreach (var p in pages)
                {
                    if (p.Url != null && p.Url.IndexOf(urlContains, StringComparison.OrdinalIgnoreCase) >= 0)
                        return p;
                }
            }
            return null;
        }

        public static Cdp Connect(CdpPage page, int port, int timeoutMs)
        {
            if (page == null || string.IsNullOrEmpty(page.WebSocketDebuggerUrl))
                throw new InvalidOperationException("page or websocket url missing");
            var cdp = new Cdp(port);
            cdp.Open(page, timeoutMs);
            return cdp;
        }

        private void Open(CdpPage page, int timeoutMs)
        {
            _ws = new ClientWebSocket();
            Uri uri = new Uri(page.WebSocketDebuggerUrl);
            TaskRunner.Run(delegate { return _ws.ConnectAsync(uri, CancellationToken.None); }, timeoutMs, "CDP connect");
            if (_ws.State != WebSocketState.Open)
                throw new InvalidOperationException("CDP websocket state: " + _ws.State.ToString());
        }

        public object Send(string method, Dictionary<string, object> parameters, int timeoutMs)
        {
            if (_ws == null) throw new InvalidOperationException("CDP not connected");
            int id = ++_nextId;
            var payload = new Dictionary<string, object>();
            payload["id"] = id;
            payload["method"] = method;
            payload["params"] = parameters ?? new Dictionary<string, object>();
            string json = _json.Serialize(payload);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            TaskRunner.Run(delegate
            {
                return _ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
            }, timeoutMs, "CDP send " + method);

            var sb = new StringBuilder();
            byte[] buffer = new byte[8192];
            while (true)
            {
                var recvTask = _ws.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                if (!recvTask.Wait(timeoutMs))
                    throw new TimeoutException("CDP receive " + method + " timed out after " + timeoutMs + " ms");
                if (recvTask.IsFaulted && recvTask.Exception != null)
                    throw new InvalidOperationException("CDP receive " + method + " failed: " + recvTask.Exception.GetBaseException().Message);
                WebSocketReceiveResult r = recvTask.Result;
                if (r.MessageType == WebSocketMessageType.Close)
                    throw new InvalidOperationException("CDP websocket closed");
                sb.Append(Encoding.UTF8.GetString(buffer, 0, r.Count));
                if (r.EndOfMessage) break;
            }

            var reply = _json.DeserializeObject(sb.ToString()) as Dictionary<string, object>;
            if (reply == null) throw new InvalidOperationException("invalid CDP reply");
            object replyId;
            if (reply.TryGetValue("id", out replyId) && replyId != null && Convert.ToInt32(replyId, CultureInfo.InvariantCulture) != id)
                throw new InvalidOperationException("CDP reply id mismatch");
            object error;
            if (reply.TryGetValue("error", out error) && error != null)
                throw new InvalidOperationException("CDP error: " + _json.Serialize(error));
            object result;
            reply.TryGetValue("result", out result);
            return result;
        }

        /// <summary>Runtime.evaluate, returns the raw "returnByValue" value as string.</summary>
        public string EvaluateRaw(string expression, int timeoutMs)
        {
            var p = new Dictionary<string, object>();
            p["expression"] = expression;
            p["returnByValue"] = true;
            p["awaitPromise"] = true;
            p["userGesture"] = true;
            object result = Send("Runtime.evaluate", p, timeoutMs);
            var rd = result as Dictionary<string, object>;
            if (rd == null) throw new InvalidOperationException("empty evaluate result");
            object exc;
            if (rd.TryGetValue("exceptionDetails", out exc) && exc != null)
                throw new InvalidOperationException("JS exception: " + _json.Serialize(exc));
            object inner;
            if (!rd.TryGetValue("result", out inner) || inner == null) return null;
            var outer = inner as Dictionary<string, object>;
            if (outer == null) return null;
            object value;
            if (outer.TryGetValue("value", out value) && value != null)
                return value is string ? (string)value : _json.Serialize(value);
            object desc;
            if (outer.TryGetValue("description", out desc) && desc != null) return (string)desc;
            return null;
        }

        /// <summary>Dispatches a trusted left mouse click at viewport coordinates.</summary>
        public void ClickAt(double x, double y, int timeoutMs)
        {
            var press = new Dictionary<string, object>();
            press["type"] = "mousePressed";
            press["x"] = x;
            press["y"] = y;
            press["button"] = "left";
            press["buttons"] = 1;
            press["clickCount"] = 1;
            Send("Input.dispatchMouseEvent", press, timeoutMs);

            var release = new Dictionary<string, object>();
            release["type"] = "mouseReleased";
            release["x"] = x;
            release["y"] = y;
            release["button"] = "left";
            release["buttons"] = 0;
            release["clickCount"] = 1;
            Send("Input.dispatchMouseEvent", release, timeoutMs);
        }

        public void Dispose()
        {
            try
            {
                if (_ws != null)
                {
                    if (_ws.State == WebSocketState.Open)
                    {
                        try { TaskRunner.Run(delegate { return _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None); }, 1500, "CDP close"); }
                        catch { }
                    }
                    _ws.Dispose();
                    _ws = null;
                }
            }
            catch { }
        }

        private static string HttpGet(string url, int timeoutMs)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.Proxy = null;
            req.KeepAlive = false;
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                return sr.ReadToEnd();
        }

        private static string Str(Dictionary<string, object> d, string key)
        {
            object v;
            if (d.TryGetValue(key, out v) && v != null) return Convert.ToString(v, CultureInfo.InvariantCulture);
            return null;
        }

        public static Dictionary<string, object> AsDict(object o) { return o as Dictionary<string, object>; }

        public static object GetPath(object root, params string[] keys)
        {
            object cur = root;
            foreach (string k in keys)
            {
                var d = cur as Dictionary<string, object>;
                if (d == null) return null;
                if (!d.TryGetValue(k, out cur)) return null;
                if (cur == null) return null;
            }
            return cur;
        }

        public static string GetString(object root, params string[] keys)
        {
            object v = GetPath(root, keys);
            if (v == null) return null;
            return v as string ?? Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        public static long GetLong(object root, params string[] keys)
        {
            object v = GetPath(root, keys);
            if (v == null) return 0;
            try { return Convert.ToInt64(v, CultureInfo.InvariantCulture); }
            catch { return 0; }
        }

        public static double GetDouble(object root, params string[] keys)
        {
            object v = GetPath(root, keys);
            if (v == null) return 0;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); }
            catch { return 0; }
        }

        public static bool GetBool(object root, params string[] keys)
        {
            object v = GetPath(root, keys);
            if (v == null) return false;
            try { return Convert.ToBoolean(v, CultureInfo.InvariantCulture); }
            catch { return false; }
        }
    }

    /// <summary>Runs Task-returning delegates synchronously with a timeout.</summary>
    internal static class TaskRunner
    {
        public static void Run(Func<System.Threading.Tasks.Task> factory, int timeoutMs, string what)
        {
            System.Threading.Tasks.Task task;
            try
            {
                task = factory();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(what + " failed: " + ex.GetBaseException().Message);
            }
            if (task == null) return;
            bool finished;
            try
            {
                finished = task.Wait(timeoutMs);
            }
            catch (AggregateException ex)
            {
                throw new InvalidOperationException(what + " failed: " + ex.GetBaseException().Message);
            }
            if (!finished)
                throw new TimeoutException(what + " timed out after " + timeoutMs + " ms");
        }
    }
}
