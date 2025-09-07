param(
    [string]$Code,     # Use -Code <auth_code> for first login
    [switch]$Refresh   # Use -Refresh to refresh tokens
)

# === CONFIG ===
$clientId     = "1410748499519209512"
$clientSecret = "WUWgMQ_hqh8ykh7IMkhVk3pXE_QsnJk3"
$redirectUri  = "https://aox.217-154-63-61.nip.io/auth/discord/callback"
$tokenFile    = "discord_tokens.json"
$userFile     = "discord_user.json"

function Save-Tokens($response) {
    $response | ConvertTo-Json | Out-File $tokenFile -Encoding utf8
    Write-Host "✅ Tokens saved to $tokenFile"
}

function Save-User($accessToken) {
    try {
        $headers = @{ Authorization = "Bearer $accessToken" }
        $user = Invoke-RestMethod -Uri "https://discord.com/api/users/@me" -Headers $headers
        $user | ConvertTo-Json | Out-File $userFile -Encoding utf8
        Write-Host "👤 User info saved to $userFile"
    } catch {
        Write-Host "❌ Failed to fetch user info: $($_.Exception.Message)" -ForegroundColor Red
    }
}

# === BUILD BODY ===
if ($Refresh) {
    if (-Not (Test-Path $tokenFile)) {
        Write-Host "❌ No saved tokens. Run with -Code first." -ForegroundColor Red
        exit 1
    }
    $tokens = Get-Content $tokenFile | ConvertFrom-Json
    $body = @{
        client_id     = $clientId
        client_secret = $clientSecret
        grant_type    = "refresh_token"
        refresh_token = $tokens.refresh_token
    }
}
elseif ($Code) {
    $body = @{
        client_id     = $clientId
        client_secret = $clientSecret
        grant_type    = "authorization_code"
        code          = $Code
        redirect_uri  = $redirectUri
    }
}
else {
    Write-Host ⚠️ Provide either -Code <auth_code> OR -Refresh." -ForegroundColor Yellow
    exit 1
}

# === REQUEST TOKENS ===
$response = Invoke-RestMethod -Method Post -Uri "https://discord.com/api/oauth2/token" `
    -ContentType "application/x-www-form-urlencoded" -Body $body

if ($null -ne $response -and $response.access_token) {
    Save-Tokens $response
    Save-User $response.access_token
} else {
    Write-Host "❌ Failed: $($response.error_description)" -ForegroundColor Red
    exit 1
}
