# init-codex-branch.ps1
# Creates codex/work branch and pushes it upstream

# Make sure repo is clean
git fetch origin

# Create branch (if it doesn’t exist already)
git checkout -b codex/work

# Push to GitHub and set upstream
git push -u origin codex/work

Write-Host "✅ codex/work branch created and pushed. Switch to it for Codex builds."
