# VPS Quick Access Scripts

These scripts help you manage your VPS at `217.154.63.61` with minimal typing.

## 📁 Scripts

### `vps-manage.ps1` - Main Management Tool
The easiest way to manage your VPS. Credentials are already saved.

**Quick Commands:**
```powershell
# Connect interactively
.\scripts\vps-manage.ps1 -Action connect

# Check server status
.\scripts\vps-manage.ps1 -Action status

# Stop game servers
.\scripts\vps-manage.ps1 -Action stop-games

# Start game servers
.\scripts\vps-manage.ps1 -Action start-games

# View recent logs
.\scripts\vps-manage.ps1 -Action logs

# Update system
.\scripts\vps-manage.ps1 -Action update

# Restart VPS
.\scripts\vps-manage.ps1 -Action restart
```

### `vps-connect.ps1` - Direct SSH Connection
For custom commands:
```powershell
# Interactive session
.\scripts\vps-connect.ps1

# Run a specific command
.\scripts\vps-connect.ps1 -Command "ls -la /home"
.\scripts\vps-connect.ps1 -Command "df -h"
.\scripts\vps-connect.ps1 -Command "free -m"
```

## 🔧 Setup (One-time)

For the smoothest experience with automated passwords, install PuTTY:
```powershell
winget install PuTTY.PuTTY
```

This gives you the `plink` command which supports password automation.

## 🎮 Your Current Setup

- **Server:** 217.154.63.61
- **User:** root
- **Current Use:** Valheim + Boat Game servers
- **Credentials:** Stored in scripts (root/Snowman or Defend/Snowman)

## 💡 VS Code Tasks (Optional)

You can add these to `.vscode/tasks.json` for even quicker access:

```json
{
  "label": "VPS: Connect",
  "type": "shell",
  "command": "pwsh",
  "args": ["-NoProfile", "-File", "${workspaceFolder}/scripts/vps-manage.ps1", "-Action", "connect"]
},
{
  "label": "VPS: Status",
  "type": "shell",
  "command": "pwsh",
  "args": ["-NoProfile", "-File", "${workspaceFolder}/scripts/vps-manage.ps1", "-Action", "status"]
}
```

## 🚀 School Project Integration

These scripts are ready for your school project. You can:
1. Set up services on the VPS with minimal commands
2. Stop game servers to free resources: `.\scripts\vps-manage.ps1 -Action stop-games`
3. Deploy your project files
4. Run status checks easily

## 📝 Examples for School Project

```powershell
# Check what's running
.\scripts\vps-manage.ps1 -Action status

# Free up resources
.\scripts\vps-manage.ps1 -Action stop-games

# Run custom setup commands
.\scripts\vps-connect.ps1 -Command "mkdir -p /var/www/school-project"
.\scripts\vps-connect.ps1 -Command "systemctl status nginx"

# Copy files (using SCP separately)
scp -r ./my-project root@217.154.63.61:/var/www/
```

## 🔐 Security Note

Credentials are stored in these scripts for your convenience and accessibility needs. Keep these files secure and don't commit them to public repositories.

---
Created to assist with minimal typing requirements.
