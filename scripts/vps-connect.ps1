<#
.SYNOPSIS
  Quick SSH connection to VPS with automated authentication
.DESCRIPTION
  Connects to your VPS at 217.154.63.61 with stored credentials.
  Can run commands remotely or open interactive session.
.PARAMETER Command
  Optional command to run on the VPS
.EXAMPLE
  .\vps-connect.ps1
  Opens interactive SSH session
.EXAMPLE
  .\vps-connect.ps1 -Command "systemctl status"
  Runs a command and returns output
#>
param(
    [string]$Command = "",
    [string]$User = "",
    [string]$Host = ""
)

# Load credentials from local file
$credFile = Join-Path $PSScriptRoot '.vps-credentials'
if (-not (Test-Path $credFile)) {
    Write-Error "Credentials file not found: $credFile"
    exit 1
}

$creds = Get-Content $credFile | ConvertFrom-StringData
$Host = if ($Host) { $Host } else { $creds.Host }
$User = if ($User) { $User } else { $creds.User }
$password = $creds.Password

# Check if plink (PuTTY) is available for automated auth
$plinkPath = Get-Command plink -ErrorAction SilentlyContinue

if ($plinkPath) {
    Write-Host "Connecting to $User@$Host using plink..." -ForegroundColor Cyan
    if ($Command) {
        echo y | plink -ssh -batch -pw $password "$User@$Host" $Command
    } else {
        echo y | plink -ssh -pw $password "$User@$Host"
    }
} else {
    Write-Host "plink not found. Using native SSH (may require manual password entry)..." -ForegroundColor Yellow
    Write-Host "Password: $password" -ForegroundColor Green
    
    if ($Command) {
        ssh "$User@$Host" $Command
    } else {
        ssh "$User@$Host"
    }
}
