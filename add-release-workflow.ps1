$workflowPath = ".github\workflows\release.yml"

$workflow = @'
name: Release AoX2

on:
  push:
    tags:
      - "v*.*.*"

jobs:
  release:
    name: Build and Release
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v4

      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'

      - run: dotnet publish AoXClient\AoXClient.csproj -c Release -r win-x64 --self-contained false -o publish/

      - name: Upload Client Artifact
        uses: actions/upload-artifact@v4
        with:
          name: AoX2-Client
          path: publish/

  relay:
    name: Build Relay
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4

      - uses: actions/setup-go@v5
        with:
          go-version: '1.23.x'

      - run: go build -o relay ./server/relay/...

      - name: Upload Relay Artifact
        uses: actions/upload-artifact@v4
        with:
          name: AoX2-Relay
          path: relay

  publish:
    name: Publish Release
    needs: [release, relay]
    runs-on: ubuntu-latest
    steps:
      - uses: actions/download-artifact@v4
        with:
          name: AoX2-Client
          path: ./artifacts/client

      - uses: actions/download-artifact@v4
        with:
          name: AoX2-Relay
          path: ./artifacts/relay

      - name: Create GitHub Release
        uses: softprops/action-gh-release@v2
        with:
          files: |
            ./artifacts/client/**
            ./artifacts/relay/**
'@

$workflow | Out-File $workflowPath -Encoding utf8

git add $workflowPath
git commit -m "ci: add release workflow for tagged versions"
git push origin codex/work

Write-Host "✅ Release workflow added. Tagging a commit (e.g., v0.1.0) will create a GitHub Release with client + relay binaries."
