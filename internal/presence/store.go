package presence

import (
"encoding/json"
"io"
"log"
"net/http"
"strconv"
"strings"
"sync"
"time"
)

type Entry struct {
DiscordID string `json:"discord_id"`
IP        string `json:"ip"`
Port      int    `json:"port"`
Game      string `json:"game"`
Updated   int64  `json:"updated_unix"`
}

type Store struct {
mu   sync.Mutex
ttl  time.Duration
data map[string]Entry // key = discordID
}

func NewStore(ttl time.Duration) *Store {
s := &Store{ttl: ttl, data: make(map[string]Entry)}
go func() {
t := time.NewTicker(time.Second * 15)
for range t.C {
s.gc()
}
}()
return s
}

func (s *Store) gc() {
s.mu.Lock()
defer s.mu.Unlock()
cut := time.Now().Add(-s.ttl).Unix()
for k, v := range s.data {
if v.Updated < cut {
delete(s.data, k)
}
}
}

func (s *Store) Upsert(e Entry) {
s.mu.Lock()
defer s.mu.Unlock()
s.data[e.DiscordID] = e
}

func (s *Store) Live() []Entry {
s.mu.Lock()
defer s.mu.Unlock()
cut := time.Now().Add(-s.ttl).Unix()
out := make([]Entry, 0, len(s.data))
for _, v := range s.data {
if v.Updated >= cut {
out = append(out, v)
}
}
return out
}

type announceReq struct {
Port int    `json:"port"`
Game string `json:"game"`
}

func HandleAnnounce(store *Store, did, ip string, w http.ResponseWriter, r *http.Request) {
body, _ := io.ReadAll(io.LimitReader(r.Body, 1<<16))
var req announceReq
_ = json.Unmarshal(body, &req)
if req.Port <= 0 || req.Port > 65535 {
http.Error(w, `{"error":"bad_port"}`, http.StatusBadRequest)
return
}
if strings.TrimSpace(req.Game) == "" {
req.Game = "AoX"
}
e := Entry{
DiscordID: did,
IP:        ip,
Port:      req.Port,
Game:      req.Game,
Updated:   time.Now().Unix(),
}
store.Upsert(e)

resp := map[string]any{
"ok":   true,
"ip":   ip,
"port": req.Port,
"game": req.Game,
}
writeJSON(w, http.StatusOK, resp)
}

func HandleList(store *Store, w http.ResponseWriter, _ *http.Request) {
writeJSON(w, http.StatusOK, store.Live())
}

func writeJSON(w http.ResponseWriter, code int, v any) {
b, _ := json.Marshal(v)
w.Header().Set("Content-Type", "application/json")
w.Header().Set("Content-Length", strconv.Itoa(len(b)))
w.WriteHeader(code)
_, _ = w.Write(b)
}
