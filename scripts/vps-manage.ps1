<#
.SYNOPSIS
  VPS management helper with common tasks
.DESCRIPTION
  Provides quick commands for common VPS tasks without typing much
#>
param(
    [Parameter(Mandatory=$false)]
    [ValidateSet('connect','status','stop-games','start-games','restart','logs','update','help')]
    [string]$Action = 'help',
    
    [string]$User = "",
    [string]$Host = ""
)

# Load credentials from local file
$credFile = Join-Path $PSScriptRoot '.vps-credentials'
if (-not (Test-Path $credFile)) {
    Write-Error "Credentials file not found: $credFile"
    Write-Host "Please ensure scripts/.vps-credentials exists with your VPS details" -ForegroundColor Yellow
    exit 1
}

$configLines = Get-Content $credFile | Where-Object { $_ -notmatch '^\s*#' -and $_ -match '=' }
$creds = @{}
foreach ($line in $configLines) {
    if ($line -match '^\s*(\w+)\s*=\s*(.+)$') {
        $creds[$matches[1].Trim()] = $matches[2].Trim()
    }
}

$Host = if ($Host) { $Host } else { $creds.Host }
$User = if ($User) { $User } else { $creds.User }
$password = $creds.Password

function Invoke-VPSCommand {
    param([string]$cmd)
    
    Write-Host "Running on VPS: $cmd" -ForegroundColor Cyan
    
    # Try plink first (PuTTY tool with password support)
    $plink = Get-Command plink -ErrorAction SilentlyContinue
    if ($plink) {
        echo y | plink -ssh -batch -pw $password "$User@$Host" $cmd
    } else {
        # Fallback: create temp expect-like script or use ssh with manual password
        Write-Host "Installing PuTTY for automated SSH is recommended:" -ForegroundColor Yellow
        Write-Host "  winget install PuTTY.PuTTY" -ForegroundColor White
        Write-Host "`nFor now, please enter password manually: $password" -ForegroundColor Green
        ssh "$User@$Host" $cmd
    }
}

switch ($Action) {
    'connect' {
        Write-Host "Opening interactive SSH session to $Host..." -ForegroundColor Green
        & "$PSScriptRoot\vps-connect.ps1"
    }
    'status' {
        Invoke-VPSCommand "systemctl status --no-pager | head -20"
    }
    'stop-games' {
        Write-Host "Stopping game servers..." -ForegroundColor Yellow
        Invoke-VPSCommand "systemctl stop valheim boat-game 2>/dev/null || echo 'No game services found'"
    }
    'start-games' {
        Write-Host "Starting game servers..." -ForegroundColor Green
        Invoke-VPSCommand "systemctl start valheim boat-game 2>/dev/null || echo 'No game services found'"
    }
    'restart' {
        Write-Host "Restarting VPS (this will disconnect you)..." -ForegroundColor Red
        Invoke-VPSCommand "reboot"
    }
    'logs' {
        Invoke-VPSCommand "journalctl -n 50 --no-pager"
    }
    'update' {
        Write-Host "Running system updates..." -ForegroundColor Cyan
        Invoke-VPSCommand "apt update && apt upgrade -y"
    }
    'help' {
        Write-Host @"

VPS Management Helper
=====================

Usage: .\vps-manage.ps1 -Action <action>

Actions:
  connect      - Open interactive SSH session
  status       - Show system status
  stop-games   - Stop game servers (Valheim, Boat Game)
  start-games  - Start game servers
  restart      - Reboot the VPS
  logs         - Show recent system logs
  update       - Run system updates (apt update && upgrade)
  help         - Show this help

Quick Examples:
  .\vps-manage.ps1 -Action connect
  .\vps-manage.ps1 -Action status
  .\vps-manage.ps1 -Action stop-games

For custom commands:
  .\vps-connect.ps1 -Command "your command here"

Credentials are stored in this script for your convenience.
Server: $Host
User: $User

"@ -ForegroundColor White
    }
}
