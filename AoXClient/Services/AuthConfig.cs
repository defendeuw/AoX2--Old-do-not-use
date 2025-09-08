using System;
using System.IO;
using System.Text.Json;

namespace AoXClient.Services
{
    public class AuthConfig
    {
        public string ClientId { get; set; }
        public string ClientSecret { get; set; } // optional with PKCE
        public string RedirectUri { get; set; }

        public static AuthConfig Load()
        {
            var cfg = new AuthConfig
            {
                ClientId = Environment.GetEnvironmentVariable("DISCORD_CLIENT_ID"),
                ClientSecret = Environment.GetEnvironmentVariable("DISCORD_CLIENT_SECRET"),
                RedirectUri = Environment.GetEnvironmentVariable("DISCORD_REDIRECT_URI")
            };

            var path = Path.Combine(AppContext.BaseDirectory, "appsettings.local.json");
            if (File.Exists(path))
            {
                try
                {
                    var json = File.ReadAllText(path);
                    var f = JsonSerializer.Deserialize<AuthConfig>(json);
                    if (!string.IsNullOrWhiteSpace(f.ClientId)) cfg.ClientId = f.ClientId;
                    if (!string.IsNullOrWhiteSpace(f.ClientSecret)) cfg.ClientSecret = f.ClientSecret;
                    if (!string.IsNullOrWhiteSpace(f.RedirectUri)) cfg.RedirectUri = f.RedirectUri;
                }
                catch { /* ignore */ }
            }

            if (string.IsNullOrWhiteSpace(cfg.ClientId) || string.IsNullOrWhiteSpace(cfg.RedirectUri))
                throw new InvalidOperationException("Discord OAuth config missing. Set DISCORD_CLIENT_ID and DISCORD_REDIRECT_URI env vars or provide AoXClient/appsettings.local.json.");

            return cfg;
        }
    }
}
