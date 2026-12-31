# tepi-relay

Relay kecil supaya aplikasi Tepi di Android bisa menjangkau Tepi di laptop dari jaringan mana pun, tanpa VPN dan tanpa Wi-Fi yang sama.

Laptop membuka WebSocket keluar ke relay. HP mengirim request HTTPS biasa ke relay, lalu relay meneruskannya lewat WebSocket itu. Isi request dan balasan tetap tersegel (AES-256 + HMAC) dengan kunci pasangan laptop↔HP. Relay cuma membawa teks base64 yang tidak bisa ia baca atau palsukan.

```
HP ──HTTPS──► Cloudflare ──tunnel──► tepi-relay :8787 ◄──WSS (keluar)── Tepi di laptop
```

- Node.js 18 atau lebih baru, satu dependensi: `ws` 8.18.0
- HTTP biasa di `PORT` (bawaan 8787). TLS ditangani Cloudflare.
- Isi request tidak pernah dicatat di log. Log hanya mencatat link laptop naik/turun dan nama endpoint + status per request (8 karakter awal id).

## Setup relay sendiri

Tepi tidak menyediakan relay publik. Kalau mau HP tersambung ke laptop dari luar Wi-Fi, jalankan relay di server milikmu. Kebutuhannya kecil: Node.js atau Docker, sekitar 30 MB RAM, dan satu domain/subdomain HTTPS.

Ganti `relay.domainmu.com` di bawah dengan domainmu.

### 1. Pilih cara membuka relay ke internet

| Cara | Cocok untuk | Butuh |
| --- | --- | --- |
| **A. Cloudflare Tunnel** | Server di rumah/LAN tanpa IP publik | Domain di Cloudflare, `cloudflared` di server |
| **B. Reverse proxy (Caddy/Nginx)** | VPS dengan IP publik | DNS A record ke IP server, port 443 terbuka |

### 2. Jalankan relay

```sh
git clone https://github.com/Pejuang-Teknologi-Digital/tepi.git
cd tepi/relay
docker compose up -d --build
curl http://127.0.0.1:8787/healthz     # {"ok":true,"laptops":0,"uptime":3}
```

Tanpa Docker: `npm install && npm start` (Node.js 18+). Uji lokal: `npm test`.

`docker-compose.yml` mengikat port ke `127.0.0.1:8787`, jadi relay hanya bisa dijangkau dari server itu sendiri (lewat tunnel atau proxy di langkah 3).

### 3a. Cloudflare Tunnel

Zero Trust › Networks › Tunnels › (tunnel) › Public Hostname › Add:

| Public hostname | Service |
| --- | --- |
| `relay.domainmu.com` | `http://localhost:8787` |

Atau di `config.yml` cloudflared:

```yaml
ingress:
  - hostname: relay.domainmu.com
    service: http://localhost:8787
  - service: http_status:404
```

Kalau cloudflared jalan di Docker, gabungkan relay ke network-nya (buka komentar `networks` di `docker-compose.yml`, hapus `ports`) dan pakai `http://tepi-relay:8787`. Jangan pasang Cloudflare Access di hostname ini.

### 3b. Caddy (VPS)

```caddy
relay.domainmu.com {
	request_body {
		max_size 2MB
	}
	reverse_proxy 127.0.0.1:8787 {
		flush_interval -1
		transport http {
			read_timeout 95s
		}
	}
}
```

Nginx: `proxy_pass http://127.0.0.1:8787;`, `proxy_http_version 1.1;`, header `Upgrade`/`Connection` untuk WebSocket, `proxy_read_timeout 95s;`, `client_max_body_size 2m;`.

Kalau tidak di belakang Cloudflare, set `TRUST_CF=0`.

### 4. Cek dari luar

```sh
curl https://relay.domainmu.com/healthz
```

### 5. Sambungkan Tepi

1. Laptop: Pengaturan › HP dan akun › HP › nyalakan **Hubungkan HP** dan **Sambung dari mana saja (relay)**.
2. Isi **Alamat relay** dengan `https://relay.domainmu.com`, tekan Enter. **Status relay** harus "Tersambung".
3. **Buat kode**, lalu pindai QR dari Tepi Android. QR membawa alamat relay, jadi HP otomatis memakainya saat tidak di Wi-Fi yang sama.

### 6. Kunci relay untuk laptopmu saja (disarankan)

