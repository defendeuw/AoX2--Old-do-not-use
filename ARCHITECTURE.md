# AoX - Armies of Exigo Online Platform
## Project Architecture & Technical Specification

---

## 🎯 Project Goal

Bring the **Armies of Exigo** community online with:
- **Virtual LAN networking** (custom VPN-like solution for lobby discovery)
- **Discord authentication** and user presence
- **Ranking system** (W/L tracking with web leaderboard)
- **Zero external dependencies** (all integrated into one Windows client)

---

## 🏗 System Architecture

```
┌─────────────────────┐         ┌──────────────────────┐         ┌─────────────────────┐
│   AoX.Client        │◄───────►│   VPS Relay Server   │◄───────►│   AoX.Client        │
│  (Player 1)         │  UDP    │   217.154.63.61      │  UDP    │  (Player 2)         │
│                     │         │                      │         │                     │
│ ┌─────────────────┐ │         │ ┌──────────────────┐ │         │ ┌─────────────────┐ │
│ │ Discord OAuth   │ │         │ │ Packet Relay     │ │         │ │ Discord OAuth   │ │
│ │ Virtual IP:     │─┼────────►│ │ User Sessions    │◄┼─────────┼─│ Virtual IP:     │ │
│ │ 10.0.0.2        │ │         │ │ Presence Tracker │ │         │ │ 10.0.0.3        │ │
│ └─────────────────┘ │         │ └──────────────────┘ │         │ └─────────────────┘ │
│ ┌─────────────────┐ │         │ ┌──────────────────┐ │         │ ┌─────────────────┐ │
│ │ TAP Adapter     │ │         │ │ Rank API/DB      │ │         │ │ TAP Adapter     │ │
│ │ (Virtual NIC)   │ │         │ │ Leaderboard HTML │ │         │ │ (Virtual NIC)   │ │
│ └─────────────────┘ │         │ └──────────────────┘ │         │ └─────────────────┘ │
│ ┌─────────────────┐ │         └──────────────────────┘         │ ┌─────────────────┐ │
│ │ Game Launcher   │ │                                           │ │ Game Launcher   │ │
│ │ Result Reporter │ │                                           │ │ Result Reporter │ │
│ └─────────────────┘ │                                           │ └─────────────────┘ │
└─────────────────────┘                                           └─────────────────────┘
         │                                                                   │
         │                      ┌──────────────────────┐                    │
         └─────────────────────►│  Discord API         │◄───────────────────┘
                                │  (OAuth & Profile)   │
                                └──────────────────────┘
```

---

## 📦 Component Breakdown

### 1. **AoX.Client (C# WinForms, .NET 8)**

**Responsibilities:**
- Discord OAuth login (PKCE flow, loopback server)
- Virtual network adapter management (TAP device via Windows API)
- Persistent connection to relay server
- Packet forwarding between TAP adapter and relay
- Display connected players (username + virtual IP)
- Submit game results (W/L) to rank API
- Embedded browser for leaderboard view

**Key Technologies:**
- `System.Net.Sockets` - UDP/TCP relay communication
- `System.Net.Http` - REST API calls (Discord, rank system)
- Windows Registry/WMI - TAP adapter creation/management
- WinForms - Simple, clean UI

**UI Components:**
- Login button (Discord)
- User profile panel (avatar, username, Discord ID)
- Connected players list (auto-refreshing)
- "Connect to Network" button
- Game result submission panel (post-game)
- Embedded leaderboard viewer

---

### 2. **VPS Relay Server (Go or Node.js)**

**Responsibilities:**
- Accept client connections (WebSocket or raw UDP)
- Assign virtual IPs (10.0.0.x subnet)
- Forward packets between clients (L2 or L3 relay)
- Track active sessions (heartbeat/presence)
- Provide REST API for:
  - User presence list
  - Rank submission (W/L)
  - Leaderboard data
- Host static HTML leaderboard page

**Endpoints:**
```
POST /api/auth/validate       - Verify Discord token
GET  /api/presence            - List connected players
POST /api/rank/submit         - Submit game result
GET  /api/rank/leaderboard    - Get ranked player list
GET  /leaderboard.html        - Static leaderboard page
```

**Database:**
- SQLite (simple, embedded, no setup)
- Tables:
  - `users` (discord_id, username, avatar_url, virtual_ip, last_seen)
  - `matches` (id, player1_id, player2_id, winner_id, timestamp)
  - `rankings` (discord_id, wins, losses, elo, rank)

---

### 3. **Custom Virtual LAN Solution**

**Approach: TAP Adapter + Relay Server**

Unlike traditional VPNs (WireGuard, OpenVPN), we create a minimal virtual network:

**How It Works:**
1. AoX.Client creates/uses a Windows TAP adapter (built-in to Windows 10/11)
2. Assigns a virtual IP (e.g., 10.0.0.2) to the adapter
3. Reads packets from TAP adapter → forwards to relay server via UDP
4. Receives packets from relay server → writes to TAP adapter
5. Armies of Exigo sees other clients as "local LAN" at 10.0.0.x

**Why This Works:**
- Game lobby scanning uses broadcast/multicast → relay forwards to all clients
- No kernel drivers needed (TAP is standard Windows feature)
- No separate VPN process (all embedded in AoX.Client)
- Invisible to task manager (just "AoX.Client.exe")

