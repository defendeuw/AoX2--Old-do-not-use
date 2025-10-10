using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Web;

namespace AoX.Client
{
    public class DiscordAuth
    {
        private const int CallbackPort = 48115;
        private readonly string _clientId;
        private readonly string _clientSecret;
        private readonly HttpClient _httpClient = new();
        private HttpListener? _listener;

        public string? AccessToken { get; private set; }
        public DiscordUser? CurrentUser { get; private set; }

        public DiscordAuth(string clientId, string clientSecret)
        {
            _clientId = clientId;
            _clientSecret = clientSecret;
        }

        public async Task<bool> LoginAsync()
        {
            try
            {
                var codeVerifier = GenerateCodeVerifier();
                var codeChallenge = GenerateCodeChallenge(codeVerifier);

                _listener = new HttpListener();
                _listener.Prefixes.Add($"http://127.0.0.1:{CallbackPort}/");
                _listener.Start();

                var state = Guid.NewGuid().ToString("N");
                var authUrl = $"https://discord.com/oauth2/authorize?" +
                    $"client_id={_clientId}" +
                    $"&redirect_uri={Uri.EscapeDataString($"http://127.0.0.1:{CallbackPort}/callback")}" +
                    $"&response_type=code" +
                    $"&scope=identify" +
                    $"&state={state}" +
                    $"&code_challenge={codeChallenge}" +
                    $"&code_challenge_method=S256";

                Process.Start(new ProcessStartInfo(authUrl) { UseShellExecute = true });

                var context = await _listener.GetContextAsync();
                var query = HttpUtility.ParseQueryString(context.Request.Url?.Query ?? "");
                
                var code = query["code"];
                var returnedState = query["state"];

                var responseHtml = code != null
                    ? "<html><body><h1>Login Successful!</h1><p>You can close this window.</p></body></html>"
                    : "<html><body><h1>Login Failed</h1><p>Authorization was denied.</p></body></html>";
                
                var buffer = Encoding.UTF8.GetBytes(responseHtml);
                context.Response.ContentLength64 = buffer.Length;
                context.Response.ContentType = "text/html";
                await context.Response.OutputStream.WriteAsync(buffer);
                context.Response.Close();
                _listener.Stop();

                if (code == null || returnedState != state)
                    return false;

                var tokenResponse = await _httpClient.PostAsync("https://discord.com/api/oauth2/token",
                    new FormUrlEncodedContent(new Dictionary<string, string>
                    {
                        ["client_id"] = _clientId,
                        ["client_secret"] = _clientSecret,
                        ["grant_type"] = "authorization_code",
                        ["code"] = code,
                        ["redirect_uri"] = $"http://127.0.0.1:{CallbackPort}/callback",
                        ["code_verifier"] = codeVerifier
                    }));

                if (!tokenResponse.IsSuccessStatusCode)
                    return false;

                var tokenData = await tokenResponse.Content.ReadFromJsonAsync<JsonElement>();
                AccessToken = tokenData.GetProperty("access_token").GetString();

                if (string.IsNullOrEmpty(AccessToken))
                    return false;

                _httpClient.DefaultRequestHeaders.Authorization = 
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", AccessToken);
                
                var userResponse = await _httpClient.GetAsync("https://discord.com/api/users/@me");
                if (!userResponse.IsSuccessStatusCode)
                    return false;

                CurrentUser = await userResponse.Content.ReadFromJsonAsync<DiscordUser>();
                return CurrentUser != null;
            }
            catch
            {
                return false;
            }
            finally
            {
                _listener?.Stop();
            }
        }

        private static string GenerateCodeVerifier()
        {
            var bytes = new byte[32];
            RandomNumberGenerator.Fill(bytes);
            return Convert.ToBase64String(bytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }

        private static string GenerateCodeChallenge(string verifier)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(verifier));
            return Convert.ToBase64String(hash)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }
    }
}