Isi relay tetap terenkripsi, tetapi tanpa batasan siapa pun yang tahu alamatnya bisa memakai bandwidth servermu. Ambil id laptop dari log (`docker logs tepi-relay`, baris `link up <8 karakter>`) atau dari QR (`r=.../x/<32 hex>`), lalu buat `docker-compose.override.yml` di server (jangan di-commit):

```yaml
services:
  tepi-relay:
    environment:
      - RELAY_IDS=<32 hex id laptop>,<id laptop lain>
```

`docker compose up -d` lagi. Laptop lain yang mencoba tersambung dapat 403.

### Variabel lingkungan

| Nama | Bawaan | Arti |
| --- | --- | --- |
| `PORT` | `8787` | Port HTTP |
| `HOST` | `0.0.0.0` | Alamat bind di dalam container |
| `TRUST_CF` | `1` | Pakai header `CF-Connecting-IP` sebagai IP klien untuk batas laju. Matikan (`0`) kalau relay dibuka tanpa Cloudflare. |
| `RATE_X` | `600` | Request HP per IP per menit |
| `RATE_LINK` | `20` | Percobaan sambung laptop per IP per menit |
| `RELAY_IDS` | kosong | Daftar id laptop (dipisah koma) yang boleh tersambung. Kosong = semua |
| `RELAY_LOG` | `1` | `0` mematikan catatan endpoint dan status per request |
| `RELAY_ADMIN` | kosong | Kunci admin untuk `GET /stats`. Kosong = `/stats` tidak ada (404). Pakai string acak panjang, simpan di `docker-compose.override.yml`, jangan di-commit |

### Statistik pemakaian

Relay menghitung pemakaian di memori (hilang saat relay restart): per laptop (8 karakter awal id) jumlah request, byte masuk (HP → laptop) dan keluar (laptop → HP), terakhir terlihat, link naik sejak kapan, jumlah sambungan, dan total byte per hari untuk 7 hari terakhir. Isi body, id lengkap, dan secret tidak pernah disimpan.

```sh
# di server: buat kunci sekali, taruh di override sebagai RELAY_ADMIN=...
openssl rand -hex 24

curl -s -H "X-Relay-Admin: $RELAY_ADMIN" https://relay.domainmu.com/stats
```

```jsonc
{"ok":true,"startedAt":"2026-12-24T08:00:00.000Z","uptime":7200,"laptops":1,
 "totals":{"requests":812,"bytesIn":1048576,"bytesOut":5242880,"links":3},
 "perLaptop":{"905a5487":{"online":true,"requests":812,"bytesIn":1048576,"bytesOut":5242880,
   "lastSeen":"2026-12-24T09:59:58.000Z","linkUpSince":"2026-12-24T08:01:10.000Z","links":3,
   "bytesPerDay":{"2026-12-24":6291456}}}}
```

Kunci salah atau tidak ada dapat 403, paling banyak 30 percobaan per IP per menit.

## Endpoint

| Metode dan path | Siapa | Arti |
| --- | --- | --- |
| `GET /healthz` | siapa saja | `{"ok":true,"laptops":N,"uptime":detik}` |
| `GET /stats` + header `X-Relay-Admin: <RELAY_ADMIN>` | admin | Statistik pemakaian (lihat di atas). 404 kalau `RELAY_ADMIN` kosong, 403 kalau kunci salah |
| `GET /link?id=<laptopId>` (upgrade WebSocket) + header `X-Tepi-Link: <linkSecret>` | laptop | Daftarkan laptop |
| `POST /x/<laptopId>/phone/<nama>` | HP | Diteruskan ke laptop sebagai `/phone/<nama>` |

### Kepemilikan id laptop

`laptopId = hex(SHA-256(UTF-8(linkSecret)))` 32 karakter pertama. `linkSecret` adalah 32 byte acak (base64) yang dibuat Tepi sekali dan disimpan terenkripsi DPAPI di laptop (`phone.relay.secret`, tidak ikut ekspor pengaturan). Relay menghitung ulang hash di setiap sambungan, jadi tanpa secret tidak ada yang bisa mengaku sebagai laptop itu. Satu socket aktif per id; sambungan baru menggantikan yang lama.

### Protokol WebSocket (relay ↔ laptop)

Semua pesan berupa teks JSON.

```jsonc
// relay → laptop
{"t":"req","rid":"1a","method":"POST","path":"/phone/events",
 "headers":{"content-type":"text/plain","x-tepi-mac":"…","x-tepi-time":"…","x-tepi-nonce":"…"},
 "bodyBase64":"…"}
{"t":"ping"}                     // tiap 25 dtk, plus ping frame WebSocket

// laptop → relay
{"t":"res","rid":"1a","status":200,"headers":{"x-tepi-mac":"…","content-type":"text/plain"},"bodyBase64":"…"}
{"t":"pong"}
```

