param(
  [string]$repo = "defendeuw/AoX2"
)

# --- Step 1: Write .NET 8 workflow ---
$dotnet = @'
name: .NET Build

on:
  push:
    branches: [ "main" ]
  pull_request:
    branches: [ "main" ]

jobs:
  build:
    runs-on: windows-latest

    steps:
      - uses: actions/checkout@v4

      - name: Setup .NET 8
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'

      - name: Restore dependencies
        run: dotnet restore AoXClient

      - name: Build
        run: dotnet build AoXClient --configuration Release --no-restore

      - name: Publish artifact
        run: dotnet publish AoXClient -c Release -o out
'@

New-Item -ItemType Directory -Force -Path ".github\workflows" | Out-Null
$dotnet | Out-File ".github\workflows\dotnet.yml" -Encoding utf8

# --- Step 2: Write Go workflow ---
$go = @'
name: Go Relay Build

on:
  push:
    branches: [ "main" ]
  pull_request:
    branches: [ "main" ]

jobs:
  build:
    runs-on: ubuntu-latest
    strategy:
      matrix:
        go-version: [ '1.22.x', '1.23.x' ]

    steps:
      - uses: actions/checkout@v4

      - name: Setup Go
        uses: actions/setup-go@v5
        with:
          go-version: ${{ matrix.go-version }}
      - name: Build
        run: go build ./server/relay/...
      - name: Test
        run: go test ./server/relay/...
'@

$go | Out-File ".github\workflows\go.yml" -Encoding utf8

# --- Step 3: Git commit & push workflows ---
git add .github/workflows/dotnet.yml .github/workflows/go.yml
git commit -m "ci: add .NET + Go build workflows"
git push origin main

# --- Step 4: Seed labels ---
$labels = @(
  @{ name="phase:1-ci"; color="1f77b4"; desc="Repo hygiene & CI" },
  @{ name="phase:2-ui"; color="ff7f0e"; desc="New client UI" },
  @{ name="phase:3-relay"; color="2ca02c"; desc="Relay Gateway" },
  @{ name="phase:4-presence"; color="d62728"; desc="Presence & Telemetry" },
  @{ name="phase:5-leaderboard"; color="9467bd"; desc="Leaderboard API & storage" },
  @{ name="phase:6-release"; color="8c564b"; desc="Packaging & release" },
  @{ name="priority:p1"; color="e377c2"; desc="Must-do now" },
  @{ name="priority:p2"; color="7f7f7f"; desc="Important, but later" },
  @{ name="bug"; color="d73a4a"; desc="Something isn’t working" },
  @{ name="enhancement"; color="a2eeef"; desc="New feature request" },
  @{ name="ci"; color="ededed"; desc="CI / automation related" },
  @{ name="ui"; color="c5def5"; desc="UI / frontend related" },
  @{ name="relay"; color="bfd4f2"; desc="Relay backend related" }
)

foreach ($l in $labels) {
  gh label create $l.name --color $l.color --description $l.desc --repo $repo --force
}

# --- Step 5: Seed Phase 1 issues ---
$issues = @(
  @{ title="Phase 1: CI workflows passing"; body="Add and verify .NET 8 and Go relay workflows. Acceptance: ✅ dotnet.yml green, ✅ go.yml green." ; labels="phase:1-ci,ci,priority:p1" },
  @{ title="Phase 1: Repo labels seeded"; body="Seed consistent labels for phases, priorities, types. Acceptance: ✅ Labels visible in repo." ; labels="phase:1-ci,priority:p1" },
  @{ title="Phase 1: Branch protections"; body="Enable protections on main: ✅ Require PR, ✅ CI passing, ✅ No force-push." ; labels="phase:1-ci,priority:p1" }
)

foreach ($i in $issues) {
  gh issue create --repo $repo --title $i.title --body $i.body --label $i.labels
}

# --- Step 6: Apply branch protections on main ---
gh api -X PUT repos/$repo/branches/main/protection `
  -F required_status_checks.strict=true `
  -F required_status_checks.contexts[]=".NET Build" `
  -F required_status_checks.contexts[]="Go Relay Build" `
  -F enforce_admins=true `
  -F required_pull_request_reviews.dismiss_stale_reviews=true `
  -F required_pull_request_reviews.required_approving_review_count=1 `
  -F restrictions=
