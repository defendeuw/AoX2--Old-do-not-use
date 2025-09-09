package vpn

import (
"bufio"
"os"
"strings"
)

type Lookup struct{ path string }

func NewLookup(path string) *Lookup { return &Lookup{path: path} }

func (l *Lookup) IPForDiscordID(id string) (string, bool) {
f, err := os.Open(l.path)
if err != nil { return "", false }
defer f.Close()

sc := bufio.NewScanner(f)
for sc.Scan() {
// did \t pubkey \t ip \t updated_unix
line := sc.Text()
if line == "" || strings.HasPrefix(line, "#") { continue }
parts := strings.Split(line, "\t")
if len(parts) < 3 { continue }
if parts[0] == id {
return strings.TrimSpace(parts[2]), true
}
}
return "", false
}
