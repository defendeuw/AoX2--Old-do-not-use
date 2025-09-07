param(
  [string]$repo = "defendeuw/AoX2"
)

$issues = @(
  @{ title="Phase 2: UI Shell & Navigation"; body="Create a clean ShellForm with navigation tabs (Home, Connect, Presence, Profile, Settings). Must be async-friendly and themable (light/dark)." ; labels="phase:2-ui,ui,priority:p1" },
  @{ title="Phase 2: Discord Auth + Guest Profile"; body="Implement Discord login button. After login, fetch avatar + display name. Guests should auto-generate names like Guest 1, Guest 2. Show logout/login state." ; labels="phase:2-ui,ui,priority:p1" },
  @{ title="Phase 2: Dashboard Layout"; body="Design dashboard with:\n- Player list (name, status, ping, rank)\n- Player profile panel (avatar, display, rank, login/logout)\n- Medium window size, clean layout" ; labels="phase:2-ui,ui,priority:p1" },
  @{ title="Phase 2: Connect Button + Animations"; body="Big connect button with animation (pulse/glow). Show connecting status with progress animation. Wire up to VPS stub (Phase 3 backend later)." ; labels="phase:2-ui,ui,priority:p1" },
  @{ title="Phase 2: Ping & VPS Latency Display"; body="Measure ping to VPS and display ms latency in dashboard. Must update live. Show connection status panel." ; labels="phase:2-ui,ui,priority:p1" },
  @{ title="Phase 2: Rank/ELO Scaffolding"; body="Add basic rank system placeholder (League-style tiers). Show rank next to profile with space for future rank icons. Keep room for challenge/duel system (ELO updates)." ; labels="phase:2-ui,ui,priority:p2" },
  @{ title="Phase 2: Tray Integration"; body="Add tray icon with context menu: Connect / Disconnect / Open / Quit. Show toast/balloon notifications for status changes." ; labels="phase:2-ui,ui,priority:p2" }
)

foreach ($i in $issues) {
  gh issue create --repo $repo --title $i.title --body $i.body --label $i.labels
}
