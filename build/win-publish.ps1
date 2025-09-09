param(
  [string]$Configuration = "Release",
  [string]$Rid           = "win-x64"
)

$ErrorActionPreference = "Stop"

# anchor to repo root even if launched from System32/etc.
$ScriptRoot = if ($PSScriptRoot) { $PSScriptRoot } else { Split-Path -Parent $MyInvocation.MyCommand.Path }
if (-not $ScriptRoot) { $ScriptRoot = (Get-Location).Path }
$RepoRoot   = (Resolve-Path (Join-Path $ScriptRoot "..")).Path
$Project    = Join-Path $RepoRoot "AoXClient\AoXClient.csproj"
$OutDir     = Join-Path $RepoRoot "out"

# human-readable display version (free-form)
$InfoVersion = if ($env:AOX_VERSION) { $env:AOX_VERSION } else { "dev-" + (Get-Date -Format "yyyyMMdd.HHmmss") }

# strict numeric file version (all parts <= 65535)
$now   = Get-Date
$base  = Get-Date "2000-01-01Z"
$days  = [int]([Math]::Floor(($now - $base).TotalDays))
$mins  = [int]([Math]::Floor($now.TimeOfDay.TotalMinutes))
$AssemblyVersion = "1.0.0.0"
$FileVersion     = "1.0.$days.$mins"

if (Test-Path $OutDir) { Remove-Item $OutDir -Recurse -Force }
New-Item -ItemType Directory -Path $OutDir | Out-Null

dotnet restore $Project
dotnet publish $Project `
  -c $Configuration -r $Rid --self-contained true `
  /p:PublishSingleFile=true `
  /p:PublishTrimmed=false `
  /p:IncludeNativeLibrariesForSelfExtract=true `
  /p:AssemblyVersion=$AssemblyVersion `
  /p:FileVersion=$FileVersion `
  /p:InformationalVersion=$InfoVersion `
  -o (Join-Path $OutDir "publish")

# zip with absolute paths
$zip = Join-Path $OutDir ("AoX2-$InfoVersion-$Rid.zip")
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory((Join-Path $OutDir "publish"), $zip)

Write-Host "Artifact: $zip" -ForegroundColor Green
