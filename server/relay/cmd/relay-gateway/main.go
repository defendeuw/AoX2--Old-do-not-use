package main

import (
"log"
"net/http"
"time"

"github.com/gorilla/websocket"
)

var upgrader = websocket.Upgrader{
CheckOrigin: func(r *http.Request) bool { return true },
}

func handleHealth(w http.ResponseWriter, r *http.Request) {
w.WriteHeader(http.StatusOK)
_, _ = w.Write([]byte("ok"))
}

func handleWS(w http.ResponseWriter, r *http.Request) {
conn, err := upgrader.Upgrade(w, r, nil)
if err != nil {
log.Printf("upgrade: %v", err)
return
}
defer conn.Close()

for {
mt, msg, err := conn.ReadMessage()
if err != nil {
log.Printf("read: %v", err)
break
}
// Echo for now; later, route to tunnel session.
if err := conn.WriteMessage(mt, msg); err != nil {
log.Printf("write: %v", err)
break
}
}
}

func main() {
mux := http.NewServeMux()
mux.HandleFunc("/healthz", handleHealth)
mux.HandleFunc("/ws", handleWS)

srv := &http.Server{
Addr:              ":8080",
Handler:           mux,
ReadHeaderTimeout: 5 * time.Second,
}

log.Println("relay-gateway listening on :8080 (GET /healthz, WS /ws)")
log.Fatal(srv.ListenAndServe())
}