**TAP Adapter Management (C#):**
```csharp
// Pseudo-code outline
public class VirtualNetworkAdapter
{
    public void CreateAdapter() {
        // Use Windows Device Manager API or netsh commands
        // netsh interface ip set address "TAP-AoX" static 10.0.0.X 255.255.255.0
    }
    
    public void StartPacketForwarding() {
        // Read from TAP device handle
        // Send to relay server
        // Receive from relay server
        // Write to TAP device
    }
}
```

---

## 🔐 Discord Authentication Flow

1. User clicks "Login with Discord" in AoX.Client
2. Client starts local HTTP server on `http://localhost:PORT/callback`
3. Opens browser to Discord OAuth URL with:
   - `client_id` (your Discord app)
   - `redirect_uri=http://localhost:PORT/callback`
   - `scope=identify` (get username, avatar)
   - PKCE challenge (security)
4. User authorizes, Discord redirects to localhost
5. Client captures auth code, exchanges for access token
6. Client fetches user profile from Discord API
7. Client sends token to relay server for validation
8. Relay server issues virtual IP assignment

---

## 📊 Ranking System

**Phase 1: Simple W/L Tracking**
- After game ends, AoX.Client detects result (manual input or packet capture)
- Client submits to relay: `POST /api/rank/submit`
  ```json
  {
    "discord_id": "123456789",
    "token": "...",
    "result": "win", // or "loss"
    "opponent_discord_id": "987654321",
    "timestamp": "2025-10-10T12:00:00Z"
  }
  ```
- Server validates both players were connected
- Updates `rankings` table: increment wins or losses

**Phase 2: ELO System (Future)**
- Calculate rating adjustments based on opponent strength
- Display MMR/ELO in leaderboard

**Leaderboard Display:**
- Simple HTML table hosted at `http://217.154.63.61/leaderboard.html`
- Shows: Rank, Username, Wins, Losses, W/L Ratio
- Auto-refreshes every 30 seconds
- Embeddable in AoX.Client via WebView2 or CefSharp

---

## 🚀 Deployment Plan

### VPS Setup (217.154.63.61)
```bash
# Stop existing game servers
systemctl stop valheim boat-game

# Install dependencies
apt update && apt install -y nodejs npm sqlite3 # or golang

# Deploy relay server
mkdir -p /opt/aox-relay
cd /opt/aox-relay
# Upload server files
npm install
node server.js

# Setup as systemd service
cp aox-relay.service /etc/systemd/system/
systemctl enable aox-relay
systemctl start aox-relay

# Setup web server (nginx or standalone)
# Serve leaderboard.html on port 80/443
```

### Client Build
```bash
# Build AoX.Client
dotnet publish -c Release -r win-x64 --self-contained
# Output: AoX.Client.exe (single-file or installer)
```

### Testing Checklist
- [ ] 2+ clients can connect to relay
- [ ] Clients receive virtual IPs (10.0.0.x)
- [ ] Lobby scanning works (clients see each other in game)
- [ ] Discord login functional
- [ ] Connected players list updates in real-time
- [ ] Game results submit successfully
- [ ] Leaderboard displays correctly

---

## 🛠 Development Phases

### Phase 1: Core Networking (Week 1)
- [ ] Basic relay server (Go/Node)
- [ ] Client connects, gets virtual IP
- [ ] Packet forwarding proof-of-concept
- [ ] Test with 2 machines

### Phase 2: Discord Integration (Week 2)
- [ ] OAuth login flow in client
- [ ] User profile display
- [ ] Connected players list
- [ ] Presence tracking on server

### Phase 3: Ranking System (Week 3)
- [ ] SQLite database setup
- [ ] Rank submission API
- [ ] Leaderboard HTML page
- [ ] Client result reporter UI

### Phase 4: Polish & Deploy (Week 4)
- [ ] Error handling, reconnection logic
- [ ] Installer/packaging
- [ ] VPS deployment
- [ ] End-to-end testing with community

---

## 🔒 Security Considerations

- **Discord token validation:** Server must verify tokens with Discord API
- **Rate limiting:** Prevent spam on rank submission
- **Packet validation:** Ensure forwarded packets don't escape virtual network
- **DOS protection:** Limit connections per IP, packet rate throttling
- **Database backups:** Regular snapshots of rankings

---

## 📝 School Project Requirements

✅ **Windows-only install:** Check (C# WinForms .exe)  
✅ **No external VPN software:** Check (custom TAP adapter solution)  
✅ **Invisible to task manager:** Check (single AoX.Client.exe process)  
✅ **Working demonstration:** Connect 2+ clients, show lobby discovery, rank tracking

---

## 🎓 Presentation Talking Points

1. **Problem:** Armies of Exigo is LAN-only, community scattered globally
2. **Solution:** Custom virtual LAN bridge with Discord integration
3. **Innovation:** Built VPN from scratch without third-party tools
4. **Features:** Authentication, presence, ranking system
5. **Demo:** Live connection, lobby discovery, leaderboard

---

## 📚 Technical Resources

- **Windows TAP Adapter:** OpenVPN TAP driver (standard on Win10/11)
- **Discord OAuth:** https://discord.com/developers/docs/topics/oauth2
- **WebSocket/UDP:** Node.js `ws` library or Go `net` package
- **SQLite:** Built-in to most platforms, zero-config

---

**Next Steps:**
1. Build minimal relay server (echo test)
2. Create TAP adapter manager in C#
3. Implement packet forwarding
4. Add Discord login
5. Deploy and test

Let's start building! 🚀
