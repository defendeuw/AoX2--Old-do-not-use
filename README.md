# AoX2

Fresh start.

## Project docs
- **Plan:** [docs/PLAN.md](docs/PLAN.md)
- **Next Task:** [docs/NEXT_TASK.md](docs/NEXT_TASK.md)
## Hub (server) quick start

- Endpoints:
  - `POST /aox/v1/presence/announce`  (Authorization: Bearer <Discord OAuth user token>)
  - `GET  /aox/v1/presence/list`
- Env:
  - `LISTEN_API` (default `127.0.0.1:8086`)
  - `PRESENCE_TTL` seconds (default `180`)
  - `VPN_DB` TSV path (default `/etc/aox-vpn/peers.tsv`)
- Build: `go build ./cmd/hub` → `aox-hub`
- Systemd & Caddy samples in `deploy/`
