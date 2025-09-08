package tunnel

// TODO: Expand with authenticated sessions, multiplexed channels,
// and UDP/TCP relaying once Discord/identity handoff is wired.
type Session struct {
ID   string
User string
}
