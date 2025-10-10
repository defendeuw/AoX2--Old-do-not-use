<#
.SYNOPSIS
  Setup AoX server on VPS step-by-step
.DESCRIPTION
  Runs each setup command on the VPS via the vps-connect script
#>

Write-Host "🚀 AoX Server Setup - Step by Step" -ForegroundColor Cyan
Write-Host "====================================`n" -ForegroundColor Cyan

# Step 1: Create directory
Write-Host "Step 1: Creating directory /opt/aox-relay..." -ForegroundColor Yellow
& "$PSScriptRoot\vps-connect.ps1" -Command "mkdir -p /opt/aox-relay && echo 'Directory created'"

# Step 2: Check Node.js
Write-Host "`nStep 2: Checking Node.js installation..." -ForegroundColor Yellow
& "$PSScriptRoot\vps-connect.ps1" -Command "node --version 2>/dev/null || echo 'Node.js not installed'"

$installNode = Read-Host "`nInstall/Update Node.js? (y/n)"
if ($installNode -eq 'y') {
    Write-Host "Installing Node.js..." -ForegroundColor Yellow
    & "$PSScriptRoot\vps-connect.ps1" -Command "curl -fsSL https://deb.nodesource.com/setup_18.x | bash - && apt-get install -y nodejs"
}

# Step 3: Upload files
Write-Host "`nStep 3: Uploading server files..." -ForegroundColor Yellow
Write-Host "You'll need to upload manually using one of these methods:" -ForegroundColor Cyan
Write-Host @"

Option A - Using SCP (if available):
  cd d:\AoX\AoX2
  scp -r server/* root@217.154.63.61:/opt/aox-relay/

Option B - Using WinSCP GUI:
  1. Download WinSCP: https://winscp.net
  2. Connect to: root@217.154.63.61 (password: Snowman)
  3. Upload folder: d:\AoX\AoX2\server\* to /opt/aox-relay/

Option C - Manual file creation (I can create each file via command):
  Type 'create' to have me create files one by one on the server

"@ -ForegroundColor White

$uploadMethod = Read-Host "Choose method or press Enter when files are uploaded"

if ($uploadMethod -eq 'create') {
    Write-Host "`nCreating server files on VPS..." -ForegroundColor Yellow
    
    # Create package.json
    Write-Host "Creating package.json..." -ForegroundColor Gray
    $packageJson = Get-Content "$PSScriptRoot\..\server\package.json" -Raw
    $packageJson = $packageJson -replace "'", "'\''" -replace "`"", "\`""
    & "$PSScriptRoot\vps-connect.ps1" -Command "cat > /opt/aox-relay/package.json << 'PKGEOF'`n$packageJson`nPKGEOF"
    
    Write-Host "Note: server.js and HTML files are large. Uploading via SCP/WinSCP is recommended." -ForegroundColor Yellow
    Write-Host "Or I can create a simple download script on the VPS to pull from GitHub." -ForegroundColor Yellow
}

# Step 4: Install dependencies
Write-Host "`nStep 4: Installing Node.js dependencies..." -ForegroundColor Yellow
& "$PSScriptRoot\vps-connect.ps1" -Command "cd /opt/aox-relay && npm install"

# Step 5: Create systemd service
Write-Host "`nStep 5: Creating systemd service..." -ForegroundColor Yellow
$serviceContent = @'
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
'@

& "$PSScriptRoot\vps-connect.ps1" -Command "cat > /etc/systemd/system/aox-relay.service << 'SVCEOF'`n$serviceContent`nSVCEOF"

# Step 6: Enable and start service
Write-Host "`nStep 6: Starting service..." -ForegroundColor Yellow
& "$PSScriptRoot\vps-connect.ps1" -Command "systemctl daemon-reload && systemctl enable aox-relay && systemctl start aox-relay"

# Step 7: Check status
Write-Host "`nStep 7: Checking service status..." -ForegroundColor Yellow
& "$PSScriptRoot\vps-connect.ps1" -Command "systemctl status aox-relay --no-pager"

# Step 8: Test endpoints
Write-Host "`nStep 8: Testing server..." -ForegroundColor Yellow
& "$PSScriptRoot\vps-connect.ps1" -Command "sleep 3 && curl -s http://localhost:8080/health"

Write-Host "`n✅ Setup complete!" -ForegroundColor Green
Write-Host @"

Server should be running at:
  Health:      http://217.154.63.61:8080/health
  Leaderboard: http://217.154.63.61:8080/leaderboard.html
  WebSocket:   ws://217.154.63.61:8081

To view logs:
  .\vps-connect.ps1 -Command "journalctl -u aox-relay -f"

To restart:
  .\vps-connect.ps1 -Command "systemctl restart aox-relay"

"@ -ForegroundColor White
