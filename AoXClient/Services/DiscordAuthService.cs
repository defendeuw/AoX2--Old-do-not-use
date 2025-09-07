using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows.Forms;

namespace AoXClient.Services
{
    public class DiscordAuthService
    {
        private static readonly Lazy<DiscordAuthService> _instance = new(() => new DiscordAuthService());
        public static DiscordAuthService Instance => _instance.Value;

        private readonly HttpClient _http = new HttpClient();
        private const string ClientId = "1410748499519209512";
        private const string ClientSecret = "WUWgMQ_hqh8ykh7IMkhVk3pXE_QsnJk3";
        private const string RedirectUri = "https://aox.217-154-63-61.nip.io/auth/discord/callback";
        private const string TokenFile = "discord_tokens.json";

        private string _accessToken;
        private JsonElement _user;

        public async Task<bool> LoginAsync()
        {
            if (File.Exists(TokenFile))
            {
                var json = File.ReadAllText(TokenFile);
                var doc = JsonDocument.Parse(json);
                _accessToken = doc.RootElement.GetProperty("access_token").GetString();
                return await LoadUser();
            }

            string url = $"https://discord.com/oauth2/authorize?client_id={ClientId}&redirect_uri={Uri.EscapeDataString(RedirectUri)}&response_type=code&scope=identify";
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });

            string code = PromptForCode();
            if (string.IsNullOrEmpty(code)) return false;

            var body = new Dictionary<string, string>
            {
                {"client_id", ClientId},
                {"client_secret", ClientSecret},
                {"grant_type", "authorization_code"},
                {"code", code},
                {"redirect_uri", RedirectUri}
            };

            var response = await _http.PostAsync("https://discord.com/api/oauth2/token", new FormUrlEncodedContent(body));
            if (!response.IsSuccessStatusCode) return false;

            var tokenJson = await response.Content.ReadAsStringAsync();
            File.WriteAllText(TokenFile, tokenJson);

            var doc2 = JsonDocument.Parse(tokenJson);
            _accessToken = doc2.RootElement.GetProperty("access_token").GetString();

            return await LoadUser();
        }

        private string PromptForCode()
        {
            string code = "";
            InputBox("Paste the ?code= from the browser URL:", "Discord Login", ref code);
            return code;
        }

        private static DialogResult InputBox(string text, string caption, ref string value)
        {
            Form form = new Form();
            Label label = new Label();
            TextBox textBox = new TextBox();
            Button buttonOk = new Button();

            form.Text = caption;
            label.Text = text;
            textBox.Text = value;

            buttonOk.Text = "OK";
            buttonOk.DialogResult = DialogResult.OK;

            label.SetBounds(9, 20, 372, 13);
            textBox.SetBounds(12, 36, 372, 20);
            buttonOk.SetBounds(310, 72, 75, 23);

            label.AutoSize = true;
            form.ClientSize = new System.Drawing.Size(396, 107);
            form.Controls.AddRange(new Control[] { label, textBox, buttonOk });
            form.AcceptButton = buttonOk;

            DialogResult dialogResult = form.ShowDialog();
            value = textBox.Text;
            return dialogResult;
        }

        public async Task<bool> LoadUser()
        {
            if (string.IsNullOrEmpty(_accessToken)) return false;
            _http.DefaultRequestHeaders.Clear();
            _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {_accessToken}");

            var response = await _http.GetAsync("https://discord.com/api/users/@me");
            if (!response.IsSuccessStatusCode) return false;

            var json = await response.Content.ReadAsStringAsync();
            _user = JsonDocument.Parse(json).RootElement;

            return true;
        }

        public string GetUsername()
        {
            if (_user.ValueKind == JsonValueKind.Object && _user.TryGetProperty("username", out var name))
                return name.GetString();
            return null;
        }

        public string GetAvatarUrl()
        {
            if (_user.ValueKind == JsonValueKind.Object &&
                _user.TryGetProperty("id", out var id) &&
                _user.TryGetProperty("avatar", out var avatar))
            {
                return $"https://cdn.discordapp.com/avatars/{id.GetString()}/{avatar.GetString()}.png";
            }
            return null;
        }

        public void Logout()
        {
            _accessToken = null;
            _user = default;
            if (File.Exists(TokenFile)) File.Delete(TokenFile);
        }
    }
}
