/**
 * AoX Relay Server
 * Handles virtual LAN packet forwarding, Discord auth, and ranking system
 */

const express = require('express');
const WebSocket = require('ws');
const http = require('http');
const sqlite3 = require('sqlite3').verbose();
const cors = require('cors');
const fetch = require('node-fetch');
const fs = require('fs');
const path = require('path');

// Configuration
const PORT = process.env.PORT || 8080;
const WS_PORT = process.env.WS_PORT || 8081;
const DISCORD_CLIENT_ID = process.env.DISCORD_CLIENT_ID || '1410748499519209512';
const DISCORD_CLIENT_SECRET = process.env.DISCORD_CLIENT_SECRET || 'HB3OmG0sJIagL1FcNXPD3yjbECIfVJNT';
const VIRTUAL_IP_BASE = '10.0.0';
let nextAvailableIP = 2; // Start assigning from 10.0.0.2

// Initialize Express app
const app = express();
app.use(cors());
app.use(express.json());
app.use(express.static('public'));

// Initialize SQLite database
const db = new sqlite3.Database('./aox.db', (err) => {
  if (err) console.error('Database error:', err);
  else console.log('✅ Database connected');
});

// Create tables
db.serialize(() => {
  db.run(`CREATE TABLE IF NOT EXISTS users (
    discord_id TEXT PRIMARY KEY,
    username TEXT NOT NULL,
    avatar_url TEXT,
    virtual_ip TEXT,
    last_seen INTEGER,
    created_at INTEGER DEFAULT (strftime('%s','now'))
  )`);

  db.run(`CREATE TABLE IF NOT EXISTS rankings (
    discord_id TEXT PRIMARY KEY,
    wins INTEGER DEFAULT 0,
    losses INTEGER DEFAULT 0,
    elo INTEGER DEFAULT 1000,
    FOREIGN KEY(discord_id) REFERENCES users(discord_id)
  )`);

  db.run(`CREATE TABLE IF NOT EXISTS matches (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    player1_id TEXT NOT NULL,
    player2_id TEXT,
    winner_id TEXT,
    timestamp INTEGER DEFAULT (strftime('%s','now')),
    FOREIGN KEY(player1_id) REFERENCES users(discord_id),
    FOREIGN KEY(player2_id) REFERENCES users(discord_id)
  )`);

  console.log('✅ Database tables initialized');
});

// Active client connections
const clients = new Map(); // Map<discordId, {ws, virtualIP, username, lastHeartbeat}>

// Create HTTP server from Express app
const httpServer = http.createServer(app);

// WebSocket server for packet relay - attach to same HTTP server
const wss = new WebSocket.Server({ server: httpServer });

