package main

import (
	"flag"
	"log"
	"net/http"
	"os"
	"time"

	"github.com/defendeuw/AoX2/hub/internal/discord"
	"github.com/defendeuw/AoX2/hub/internal/presence"
	"github.com/defendeuw/AoX2/hub/internal/vpn"
)

func getenv(k, d string) string {
	if v := os.Getenv(k); v != "" {
		return v
	}
	return d
}

func main() {
	const (
		defaultAddr  = "127.0.0.1:8086"
		defaultVPNDB = "/etc/aox-vpn/peers.tsv"
	)

	addrEnv := getenv("AOX_ADDR", defaultAddr)
	vpnDBEnv := getenv("AOX_VPN_DB", defaultVPNDB)

	addr := flag.String("addr", addrEnv, "listen address")
	vpnDB := flag.String("vpn-db", vpnDBEnv, "path to VPN peers TSV")
	flag.Parse()

	listenAPI := *addr
	ttlSec := getenv("PRESENCE_TTL", "180")
	ttl, err := time.ParseDuration(ttlSec + "s")
	if err != nil {
		ttl = 180 * time.Second
	}

	vpnLookup := vpn.NewLookup(*vpnDB)

	store := presence.NewStore(ttl)

	mux := http.NewServeMux()

	// GET /aox/v1/presence/list
	mux.HandleFunc("/aox/v1/presence/list", func(w http.ResponseWriter, r *http.Request) {
		if r.Method != http.MethodGet {
			http.Error(w, `{"error":"method_not_allowed"}`, http.StatusMethodNotAllowed)
			return
		}
		presence.HandleList(store, w, r)
	})

	// POST /aox/v1/presence/announce
	mux.HandleFunc("/aox/v1/presence/announce", func(w http.ResponseWriter, r *http.Request) {
		if r.Method != http.MethodPost {
			http.Error(w, `{"error":"method_not_allowed"}`, http.StatusMethodNotAllowed)
			return
		}
		// 1) Bearer -> Discord id
		did, status, derr := discord.IDFromRequest(r)
		log.Printf("announce: auth status=%d err=%v", status, derr)
		if status != http.StatusOK {
			http.Error(w, `{"error":"unauthorized"}`, http.StatusUnauthorized)
			return
		}
		// 2) Lookup VPN IP from TSV
		ip, ok := vpnLookup.IPForDiscordID(did)
		if !ok {
			http.Error(w, `{"error":"no_vpn_ip_for_user"}`, http.StatusForbidden)
			return
		}
		// 3) Update store
		presence.HandleAnnounce(store, did, ip, w, r)
	})

	mux.HandleFunc("/healthz", func(w http.ResponseWriter, r *http.Request) {
		if r.Method != http.MethodGet {
			http.Error(w, `{"error":"method_not_allowed"}`, http.StatusMethodNotAllowed)
			return
		}
		_, _ = w.Write([]byte("ok"))
	})

	s := &http.Server{
		Addr:              listenAPI,
		Handler:           mux,
		ReadHeaderTimeout: 5 * time.Second,
	}

	log.Printf("hub: listen api http://%s  ttl=%s  vpnDB=%s", listenAPI, ttl, *vpnDB)
	log.Fatal(s.ListenAndServe())
}
