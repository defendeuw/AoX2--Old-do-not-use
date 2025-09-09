# AoX2

Fresh start.

## Hub

### Ubuntu

```bash
go build -o out/hub ./...
./out/hub &
curl -sS http://127.0.0.1:8086/healthz

# env override
AOX_ADDR=127.0.0.1:8087 AOX_VPN_DB=./peers.tsv ./out/hub

# flags beat env
AOX_ADDR=127.0.0.1:8088 ./out/hub -addr 127.0.0.1:8089
```

### Windows (PowerShell)

```powershell
go build -o out/hub.exe ./...
& .\out\hub.exe
$env:AOX_ADDR="127.0.0.1:8087"; $env:AOX_VPN_DB="$PWD\peers.tsv"; & .\out\hub.exe
(Invoke-WebRequest http://127.0.0.1:8087/healthz -TimeoutSec 3).Content
$env:AOX_ADDR="127.0.0.1:8088"; & .\out\hub.exe -addr 127.0.0.1:8089
```
