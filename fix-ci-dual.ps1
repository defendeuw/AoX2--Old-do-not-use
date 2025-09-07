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
      - run: dotnet build AoXClient\AoXClient.csproj -c Release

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
      - run: go build ./server/relay/...
      - run: go test ./server/relay/...
'@

$workflow | Out-File $workflowPath -Encoding utf8

git add $workflowPath
git commit -m "ci: dual-runner setup (.NET on Windows, Go on Linux)"
git push origin codex/work

Write-Host "✅ Dual-runner CI committed: .NET builds on Windows, Go builds on Linux."
