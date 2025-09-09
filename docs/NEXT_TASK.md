# Next Task — Hub MVP (Server, Go)

- Flags:
  --listen-quic :443
  --listen-api  127.0.0.1:8086
  --state       /var/lib/aox-hub/state.db

- Endpoints (same contract as current bash service):
  POST /aox/v1/presence/announce  (validate Discord Bearer via /users/@me, TTL 180s)
  GET  /aox/v1/presence/list

- Core:
  * stable IP from 10.66.0.0/24 per Discord ID (persisted)
  * QUIC sessions to online peers; UDP broadcast fan-out
  * structured logs
  * systemd unit + Caddy sample