- Hanya header `X-Tepi-*` dan `Content-Type` yang diteruskan, ke dua arah.
- Banyak request berjalan bersamaan, dibedakan dengan `rid`. Long-poll `/phone/events` tidak menahan request lain.
- Batas: body HP 1 MB (chunk `put` 384 KB jadi sekitar 700 KB setelah base64 + segel), pesan WebSocket 4 MB, paling banyak 16 request tertunda per laptop, batas tunggu 90 dtk (Cloudflare memutus di 100 dtk).
- Laptop yang tidak membalas ping sebelum ping berikutnya (25 dtk) diputus. Laptop menyambung ulang sendiri (jeda 2, 4, 8 … 60 dtk) dan juga memutus kalau tidak mendengar apa pun selama 80 dtk.

### Jawaban relay sendiri (JSON, bukan dari laptop)

| Status | `error` | Arti |
| --- | --- | --- |
| 503 | `offline` | Laptop tidak tersambung ke relay |
| 502 | `offline` / `replaced` / `send` | Laptop putus di tengah request |
| 504 | `timeout` | Laptop tidak menjawab dalam 90 dtk |
| 429 | `rate` / `busy` | Batas laju atau antrean penuh |
| 413 | `too big` | Body di atas 1 MB |
| 404 | `path` | Id atau path tidak sah (path wajib `phone/[a-z]{1,16}`) |

Status lain (200, 400, 403, 404 dari laptop) diteruskan apa adanya. Body 400/403/404 dari laptop kosong.

## Kontrak untuk aplikasi Android

Yang berubah di sisi HP hanya **alamat dasar**. Header, body, segel, dan MAC sama persis dengan mode Wi-Fi.

1. **QR pasangan** sekarang bisa membawa parameter `r`:

   ```
   tepi://pair?a=192.168.0.10:49655,10.0.0.7:49655&c=ABCD-EFGH-JKMN&r=https%3A%2F%2Frelay.domainmu.com%2Fx%2F0123456789abcdef0123456789abcdef
   ```

   - `a`: alamat LAN `ip:port` (bisa kosong), dipakai lewat `http://ip:port`.
   - `c`: kode pasangan (sama seperti sekarang).
   - `r` (opsional, URL-encoded): **base relay**, misalnya `https://relay.domainmu.com/x/<laptopId>`. Ada hanya kalau relay di laptop nyala.

2. **URL request** = `base + path`, dengan path tetap `/phone/pair`, `/phone/events`, `/phone/decide`, `/phone/push`, `/phone/put`, `/phone/get`.
   - LAN: `http://192.168.0.10:49655/phone/events`
   - Relay: `https://relay.domainmu.com/x/<laptopId>/phone/events`

3. **MAC tetap dihitung atas path `/phone/...`**, bukan path lengkap relay:
   `HMAC(Sub(k,"mac"), "POST\n/phone/events\n" + time + "\n" + nonce + "\n" + body)`. Balasan diverifikasi dengan `X-Tepi-Mac` = `HMAC(Sub(k,"mac"), "reply\n" + nonce + "\n" + body)` seperti biasa.

4. **Menyimpan base relay**: balasan `/phone/pair` dan setiap balasan `/phone/events` (setelah dibuka segelnya) membawa field `"r"` berisi base relay kalau relay nyala. HP sebaiknya menyimpan nilai terbaru, supaya HP yang dipasangkan lewat Wi-Fi tetap bisa memakai relay tanpa pindai ulang. Field tidak ada berarti relay mati.

5. **Pilih jalur**: coba LAN dulu (cepat, timeout pendek ~2 dtk). Kalau gagal, pakai relay. Selama memakai relay, coba LAN lagi sesekali (misalnya tiap beberapa menit atau saat Wi-Fi berganti).

6. **Kesalahan relay** (503/502/504/429 dengan body JSON tanpa `X-Tepi-Mac`) berarti laptop sedang tidak terjangkau, bukan pasangan rusak. Jangan hapus pasangan; coba lagi dengan jeda. Hanya 403 dari laptop (lewat LAN atau relay) yang berarti kunci tidak cocok.

7. Batas waktu HTTP di HP untuk `/phone/events` lewat relay minimal 40 dtk (laptop menahan long-poll sampai 25 dtk).

8. Tidak perlu header tambahan. Jangan kirim `Origin` (laptop menolaknya).

