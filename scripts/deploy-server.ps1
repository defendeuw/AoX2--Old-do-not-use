<#
.SYNOPSIS
  Deploy AoX relay server to VPS
.DESCRIPTION
  Uploads server files and configures systemd service on the VPS
#>

param(
    [switch]$SkipUpload,
    [switch]$RestartOnly
)

$ErrorActionPreference = 'Stop'

Write-Host "🚀 AoX Server Deployment" -ForegroundColor Cyan
Write-Host "=========================" -ForegroundColor Cyan

# Load VPS credentials
$credFile = Join-Path $PSScriptRoot '.vps-credentials'
if (-not (Test-Path $credFile)) {
    Write-Error "Credentials file not found: $credFile"
    exit 1
}

$configLines = Get-Content $credFile | Where-Object { $_ -notmatch '^\s*#' -and $_ -match '=' }
$creds = @{}
foreach ($line in $configLines) {
    if ($line -match '^\s*(\w+)\s*=\s*(.+)$') {
        $creds[$matches[1].Trim()] = $matches[2].Trim()
    }
}

$vpsHost = $creds.Host
$vpsUser = $creds.User
$vpsPassword = $creds.Password

Write-Host "`nTarget VPS: $vpsUser@$vpsHost" -ForegroundColor Green

if (-not $RestartOnly) {
    # Check if plink/pscp available
    $hasPlink = Get-Command plink -ErrorAction SilentlyContinue
    $hasPscp = Get-Command pscp -ErrorAction SilentlyContinue

    if (-not $hasPlink -or -not $hasPscp) {
        Write-Host "`n⚠️  PuTTY tools not found. Installing..." -ForegroundColor Yellow
        Write-Host "Run: winget install PuTTY.PuTTY" -ForegroundColor White
        Write-Host "`nFor now, deployment will use manual steps." -ForegroundColor Yellow
        
        Write-Host "`n📋 Manual Deployment Steps:" -ForegroundColor Cyan
        Write-Host @"

1. Upload server directory to VPS:
   scp -r server/* root@${vpsHost}:/opt/aox-relay/

2. SSH into VPS:
   ssh root@$vpsHost

3. Install Node.js (if not installed):
   curl -fsSL https://deb.nodesource.com/setup_18.x | bash -
   apt-get install -y nodejs

4. Install dependencies:
   cd /opt/aox-relay
   npm install

5. Create systemd service:
   cat > /etc/systemd/system/aox-relay.service << 'EOF'
[Unit]
Description=AoX Relay Server
After=network.target

[Service]
Type=simple
User=root
WorkingDirectory=/opt/aox-relay
ExecStart=/usr/bin/node server.js
Restart=always
Environment=PORT=8080
Environment=WS_PORT=8081
Environment=DISCORD_CLIENT_ID=1410748499519209512
Environment=DISCORD_CLIENT_SECRET=HB3OmG0sJIagL1FcNXPD3yjbECIfVJNT

[Install]
WantedBy=multi-user.target
EOF

6. Enable and start service:
   systemctl daemon-reload
   systemctl enable aox-relay
   systemctl start aox-relay
   systemctl status aox-relay

7. Test:
   curl http://localhost:8080/health
   curl http://localhost:8080/leaderboard.html

"@ -ForegroundColor White
        
        $manual = Read-Host "`nDo manual deployment now? (y/n)"
        if ($manual -ne 'y') { exit 0 }
    }
}

# Automated deployment with PuTTY tools
if ($hasPlink -and $hasPscp -and -not $SkipUpload) {
    Write-Host "`n📤 Uploading server files..." -ForegroundColor Cyan
    
    # Create remote directory
    echo y | plink -ssh -batch -pw $vpsPassword "$vpsUser@$vpsHost" "mkdir -p /opt/aox-relay"
    
    # Upload files
    $serverPath = Join-Path $PSScriptRoot '..\server\*'
    $remotePath = "${vpsUser}@${vpsHost}:/opt/aox-relay/"
    pscp -r -pw $vpsPassword $serverPath $remotePath
    
    Write-Host "✅ Files uploaded" -ForegroundColor Green
}

if ($hasPlink) {
    Write-Host "`n🔧 Configuring server..." -ForegroundColor Cyan
    
    # Install Node.js if needed
    echo y | plink -ssh -batch -pw $vpsPassword "$vpsUser@$vpsHost" @"
which node || (curl -fsSL https://deb.nodesource.com/setup_18.x | bash - && apt-get install -y nodejs)
cd /opt/aox-relay && npm install
"@
    
    # Create systemd service
    echo y | plink -ssh -batch -pw $vpsPassword "$vpsUser@$vpsHost" @"
cat > /etc/systemd/system/aox-relay.service << 'EOFSERVICE'
[Unit]
Description=AoX Relay Server
After=network.target

[Service]
Type=simple
User=root
WorkingDirectory=/opt/aox-relay
ExecStart=/usr/bin/node server.js
Restart=always
Environment=PORT=8080
Environment=WS_PORT=8081
Environment=DISCORD_CLIENT_ID=1410748499519209512
Environment=DISCORD_CLIENT_SECRET=HB3OmG0sJIagL1FcNXPD3yjbECIfVJNT

[Install]
WantedBy=multi-user.target
EOFSERVICE

systemctl daemon-reload
systemctl enable aox-relay
systemctl restart aox-relay
sleep 2
systemctl status aox-relay --no-pager
"@
    
    Write-Host "✅ Server configured and started" -ForegroundColor Green
    
    Write-Host "`n🌐 Testing endpoints..." -ForegroundColor Cyan
    echo y | plink -ssh -batch -pw $vpsPassword "$vpsUser@$vpsHost" "curl -s http://localhost:8080/health"
    
    Write-Host "`n✅ Deployment complete!" -ForegroundColor Green
    Write-Host @"

Server Endpoints:
-----------------
Health Check:  http://$vpsHost:8080/health
Leaderboard:   http://$vpsHost:8080/leaderboard.html
WebSocket:     ws://$vpsHost:8081

To view logs:
  ssh root@$vpsHost
  journalctl -u aox-relay -f

"@ -ForegroundColor White
}