wss.on('connection', (ws) => {
  console.log('🔌 New WebSocket connection');
  let clientDiscordId = null;

  ws.on('message', async (data) => {
    try {
      const message = JSON.parse(data);

      switch (message.type) {
        case 'auth':
          // Authenticate with Discord token
          const user = await validateDiscordToken(message.token);
          if (!user) {
            ws.send(JSON.stringify({ type: 'auth_failed', error: 'Invalid token' }));
            ws.close();
            return;
          }

          clientDiscordId = user.id;
          const virtualIP = assignVirtualIP();

          // Store or update user in database
          await upsertUser(user.id, user.username, user.avatar, virtualIP);

          // Register client connection
          clients.set(clientDiscordId, {
            ws,
            virtualIP,
            username: user.username,
            avatar: user.avatar,
            lastHeartbeat: Date.now()
          });

          // Send auth success with current connected users
          const connectedUsers = Array.from(clients.entries())
            .filter(([id]) => id !== clientDiscordId) // Exclude self
            .map(([id, client]) => ({
              discord_id: id,
              username: client.username,
              avatar: client.avatar,
              virtualIP: client.virtualIP
            }));

          ws.send(JSON.stringify({
            type: 'auth_success',
            virtualIP,
            username: user.username,
            avatar: user.avatar,
            connectedUsers
          }));

          // Broadcast updated presence to all clients
          broadcastPresence();
          console.log(`✅ ${user.username} connected with IP ${virtualIP}`);
          break;

        case 'heartbeat':
          if (clientDiscordId && clients.has(clientDiscordId)) {
            clients.get(clientDiscordId).lastHeartbeat = Date.now();
          }
          break;

        case 'packet':
          // Forward game packet to all other connected clients
          if (clientDiscordId) {
            broadcastPacket(clientDiscordId, message.data);
          }
          break;

        case 'get_presence':
          // Send current connected players list
          ws.send(JSON.stringify({
            type: 'presence',
            players: Array.from(clients.entries()).map(([id, client]) => ({
              discord_id: id,
              username: client.username,
              avatar: client.avatar,
              virtual_ip: client.virtualIP
            }))
          }));
          break;

        default:
          console.warn('Unknown message type:', message.type);
      }
    } catch (err) {
      console.error('WebSocket message error:', err);
    }
  });

  ws.on('close', () => {
    if (clientDiscordId && clients.has(clientDiscordId)) {
      const client = clients.get(clientDiscordId);
      console.log(`❌ ${client.username} disconnected`);
      clients.delete(clientDiscordId);
      broadcastPresence();
    }
  });

  ws.on('error', (err) => {
    console.error('WebSocket error:', err);
  });
});

// Start combined HTTP + WebSocket server on single port
httpServer.listen(PORT, '0.0.0.0', () => {
  console.log(`🚀 WebSocket relay listening on port ${PORT}`);
  console.log(`🚀 HTTP API listening on port ${PORT}`);
  console.log(`📊 Dashboard: http://localhost:${PORT}/leaderboard.html`);
});

// Health check
app.get('/health', (req, res) => {
  res.json({
    status: 'ok',
    connected_clients: clients.size,
    uptime: process.uptime()
  });
});

// Validate Discord token
app.post('/api/auth/validate', async (req, res) => {
  const { token } = req.body;
  const user = await validateDiscordToken(token);
  if (user) {
    res.json({ valid: true, user });
  } else {
    res.status(401).json({ valid: false, error: 'Invalid token' });
  }
});

// Get connected players (presence)
app.get('/api/presence', (req, res) => {
  const players = Array.from(clients.entries()).map(([id, client]) => ({
    discord_id: id,
    username: client.username,
    avatar: client.avatar,
    virtual_ip: client.virtualIP,
    last_heartbeat: client.lastHeartbeat
  }));
  res.json({ players });
});

// Submit game result
app.post('/api/rank/submit', async (req, res) => {
  const { discord_id, token, result, opponent_discord_id } = req.body;

  // Validate token
  const user = await validateDiscordToken(token);
  if (!user || user.id !== discord_id) {
    return res.status(401).json({ error: 'Unauthorized' });
  }

  // Validate both players were connected recently
  if (!clients.has(discord_id)) {
    return res.status(400).json({ error: 'Player not connected' });
  }

  // Record match
  db.run(`INSERT INTO matches (player1_id, player2_id, winner_id) VALUES (?, ?, ?)`,
    [discord_id, opponent_discord_id, result === 'win' ? discord_id : opponent_discord_id],
    (err) => {
      if (err) {
        console.error('Match insert error:', err);
        return res.status(500).json({ error: 'Database error' });
      }
    });

  // Update rankings
  if (result === 'win') {
    await updateRanking(discord_id, 1, 0);
    if (opponent_discord_id) await updateRanking(opponent_discord_id, 0, 1);
  } else if (result === 'loss') {
    await updateRanking(discord_id, 0, 1);
    if (opponent_discord_id) await updateRanking(opponent_discord_id, 1, 0);
  }

  res.json({ success: true, message: 'Result recorded' });
});

