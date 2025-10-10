# VPS Credentials Helper
# Manage your stored VPS credentials

function Show-Credentials {
    $credFile = Join-Path $PSScriptRoot '.vps-credentials'
    if (Test-Path $credFile) {
        Write-Host "`nCurrent VPS Credentials:" -ForegroundColor Cyan
        Get-Content $credFile | ForEach-Object {
            if ($_ -match '^Password\s*=') {
                Write-Host "Password = ********" -ForegroundColor Green
            } elseif ($_ -notmatch '^\s*#' -and $_ -match '=') {
                Write-Host $_ -ForegroundColor Green
            }
        }
    } else {
        Write-Host "No credentials file found at: $credFile" -ForegroundColor Red
    }
}

function Set-Credentials {
    param(
        [string]$Host,
        [string]$User,
        [string]$Password
    )
    
    $credFile = Join-Path $PSScriptRoot '.vps-credentials'
    $template = @"
# VPS Credentials Configuration
# This file is git-ignored for security

[VPS]
Host = $Host
User = $User
AlternateUser = Defend
Password = $Password

[Options]
# Timeout in seconds for SSH connections
ConnectionTimeout = 30

# Default SSH port
Port = 22
"@
    
    $template | Set-Content $credFile
    Write-Host "Credentials saved to: $credFile" -ForegroundColor Green
    Write-Host "This file is automatically excluded from git." -ForegroundColor Yellow
}

function Test-Connection {
    Write-Host "`nTesting VPS connection..." -ForegroundColor Cyan
    & "$PSScriptRoot\vps-connect.ps1" -Command "echo 'Connection successful!'; uname -a"
}

# Main menu
Write-Host @"

VPS Credentials Manager
========================

"@ -ForegroundColor Cyan

$choice = Read-Host "Choose action: [V]iew | [E]dit | [T]est | [Q]uit"

switch ($choice.ToUpper()) {
    'V' { Show-Credentials }
    'E' {
        $h = Read-Host "Host IP (press Enter for current)"
        $u = Read-Host "Username (press Enter for current)"
        $p = Read-Host "Password" -AsSecureString
        $pPlain = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto([System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($p))
        
        # Load current if not provided
        $credFile = Join-Path $PSScriptRoot '.vps-credentials'
        if ((Test-Path $credFile) -and (-not $h -or -not $u)) {
            $current = Get-Content $credFile | ConvertFrom-StringData
            $h = if ($h) { $h } else { $current.Host }
            $u = if ($u) { $u } else { $current.User }
        }
        
        Set-Credentials -Host $h -User $u -Password $pPlain
    }
    'T' { Test-Connection }
    default { Write-Host "Exiting..." -ForegroundColor Gray }
}
