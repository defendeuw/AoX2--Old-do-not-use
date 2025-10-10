# AoX Relay Server

Node.js server for AoX virtual LAN relay, Discord authentication, and ranking system.

## Features

- **WebSocket Relay:** Forward game packets between clients
- **Discord OAuth:** Authenticate users via Discord
- **Virtual IP Assignment:** Each client gets a 10.0.0.x address
- **Presence Tracking:** Show who's online in real-time
- **Ranking System:** Track W/L, ELO ratings
- **Leaderboard:** Beautiful web-based leaderboard

## Installation

```bash
# Install dependencies
npm install

# Start server
npm start
```

## Configuration

Set environment variables (optional, defaults provided):

```bash
export PORT=8080                           # HTTP API port
export WS_PORT=8081                       # WebSocket port
export DISCORD_CLIENT_ID=your_client_id
export DISCORD_CLIENT_SECRET=your_secret
```

## API Endpoints

### Health Check
```
GET /health
```

### Validate Discord Token
```
POST /api/auth/validate
Body: { "token": "discord_access_token" }
```

### Get Online Players
```
GET /api/presence
```

### Submit Game Result
```
POST /api/rank/submit
Body: {
  "discord_id": "123456789",
  "token": "discord_access_token",
  "result": "win" | "loss",
  "opponent_discord_id": "987654321"
}
```

### Get Leaderboard
```
GET /api/rank/leaderboard
```

### View Leaderboard (Web)
```
GET /leaderboard.html
```

## WebSocket Protocol

Connect to `ws://server:8081`

### Client → Server Messages

**Authentication:**
```json
{
  "type": "auth",
  "token": "discord_access_token"
}
```

**Heartbeat:**
```json
{
  "type": "heartbeat"
}
```

**Send Packet:**
```json
{
  "type": "packet",
  "data": "base64_encoded_packet_data"
}
```

**Request Presence:**
```json
{
  "type": "get_presence"
}
```

### Server → Client Messages

**Auth Success:**
```json
{
  "type": "auth_success",
  "virtualIP": "10.0.0.2",
  "username": "PlayerName",
  "avatar": "avatar_hash"
}
```

**Auth Failed:**
```json
{
  "type": "auth_failed",
  "error": "Invalid token"
}
```

**Incoming Packet:**
```json
{
  "type": "packet",
  "from": "sender_discord_id",
  "data": "base64_encoded_packet_data"
}
```

**Presence Update:**
```json
{
  "type": "presence",
  "players": [
    {
      "discord_id": "123",
      "username": "Player1",
      "avatar": "hash",
      "virtual_ip": "10.0.0.2"
    }
  ]
}
```

## Database Schema

**users**
- discord_id (PRIMARY KEY)
- username
- avatar_url
- virtual_ip
- last_seen
- created_at

**rankings**
- discord_id (PRIMARY KEY, FK to users)
- wins
- losses
- elo

**matches**
- id (AUTO INCREMENT)
- player1_id (FK to users)
- player2_id (FK to users)
- winner_id (FK to users)
- timestamp

## Deployment

### On VPS (217.154.63.61):

```bash
# Clone or upload server files
cd /opt
mkdir aox-relay
cd aox-relay

# Upload server.js, package.json, public/

# Install dependencies
npm install

# Run as systemd service
sudo nano /etc/systemd/system/aox-relay.service
```

**aox-relay.service:**
```ini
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
```

```bash
# Enable and start
sudo systemctl daemon-reload
sudo systemctl enable aox-relay
sudo systemctl start aox-relay
sudo systemctl status aox-relay
```

### Nginx Reverse Proxy (optional):

```nginx
server {
    listen 80;
    server_name 217.154.63.61;

    location / {
        proxy_pass http://localhost:8080;
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection 'upgrade';
        proxy_set_header Host $host;
        proxy_cache_bypass $http_upgrade;
    }

    location /ws {
        proxy_pass http://localhost:8081;
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection "Upgrade";
        proxy_set_header Host $host;
    }
}
```

## Testing

```bash
# Test health endpoint
curl http://localhost:8080/health

# View leaderboard
open http://localhost:8080/leaderboard.html

# Test WebSocket (using wscat)
npm install -g wscat
wscat -c ws://localhost:8081
```

## Security Notes

- Discord tokens are validated on each request
- Client timeout after 60s of no heartbeat
- Rate limiting recommended for production
- Use HTTPS/WSS in production

---

**Ready to deploy!** 🚀
