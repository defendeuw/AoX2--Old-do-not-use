using System;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AoXClient.Services
{
    public sealed class LocalCallbackServer : IDisposable
    {
        private readonly HttpListener _listener = new HttpListener();
        private readonly string _hostPrefix;
        private readonly string _path;
        private CancellationTokenSource _cts;

        public LocalCallbackServer(string hostPrefix = "http://127.0.0.1:48115/", string path = "callback")
        {
            if (!HttpListener.IsSupported) throw new NotSupportedException("HttpListener not supported");
            if (!hostPrefix.EndsWith("/")) hostPrefix += "/";
            _hostPrefix = hostPrefix;
            _path = path.Trim('/');

            // Bind exactly to /callback/
            _listener.Prefixes.Add(_hostPrefix + _path + "/");
        }

        public Uri RedirectUri => new Uri(_hostPrefix + _path);

        public async Task<string> WaitForCodeAsync(TimeSpan timeout)
        {
            _cts = new CancellationTokenSource(timeout);
            _listener.Start();

            try
            {
                using var reg = _cts.Token.Register(() => { try { _listener.Stop(); } catch {} });
                var ctx = await _listener.GetContextAsync().ConfigureAwait(false);
                var req = ctx.Request;

                string code = req.QueryString["code"];
                string err  = req.QueryString["error"];

                string html;
                if (!string.IsNullOrEmpty(code))
                {
                    // Show the code and also try to copy it to the clipboard.
                    var safe = WebUtility.HtmlEncode(code);
                    html =
$@"<html><body style='font-family:Segoe UI,Arial,sans-serif'>
<h2>AoX2: login complete</h2>
<p>You can close this tab and return to the app.</p>
<hr/>
<p><b>Auth code (for manual fallback):</b></p>
<pre id='code' style='padding:12px;border:1px solid #ccc;border-radius:6px;background:#f7f7f7'>{safe}</pre>
<button id='copy'>Copy to clipboard</button>
<span id='msg' style='margin-left:8px;color:green;display:none'>Copied!</span>
<script>
  const c = document.getElementById('code').innerText;
  document.getElementById('copy').onclick = async () => {{
    try {{ await navigator.clipboard.writeText(c); document.getElementById('msg').style.display='inline'; }}
    catch(e){{ alert('Copy failed; please copy manually.'); }}
  }};
  // Attempt auto-copy once on load (non-blocking).
  (async () => {{
    try {{ await navigator.clipboard.writeText(c); document.getElementById('msg').style.display='inline'; }} catch(e){{}}
  }})();
</script>
</body></html>";
                }
                else
                {
                    html = $"<html><body><h2>AoX2: login failed</h2><p>error={WebUtility.HtmlEncode(err ?? "unknown")}</p></body></html>";
                }

                var bytes = Encoding.UTF8.GetBytes(html);
                ctx.Response.ContentType = "text/html; charset=utf-8";
                ctx.Response.ContentLength64 = bytes.Length;
                await ctx.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
                ctx.Response.OutputStream.Close();

                return code;
            }
            finally
            {
                try { _listener.Stop(); } catch {}
            }
        }

        public void Dispose()
        {
            try { _listener.Close(); } catch {}
            _cts?.Dispose();
        }
    }
}
