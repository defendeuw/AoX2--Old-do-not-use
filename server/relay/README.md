# Relay Gateway (skeleton)

- HTTP GET /healthz -> 200 ok
- WebSocket /ws -> echoes frames (placeholder)

Next:
- AuthN via Discord token -> session binding
- Relay messages over multiplexed channels
- Add TURN/UDP relay (coturn) in infra