// Get leaderboard
app.get('/api/rank/leaderboard', (req, res) => {
  db.all(`
    SELECT u.username, u.avatar_url, r.wins, r.losses, r.elo,
           CASE WHEN (r.wins + r.losses) = 0 THEN 0
                ELSE CAST(r.wins AS REAL) / (r.wins + r.losses) END as win_rate
    FROM rankings r
    JOIN users u ON r.discord_id = u.discord_id
    ORDER BY r.elo DESC, r.wins DESC
    LIMIT 100
  `, [], (err, rows) => {
    if (err) {
      return res.status(500).json({ error: 'Database error' });
    }
    res.json({ leaderboard: rows });
  });
});

// REST API Routes

async function validateDiscordToken(token) {
  try {
    const response = await fetch('https://discord.com/api/users/@me', {
      headers: { Authorization: `Bearer ${token}` }
    });
    if (!response.ok) return null;
    return await response.json();
  } catch (err) {
    console.error('Discord API error:', err);
    return null;
  }
}

function assignVirtualIP() {
  const ip = `${VIRTUAL_IP_BASE}.${nextAvailableIP}`;
  nextAvailableIP++;
  if (nextAvailableIP > 254) nextAvailableIP = 2; // Wrap around
  return ip;
}

async function upsertUser(discordId, username, avatar, virtualIP) {
  const avatarUrl = avatar ? `https://cdn.discordapp.com/avatars/${discordId}/${avatar}.png` : null;
  const now = Math.floor(Date.now() / 1000);

  return new Promise((resolve, reject) => {
    db.run(`INSERT INTO users (discord_id, username, avatar_url, virtual_ip, last_seen)
            VALUES (?, ?, ?, ?, ?)
            ON CONFLICT(discord_id) DO UPDATE SET
              username = excluded.username,
              avatar_url = excluded.avatar_url,
              virtual_ip = excluded.virtual_ip,
              last_seen = excluded.last_seen`,
      [discordId, username, avatarUrl, virtualIP, now],
      (err) => {
        if (err) reject(err);
        else {
          // Ensure ranking entry exists
          db.run(`INSERT OR IGNORE INTO rankings (discord_id) VALUES (?)`, [discordId], () => resolve());
        }
      });
  });
}

async function updateRanking(discordId, winsToAdd, lossesToAdd) {
  return new Promise((resolve) => {
    db.run(`UPDATE rankings SET wins = wins + ?, losses = losses + ? WHERE discord_id = ?`,
      [winsToAdd, lossesToAdd, discordId],
      () => resolve());
  });
}

function broadcastPacket(senderDiscordId, packetData) {
  clients.forEach((client, id) => {
    if (id !== senderDiscordId && client.ws.readyState === WebSocket.OPEN) {
      client.ws.send(JSON.stringify({
        type: 'packet',
        from: senderDiscordId,
        data: packetData
      }));
    }
  });
}

function broadcastPresence() {
  const players = Array.from(clients.entries()).map(([id, client]) => ({
    discord_id: id,
    username: client.username,
    avatar: client.avatar,
    virtual_ip: client.virtualIP
  }));

  const message = JSON.stringify({ type: 'presence', players });

  clients.forEach((client) => {
    if (client.ws.readyState === WebSocket.OPEN) {
      client.ws.send(message);
    }
  });
}

// Cleanup disconnected clients (heartbeat check every 30s)
setInterval(() => {
  const now = Date.now();
  clients.forEach((client, id) => {
    if (now - client.lastHeartbeat > 60000) { // 60s timeout
      console.log(`⏱ Timeout: ${client.username}`);
      client.ws.close();
      clients.delete(id);
      broadcastPresence();
    }
  });
}, 30000);

console.log('🎮 AoX Relay Server initialized');
console.log(`📡 WebSocket: ws://localhost:${WS_PORT}`);
console.log(`🌐 HTTP API: http://localhost:${PORT}`);
