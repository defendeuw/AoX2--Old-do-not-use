$password = "Snowman"
$vpsHost = "217.154.63.61"
$user = "root"

Write-Host "🚀 Uploading AoX Server Files" -ForegroundColor Cyan

# Create temporary expect script for password automation
$expectScript = @"
spawn scp -r d:/AoX/AoX2/server/* root@217.154.63.61:/opt/aox-relay/
expect "password:"
send "$password\r"
expect eof
"@

# Windows doesn't have expect, so we'll use a different approach
# Create SSH key or use WinSCP automation

Write-Host "`n⚠️  Windows OpenSSH requires manual password entry." -ForegroundColor Yellow
Write-Host "For automated uploads, please use one of these methods:`n" -ForegroundColor Yellow

Write-Host "Option 1: Run these commands (you'll enter password 4 times):" -ForegroundColor Cyan
Write-Host @"
scp d:\AoX\AoX2\server\package.json root@217.154.63.61:/opt/aox-relay/
scp d:\AoX\AoX2\server\server.js root@217.154.63.61:/opt/aox-relay/
scp d:\AoX\AoX2\server\README.md root@217.154.63.61:/opt/aox-relay/
scp -r d:\AoX\AoX2\server\public root@217.154.63.61:/opt/aox-relay/
"@ -ForegroundColor White

Write-Host "`nOption 2: Use WinSCP (GUI - easiest):" -ForegroundColor Cyan
Write-Host "  1. Download: https://winscp.net" -ForegroundColor White
Write-Host "  2. Connect: root@217.154.63.61 password: Snowman" -ForegroundColor White
Write-Host "  3. Upload d:\AoX\AoX2\server\* to /opt/aox-relay/" -ForegroundColor White

Write-Host "`nOption 3: Setup SSH key (one-time, then no password needed):" -ForegroundColor Cyan
Write-Host @"
# Generate key (if you don't have one):
ssh-keygen -t rsa -b 4096

# Copy key to VPS:
type `$env:USERPROFILE\.ssh\id_rsa.pub | ssh root@217.154.63.61 "cat >> ~/.ssh/authorized_keys"

# Then uploads work without password:
scp -r d:\AoX\AoX2\server\* root@217.154.63.61:/opt/aox-relay/
"@ -ForegroundColor White

$choice = Read-Host "`nWhich method? (1/2/3)"

if ($choice -eq "1") {
    Write-Host "`nUploading files (enter 'Snowman' when prompted)...`n" -ForegroundColor Green
    scp d:\AoX\AoX2\server\package.json root@217.154.63.61:/opt/aox-relay/
    scp d:\AoX\AoX2\server\server.js root@217.154.63.61:/opt/aox-relay/
    scp d:\AoX\AoX2\server\README.md root@217.154.63.61:/opt/aox-relay/
    scp -r d:\AoX\AoX2\server\public root@217.154.63.61:/opt/aox-relay/
    
    Write-Host "`n✅ Files uploaded! Now setting up server..." -ForegroundColor Green
    
    # Install dependencies and start service
    ssh root@217.154.63.61 @"
cd /opt/aox-relay
npm install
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
systemctl daemon-reload
systemctl enable aox-relay
systemctl restart aox-relay
sleep 2
systemctl status aox-relay --no-pager
curl -s http://localhost:8080/health
"@
    
    Write-Host "`n✅ Setup complete!" -ForegroundColor Green
    Write-Host "Test: http://217.154.63.61:8080/health" -ForegroundColor Cyan
}
elseif ($choice -eq "2") {
    Start-Process "https://winscp.net/eng/download.php"
    Write-Host "WinSCP download page opened in browser" -ForegroundColor Green
}
