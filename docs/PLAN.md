# AoX-LAN — Radmin-style tiny VPN for a small community

**Goal:** one Windows EXE installs a lightweight virtual-LAN client (service + tray).
Old LAN games can host and be discoverable in a lobby without user router setup.

**Server (“Hub”)**
- QUIC/UDP on :443 (tunnel + broadcast relay)
- Presence API: /aox/v1/presence (proxied by Caddy)
- Auth: Discord OAuth (/users/@me)
- Subnet: 10.66.0.0/24 per Discord ID

**Already working**
- POST /presence/announce with Bearer Discord token → { ok, ip, port, game }
- GET  /presence/list → peers (TTL ≈ 180s)

**Milestones**
1. Hub MVP (Go): QUIC, presence, peer/IP manager, broadcast fan-out, systemd.
2. Windows Client MVP: one installer (service + tray + virtual NIC), Discord login,
   heartbeat, firewall rules.
3. Tighten discovery ports after Wireshark capture.
4. Hardening: persistence, metrics, auto-update, signing.