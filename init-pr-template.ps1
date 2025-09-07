# init-pr-template.ps1
# Creates a pull request template for Codex → main merges

$template = @'
# 🚀 Codex → Main PR Checklist

## Summary
<!-- Describe what Codex built here -->

## Checklist
- [ ] ✅ Builds locally (WinForms client + Go relay)
- [ ] ✅ CI green on GitHub Actions
- [ ] ✅ UI tested: 
  - Discord login button works
  - Guest profile fallback works
  - Player list shows (name, ping, rank)
  - Connect button animates + updates state
- [ ] ✅ No debug/test code left in
- [ ] ✅ Labels applied (phase, priority, type)

## Notes
<!-- Any known issues, stubs, or next steps -->
'@

New-Item -ItemType Directory -Force -Path ".github\pull_request_template" | Out-Null
$template | Out-File ".github\pull_request_template\default.md" -Encoding utf8

git add .github\pull_request_template\default.md
git commit -m "chore: add PR template for Codex → main"
git push origin codex/work

Write-Host "✅ PR template created and pushed to codex/work branch."
