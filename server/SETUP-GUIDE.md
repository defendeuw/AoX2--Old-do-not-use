# AoX Server Setup Commands
# Run these commands after SSH'ing into root@217.154.63.61

## 1. Create directory
```bash
mkdir -p /opt/aox-relay
cd /opt/aox-relay
```

## 2. Install Node.js (if not already installed)
```bash
# Check if Node.js is installed
node --version

# If not installed or old version, install Node.js 18:
curl -fsSL https://deb.nodesource.com/setup_18.x | bash -
apt-get install -y nodejs
node --version
npm --version
```

## 3. Create package.json
```bash
cat > /opt/aox-relay/package.json << 'EOF'
{
  "name": "aox-relay-server",
  "version": "1.0.0",
  "description": "AoX virtual LAN relay server with Discord auth and ranking",
  "main": "server.js",
  "scripts": {
    "start": "node server.js",
    "dev": "node server.js"
  },
  "keywords": ["aox", "relay", "vpn", "gaming"],
  "author": "AoX Team",
  "license": "MIT",
  "dependencies": {
    "ws": "^8.14.2",
    "express": "^4.18.2",
    "cors": "^2.8.5",
    "sqlite3": "^5.1.6",
    "node-fetch": "^3.3.2"
  }
}
EOF
```

## 4. Install dependencies
```bash
cd /opt/aox-relay
npm install
```

## 5. Upload server.js and public/ files
**IMPORTANT:** You need to upload these files from your local machine:
- `d:\AoX\AoX2\server\server.js` → `/opt/aox-relay/server.js`
- `d:\AoX\AoX2\server\public\*` → `/opt/aox-relay/public/`

**Upload methods:**

### Method A: Using WinSCP (Recommended - GUI)
1. Download WinSCP: https://winscp.net/eng/download.php
2. Connect to: `root@217.154.63.61` (password: `Snowman`)
3. Navigate to `/opt/aox-relay`
4. Drag and drop files from `d:\AoX\AoX2\server\`

### Method B: Using PowerShell SCP (if OpenSSH installed)
```powershell
# From Windows PowerShell:
scp d:\AoX\AoX2\server\server.js root@217.154.63.61:/opt/aox-relay/
scp -r d:\AoX\AoX2\server\public root@217.154.63.61:/opt/aox-relay/
```

### Method C: Using pscp (PuTTY)
```powershell
# From Windows PowerShell:
pscp d:\AoX\AoX2\server\server.js root@217.154.63.61:/opt/aox-relay/
pscp -r d:\AoX\AoX2\server\public root@217.154.63.61:/opt/aox-relay/
```

## 6. Create systemd service
```bash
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
```

## 7. Enable and start service
```bash
systemctl daemon-reload
systemctl enable aox-relay
systemctl start aox-relay
```

## 8. Check status
```bash
systemctl status aox-relay
```

## 9. Test the server
```bash
curl http://localhost:8080/health
curl http://localhost:8080/leaderboard.html | head -20
```

## 10. Check logs if there are issues
```bash
journalctl -u aox-relay -f
# Press Ctrl+C to stop following logs
```

## 11. Open firewall ports (if needed)
```bash
# Allow HTTP traffic
ufw allow 8080/tcp
ufw allow 8081/tcp

# Or if using iptables:
iptables -A INPUT -p tcp --dport 8080 -j ACCEPT
iptables -A INPUT -p tcp --dport 8081 -j ACCEPT
iptables-save
```

## Useful Commands

### Restart server
```bash
systemctl restart aox-relay
```

### Stop server
```bash
systemctl stop aox-relay
```

### View real-time logs
```bash
journalctl -u aox-relay -f
```

### Check what's running on ports
```bash
netstat -tlnp | grep -E '8080|8081'
```

## Test from Windows

Once server is running, test from your Windows machine:

```powershell
# Test health endpoint
Invoke-WebRequest http://217.154.63.61:8080/health

# Open leaderboard in browser
Start-Process "http://217.154.63.61:8080/leaderboard.html"
```

## Troubleshooting

### Server won't start
```bash
# Check if ports are already in use
netstat -tlnp | grep -E '8080|8081'

# Check detailed error
journalctl -u aox-relay -n 50 --no-pager
```

### Permission denied
```bash
chmod +x /opt/aox-relay/server.js
chown -R root:root /opt/aox-relay
```

### Database errors
```bash
# Check if database file exists and has permissions
ls -la /opt/aox-relay/aox.db
```

---

## Quick Copy-Paste Setup (All in One)

If you want to copy-paste everything at once after files are uploaded:

```bash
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
systemctl start aox-relay
systemctl status aox-relay
curl http://localhost:8080/health
```
