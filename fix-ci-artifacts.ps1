$workflowPath = ".github\workflows\dotnet.yml"

$workflow = @'
name: Build AoX2

on:
  push:
    branches: [ "main", "codex/work" ]
  pull_request:
    branches: [ "main" ]

jobs:
  dotnet-client:
    name: .NET Client Build
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'
      - run: dotnet restore AoXClient\AoXClient.csproj
      - run: dotnet publish AoXClient\AoXClient.csproj -c Release -r win-x64 --self-contained false -o publish/
      - uses: actions/upload-artifact@v4
        with:
          name: AoX2-Client
          path: publish/

  go-relay:
    name: Go Relay Build
    runs-on: ubuntu-latest
    strategy:
      matrix:
        go-version: [ '1.22.x', '1.23.x' ]
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-go@v5
        with:
          go-version: ${{ matrix.go-version }}
      - run: go build -o relay ./server/relay/...
      - run: go test ./server/relay/...
      - uses: actions/upload-artifact@v4
        with:
          name: AoX2-Relay
          path: relay
'@

$workflow | Out-File $workflowPath -Encoding utf8

git add $workflowPath
git commit -m "ci: publish artifacts (.NET exe + Go relay binary)"
git push origin codex/work

Write-Host "✅ Dual-runner CI now publishes artifacts: WinForms exe + Go relay binary."
