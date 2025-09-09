package discord

import (
"encoding/json"
"errors"
"net/http"
"strings"
"time"
)

var httpc = &http.Client{ Timeout: 5 * time.Second }

func bearerFromAuth(h string) (string, bool) {
h = strings.TrimSpace(h)
if h == "" { return "", false }
if len(h) < 7 { return "", false }
if strings.HasPrefix(strings.ToLower(h), "bearer ") {
return strings.TrimSpace(h[7:]), true
}
return "", false
}

func IDFromRequest(r *http.Request) (string, int, error) {
auth := r.Header.Get("Authorization")
tok, ok := bearerFromAuth(auth)
if !ok { return "", http.StatusUnauthorized, errors.New("missing bearer") }

req, _ := http.NewRequest("GET", "https://discord.com/api/users/@me", nil)
req.Header.Set("Authorization", "Bearer "+tok)

resp, err := httpc.Do(req)
if err != nil { return "", http.StatusUnauthorized, err }
defer resp.Body.Close()

if resp.StatusCode != http.StatusOK {
return "", http.StatusUnauthorized, errors.New("discord http="+resp.Status)
}
var me struct{ ID string `json:"id"` }
if err := json.NewDecoder(resp.Body).Decode(&me); err != nil || me.ID == "" {
return "", http.StatusUnauthorized, errors.New("discord parse id")
}
return me.ID, http.StatusOK, nil
}
