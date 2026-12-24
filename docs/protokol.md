# Protokol

[← Kembali ke README](../README.md)

Dokumen ini adalah kontrak antara Tepi dan program lain di komputer yang sama: perintah `Tepi.exe`, alamat lokal dan tokennya, isi request dan jawabannya, batas, kode keluar, format paket tema, dan format berkas ekspor pengaturan.

Semua yang ada di sini berlaku mulai Tepi 2.6.5, kecuali `--notify` dan `--run` yang sudah ada sebelumnya. `Tepi.exe` versi lama tidak mengenal `--activity`, `--item`, dan `--mcp`: perintah itu diperlakukan seperti membuka Tepi biasa.

## Plugin

Plugin Tepi adalah skrip atau program yang berjalan di prosesnya sendiri dan bicara ke Tepi lewat perintah atau alamat lokal di bawah. Tepi tidak memuat kode orang lain ke prosesnya, tidak menjalankan perintah yang dikirim kepadanya, dan tidak membuka berkas atau jalur dari isi request. Ikon dipilih dari daftar nama yang tetap, teks ditampilkan apa adanya sebagai teks polos. Tombol di island hanya mengembalikan label yang dipilih ke skrip yang menunggu; skrip itu yang memutuskan langkah berikutnya.

Contoh siap pakai ada di [Contoh skrip](contoh-skrip.md).

## Alamat lokal dan token

| | |
|---|---|
| Alamat | `http://127.0.0.1:<port>`, hanya loopback. Tidak bisa dijangkau dari komputer lain. |
| Port | `agent.port` di `%APPDATA%\Tepi\settings.ini`. Instalasi baru memakai port acak 20000 sampai 59999; instalasi lama `47821` sampai **Ganti port acak** ditekan di Pengaturan › Agen coding › Sambungan agen. |
| Token | `agent.token` di berkas yang sama: 48 karakter heksadesimal huruf kecil, dibuat acak saat Tepi pertama kali jalan. Tidak ikut ekspor pengaturan dan tetap ada saat pengaturan disetel ulang. |
| Header | `X-Tepi-Token: <token>` di setiap request. |
| Tanda Tepi jalan | Mutex `Local\TepiIsland`. Perintah `Tepi.exe` di bawah memeriksanya dulu supaya tidak menunggu sambungan yang pasti ditolak. |

`settings.ini` berisi baris `kunci=nilai`. Baca keduanya setiap kali dibutuhkan, karena port bisa diganti dari Pengaturan. Salinan uji yang dijalankan dengan `TEPI_DIR=<folder>` memakai `<folder>\settings.ini`, port dan tokennya sendiri, dan nama mutex yang lain, jadi tidak bertabrakan dengan Tepi yang sedang dipakai.

Siapa pun yang bisa membaca `settings.ini` bisa memakai alamat ini. Berkas itu ada di profil Windows-mu, jadi batasnya adalah akun Windows-mu sendiri.

### Aturan HTTP

- Hanya `POST`. Badan request berupa satu objek JSON UTF-8, dengan `Content-Length`. Chunked tidak didukung. `Expect: 100-continue` dijawab.
- Request yang membawa header `Origin` ditolak, supaya halaman web di browser tidak bisa memakainya.
- Seluruh request harus tiba dalam 10 detik. Header paling besar 64 KB. Badan paling besar 16 KB untuk `/activity`, `/item`, dan `/mcp`, 8 MB untuk `/notify` dan hook agen.
- Paling banyak 32 sambungan terbuka sekaligus. Sambungan berikutnya langsung ditutup.
- Setiap jawaban memakai `Connection: close` dan `Content-Type: application/json`.

| Status | Arti |
|---|---|
| `200` | Diterima. Untuk `/activity` dan `/item`, badan jawaban menjelaskan hasilnya. |
| `400` | Request rusak: bukan objek JSON, badan terlalu besar, atau terlalu lama tiba. |
| `403` | Bukan `POST`, jalur tidak dikenal, token salah atau tidak ada, atau ada header `Origin`. |

### Jalur

| Jalur | Untuk |
|---|---|
| `/notify` | Toast, bilah progres, dan kabar `--run`. |
| `/activity` | Aktivitas di island. |
| `/item` | Butir di bar atas atau Dock. |
| `/mcp` | Diteruskan dari `Tepi.exe --mcp`. Internal, bukan untuk plugin. |
| `/hook`, `/hook/<agent>` | Event agen coding. Lihat [Agen coding](agen.md); bukan untuk plugin. |
| `/usage` | Kuota dari status line `--statusline`. Internal, bukan untuk plugin. |

## Teks

Semua teks dari luar dibersihkan sebelum ditampilkan: karakter kendali (termasuk baris baru dan tab) menjadi satu spasi, karakter tak terlihat dan pembalik arah teks (bidi, zero-width) dibuang, lalu dipotong ke panjang paling banyak. Teks tidak pernah ditafsirkan sebagai markup: `<b>` tampil sebagai `<b>`.

## Ikon

Nama ikon untuk `--activity` dan `--item`. Nama lain, termasuk jalur berkas, diganti `terminal`.

`terminal`, `build`, `code`, `download`, `upload`, `sync`, `video`, `music`, `image`, `cloud`, `mail`, `chat`, `timer`, `bell`, `globe`, `folder`, `document`, `save`, `play`, `star`, `flag`, `check`, `warning`, `info`, `gear`

## `--notify`

```
Tepi.exe --notify <judul> [detail ...] [--progress 0-100] [--id <nama>]
```

Kata pertama adalah judul, sisanya digabung dengan spasi menjadi detail.

- Tanpa `--progress`: satu toast. Paling banyak satu toast per setengah detik; yang lebih rapat dibuang.
- Dengan `--progress` dan `--id`: bilah progres bernama `<nama>`. Kirim angka baru dengan `--id` yang sama untuk memperbaruinya. `100` menutupnya dan memunculkan toast dengan detailnya, atau **selesai** kalau detailnya kosong. Bilah yang tidak diperbarui selama 2 menit hilang. Paling banyak 8 bilah.

Lewat HTTP, `POST /notify`:

```json
{ "hook_event_name": "Notify", "title": "Build", "detail": "langkah 2", "progress": 40, "id": "build" }
```

| Kunci | Isi |
|---|---|
| `title` | Wajib, paling banyak 80 karakter. |
| `detail` | Paling banyak 160 karakter. |
| `progress` | Bilangan bulat; di bawah 0 dianggap 0, di atas 100 dianggap 100. Hanya dipakai kalau `id` ada. |
| `id` | Paling banyak 40 karakter. |

Jawabannya `200` dengan badan kosong. `hook_event_name` selain `Run` diperlakukan sebagai `Notify`.

| Kode keluar | Arti |
|---|---|
| `0` | Terkirim |
| `1` | Tepi tidak jalan |
| `2` | Tanpa judul |

## `--run`

```
Tepi.exe --run <perintah ...>
```

Semua argumen digabung dengan spasi lalu dijalankan di terminal itu sendiri lewat `cmd.exe /d /s /c "<perintah>"`, dengan output tetap di terminal. Kode keluarnya adalah kode keluar perintah itu, atau `2` kalau perintahnya kosong. Perintah tetap dijalankan walau Tepi tidak sedang jalan. Lihat juga [Skrip](skrip.md).

Island hanya menerima kabar mulai dan selesai, lewat `POST /notify`:

```json
{ "hook_event_name": "Run", "id": "3f9c0a1b2c4d", "title": "npm run build", "state": "start", "pid": "12345", "code": "0" }
```

| Kunci | Isi |
|---|---|
| `id` | Paling banyak 40 karakter, sama untuk `start` dan `end`. |
| `title` | Perintahnya, paling banyak 120 karakter. |
| `state` | `start` atau `end`. |
| `pid` | Proses yang menjalankan perintah. Island memeriksanya setiap detik; kalau proses itu sudah tidak ada, run dihapus tanpa toast. |
| `code` | Kode keluar, untuk `end`. `0` memunculkan **Selesai dalam m:ss**, selain itu **Gagal, kode N**. |

Paling banyak 8 run sekaligus.

## `--activity`

Aktivitas menetap di island sampai selesai, dihapus, atau habis masa berlakunya. Butuh **Pengaturan › Agen coding › Skrip dan MCP › Aktivitas dari skrip**, bawaannya mati.

```
Tepi.exe --activity <id> --title <teks> [--detail <teks>] [--progress 0-100 | --busy] [--icon <nama>] [--ttl <detik>] [--button <label>]... [--wait]
Tepi.exe --activity <id> --done [--title <teks>] [--detail <teks>]
Tepi.exe --activity <id> --fail [--title <teks>] [--detail <teks>]
Tepi.exe --activity <id> --remove
```

- Perintah pertama memasang atau memperbarui. `--title` wajib saat `<id>` belum ada; saat memperbarui, yang tidak disebut tetap seperti sebelumnya.
- `--progress` menampilkan persen dan bilah. `--busy` menampilkan lama berjalan, bertambah setiap detik. Keduanya tidak bisa dipakai bersamaan.
- `--ttl` adalah masa berlaku dalam detik, dihitung dari request terakhir untuk `<id>` itu. Bawaan 600, paling sedikit 5, paling banyak 86400. Setiap pembaruan memperpanjangnya, jadi skrip yang berhenti tanpa pamit tidak meninggalkan aktivitas.
- `--button` hanya dipakai bersama `--wait`, paling banyak 3. Tanpa `--wait`, tombol diabaikan.
- `--wait` menahan perintah sampai tombol ditekan atau aktivitasnya berakhir. Label tombol yang ditekan ditulis ke stdout. Pertanyaan dengan tombol tidak berstatus sibuk kecuali `--progress` atau `--busy` disebut.
- `--done` dan `--fail` menghapus aktivitas lalu memunculkan toast berjudul `--title`, atau judul aktivitas itu, dengan detail `--detail`, atau **selesai** dan **gagal**. Toast berikutnya paling cepat setengah detik kemudian, dan bisa tidak tampil kalau sedang ada toast yang lebih penting.
- `--remove` menghapus tanpa toast. Menghapus `<id>` yang tidak ada tetap berhasil.

Di island:

- Aktivitas tampil di bawah lagu yang sedang diputar, rapat, dan timer. Selama lagu tampil, aktivitas menunggu di gelembung samping, berupa cincin progres atau ikonnya.
- Paling banyak 5 aktivitas sekaligus. Island menampilkan 3 baris, yang terbaru di atas, dan `+N` untuk sisanya.
- Aktivitas yang menunggu jawaban naik ke atas dan tidak tertutup toast biasa; hanya toast mendesak (prioritas 3 ke atas) yang menutupinya. Tombolnya baru bisa diklik 0,6 detik setelah muncul. Menekan tombol menghapus aktivitas itu.
- Toast biasa tampil sebentar di atas aktivitas yang tidak bertanya, lalu aktivitas itu kembali.
- Mematikan **Aktivitas dari skrip** menghapus semua aktivitas.
- Tidak ada timer yang hidup selama tidak ada aktivitas. Masa berlaku diurus satu timer sekali jalan yang dipasang ke aktivitas yang paling dulu habis.

### HTTP

`POST /activity`:

```json
{ "id": "build", "title": "Build", "detail": "langkah 2 dari 5", "progress": 40, "icon": "build", "ttl": 600 }
{ "id": "ci", "title": "CI gagal", "icon": "warning", "buttons": ["Buka log", "Tutup"], "wait": true, "ttl": 900 }
{ "id": "build", "state": "done", "detail": "selesai dalam 0:42" }
{ "id": "build", "state": "remove" }
```

| Kunci | Isi |
|---|---|
| `id` | Wajib. 1 sampai 32 karakter dari `A-Z`, `a-z`, `0-9`, `.`, `-`, `_`. |
| `state` | `set` (bawaan), `done`, `fail`, atau `remove`. |
| `title` | Paling banyak 60 karakter. Wajib saat `id` baru. |
| `detail` | Paling banyak 120 karakter. `""` mengosongkannya. |
| `progress` | Angka 0 sampai 100, dibulatkan; di atas 100 dianggap 100, di bawah 0 diabaikan. Teks seperti `"40"` ditolak. |
| `busy` | `true` untuk lama berjalan. Tidak boleh bersama `progress`. |
| `icon` | Nama dari daftar ikon. |
| `ttl` | Detik, bawaan 600, dibatasi 5 sampai 86400. |
| `wait` | `true` untuk menahan jawaban. |
| `buttons` | Larik paling banyak 3 teks, masing-masing paling banyak 24 karakter; teks kosong dibuang. Hanya dipakai bersama `wait`. |

Jawaban `200`:

```json
{ "ok": true }
{ "ok": false, "error": "limit" }
```

Dengan `wait`, jawaban baru dikirim saat aktivitasnya berakhir:

```json
{ "ok": true, "result": "button", "button": "Buka log", "index": 1 }
{ "ok": true, "result": "done" }
```

| `result` | Arti |
|---|---|
| `button` | Tombol ke-`index` (mulai dari 1) ditekan; `button` berisi labelnya. |
| `done` | `state: done` dari request lain. |
| `failed` | `state: fail` dari request lain. |
| `expired` | Masa berlaku habis. |
| `removed` | `state: remove`, atau **Aktivitas dari skrip** dimatikan. |
| `replaced` | Request lain dengan `wait` untuk `id` yang sama. Yang terakhir yang menunggu. |

Kalau pemanggil yang menunggu menutup sambungannya, tombolnya hilang dari island dan aktivitasnya tetap ada sampai masa berlakunya habis. Jangan pasang batas waktu baca pada sambungan yang menunggu.

| `error` | Arti |
|---|---|
| `off` | **Aktivitas dari skrip** mati. |
| `id` | `id` kosong, terlalu panjang, atau memuat karakter lain. |
| `state` | `state` tidak dikenal. |
| `title` | `id` baru tanpa `title`. |
| `limit` | Sudah ada 5 aktivitas. |
| `progress` | `progress` bukan angka, atau bersama `busy`. |
| `ttl` | `ttl` bukan angka. |
| `buttons` | Lebih dari 3 tombol. |
| `error` | Galat di Tepi; dicatat di `tepi.log`. |

### Kode keluar `--activity` dan `--item`

| Kode | Arti |
|---|---|
| `0` | Berhasil. Dengan `--wait`: aktivitas diselesaikan dengan `--done`. |
| `1` | Tepi tidak jalan, tidak menjawab, atau menolak token. |
| `2` | Argumen salah: opsi tidak dikenal, nilai `--progress` atau `--ttl` bukan bilangan bulat, `--progress` bersama `--busy`, atau `--wait` bersama `--done`, `--fail`, atau `--remove`. |
| `3` | Ditolak Tepi. Kata `error` dari tabel di atas ditulis ke stderr. |
| `4` | Dengan `--wait`: masa berlaku habis. |
| `5` | Dengan `--wait`: dihapus, digantikan `--wait` lain, atau fiturnya dimatikan. |
| `6` | Dengan `--wait`: diselesaikan dengan `--fail`. |
| `11`, `12`, `13` | Dengan `--wait`: tombol pertama, kedua, atau ketiga ditekan. Labelnya di stdout. |

`Tepi.exe` adalah program berjendela. cmd di dalam berkas `.cmd` menunggunya selesai. PowerShell hanya menunggu kalau keluarannya dialirkan ke perintah lain, misalnya `| Out-Null` atau `| Out-String`; `$x = & Tepi.exe ...` dan pemanggilan tanpa pipa tidak menunggu. Di cmd interaktif, pakai `start /wait`.

## `--item`

Butir kecil berisi ikon dan teks di bar atas atau Dock. Butuh **Pengaturan › Agen coding › Skrip dan MCP › Butir dari skrip**, bawaannya mati. Tidak ada yang terjadi saat butir diklik.

```
Tepi.exe --item <id> --text <teks> [--icon <nama>] [--where bar|dock] [--ttl <detik>]
Tepi.exe --item <id> --remove
```

- `--where bar` (bawaan untuk butir baru) menaruhnya di kanan bar atas, sebelum ikon tray. `--where dock` menaruhnya di deretan widget Dock. Saat memperbarui tanpa `--where`, tempatnya tetap.
- Butir hanya tampil selama tempatnya menyala: bar atas untuk `bar`; Dock tanpa bar atas untuk `dock`, karena bersama bar atas Dock hanya berisi aplikasi. Selama tempatnya mati, butir tetap tersimpan sampai masa berlakunya habis.
- `--ttl` adalah masa berlaku dalam detik: bawaan 300, paling sedikit 5, paling banyak 86400, dihitung dari request terakhir. Skrip yang memperbarui butir secara berkala sebaiknya memakai masa berlaku sedikit lebih lama dari jedanya.
- Paling banyak 3 butir sekaligus, di bar dan Dock digabung.

`POST /item`:

```json
{ "id": "ci", "text": "CI hijau", "icon": "check", "where": "bar", "ttl": 300 }
{ "id": "ci", "state": "remove" }
```

| Kunci | Isi |
|---|---|
| `id` | Wajib, aturan sama dengan `/activity`. |
| `state` | `set` (bawaan) atau `remove`. |
| `text` | Wajib untuk `set`, paling banyak 24 karakter. |
| `icon` | Nama dari daftar ikon. |
| `where` | `bar` atau `dock`. |
| `ttl` | Detik, bawaan 300, dibatasi 5 sampai 86400. |

Jawabannya sama dengan `/activity` tanpa `wait`. Kata `error` tambahan: `text` (teks kosong) dan `where` (bukan `bar` atau `dock`); `limit` berarti sudah ada 3 butir.

## `--mcp`

`Tepi.exe --mcp` adalah server [Model Context Protocol](https://modelcontextprotocol.io) lewat stdio. Agen coding yang mendukung MCP menjalankannya sebagai proses anak dan bisa memakai island tanpa hook khusus: toast, aktivitas dengan progres, pertanyaan bertombol, timer, dan pengingat. Proses ini tidak menggambar apa pun. Setiap panggilan alat diteruskan ke Tepi yang sedang jalan lewat `POST /mcp` dengan token yang sama seperti perintah lain.

Butuh **Pengaturan › Agen coding › Skrip dan MCP › Server MCP** (`mcp.on`), bawaannya mati. Saat mati, `--mcp` tetap berjalan dan `tools/list` tetap menjawab, tapi setiap `tools/call` dijawab sebagai galat alat dengan teks yang menyuruh menyalakannya. Kalau Tepi tidak sedang jalan, `tools/call` dijawab galat alat **Tepi is not running**.

Konfigurasi klien. Tombol **Salin konfigurasi** di baris yang sama menyalin isi ini dengan lokasi `Tepi.exe` yang sedang dipakai:

```json
{
  "mcpServers": {
    "tepi": {
      "command": "C:\\lokasi\\Tepi.exe",
      "args": ["--mcp"]
    }
  }
}
```

Setiap agen yang tersambung menjalankan satu proses `Tepi.exe --mcp`, sekitar 28 MB selama agen itu jalan. Proses itu menunggu di stdin tanpa timer.

### Transport

- JSON-RPC 2.0 lewat stdin dan stdout, satu pesan per baris, UTF-8. stdout hanya berisi pesan protokol. Tidak ada yang ditulis ke stderr.
- Pesan paling besar 256 KB. Yang lebih besar dibuang dan dijawab `-32600` **Message too large** dengan `id` `null`.
- Proses keluar begitu stdin ditutup. Sebelum keluar, aktivitas dan pertanyaan milik proses ini dihapus dari island. Pengingat tetap ada.
- `ask` hanya menahan panggilannya sendiri. `ping`, panggilan lain, dan `notifications/cancelled` tetap dilayani selama pertanyaan menunggu. Paling banyak 8 panggilan berjalan bersamaan.

### Versi protokol

| Versi | Cara mulai |
|---|---|
| `2025-11-25`, `2025-06-18`, `2025-03-26`, `2024-11-05` | `initialize` lalu `notifications/initialized`. Versi lain yang diminta dijawab dengan `2025-11-25`. `ping` dijawab `{}`. Batch JSON-RPC hanya diterima setelah `initialize` dengan `2025-03-26`. |
| `2026-07-28` | Tanpa `initialize`. Setiap request membawa `_meta` berisi `io.modelcontextprotocol/protocolVersion` dan `io.modelcontextprotocol/clientCapabilities`. `server/discover` menjawab versi yang didukung. Hasil membawa `resultType` dan `_meta` `io.modelcontextprotocol/serverInfo`; `tools/list` dan `server/discover` membawa `ttlMs` dan `cacheScope`. `ping` tidak ada di versi ini. |

Request selain `ping` tanpa `initialize` dan tanpa `_meta` dijawab `-32602`. Versi di `_meta` yang tidak didukung dijawab `-32022` dengan `data.supported`.

### Alat

Semua teks ditampilkan sebagai teks polos dan dibersihkan seperti [Teks](#teks). Argumen yang tidak dikenal, salah jenis, atau melewati batas ditolak sebagai galat alat (`isError: true`) dengan kalimat yang menyebut argumennya, bukan dipotong diam-diam.

| Alat | Argumen | Hasil |
|---|---|---|
| `notify` | `title` (1 sampai 80), `detail` (sampai 160) | Toast. Paling banyak satu per setengah detik untuk semua klien MCP. |
| `progress` | `id` (1 sampai 24, `A-Z a-z 0-9 . _ -`), `title` (sampai 60, wajib untuk `id` baru), `detail` (sampai 120), `percent` (0 sampai 100) atau `busy`, `icon` (nama dari [Ikon](#ikon)), `state` (`running`, `done`, `failed`, `remove`), `ttl_seconds` (30 sampai 86400, bawaan 600) | Aktivitas seperti `--activity`, berbagi batas 5 aktivitas dengan skrip. `id` hanya berlaku untuk proses itu: dua agen dengan `id` sama tidak saling menimpa. |
| `ask` | `question` (1 sampai 60), `detail` (sampai 120), `options` (1 sampai 3 label, masing-masing 1 sampai 24, tidak boleh kembar), `timeout_seconds` (5 sampai 3600, bawaan 300) | Pertanyaan dengan tombol, menunggu klik. `structuredContent`: `{"result":"answered","answer":"<label>","index":1}`, `{"result":"timeout"}`, atau `{"result":"dismissed"}`. Satu pertanyaan terbuka per proses. |
| `timer` | `seconds` (10 sampai 36000), `label` (sampai 40) | Timer hitung mundur Tepi dengan labelnya. Ditolak kalau timer lain sedang jalan, jadi timer pengguna tidak pernah tertimpa. Paling banyak 5 per proses. |
| `remind` | `text` (1 sampai 80), dan salah satu dari `time` (`HH:MM`, waktu itu berikutnya, atau `YYYY-MM-DDTHH:MM`, waktu lokal) atau `in_minutes` (1 sampai 10080) | Pengingat sekali, sama seperti "ingetin ... 30 menit lagi". Paling lambat 7 hari lagi. Tetap ada setelah agen selesai. Paling banyak 5 per proses dan 10 pengingat MCP yang menunggu di Tepi. |

`dismissed` berarti pertanyaannya hilang tanpa jawaban: dibatalkan, **Server MCP** atau **Aktivitas dari skrip** dimatikan, atau dihapus dari tempat lain.

Pembatalan: `notifications/cancelled` dengan `requestId` sebuah `ask` menghapus pertanyaannya dari island, dan request itu tidak dijawab.

### Galat

| Kode | Arti |
|---|---|
| `-32700` | Bukan JSON. |
| `-32600` | Bukan request JSON-RPC 2.0 yang sah: `jsonrpc` bukan `"2.0"`, `id` `null` atau pecahan, `id` yang masih berjalan dipakai lagi, batch di luar `2025-03-26`, atau pesan lebih dari 256 KB. |
| `-32601` | Metode tidak dikenal. |
| `-32602` | Alat tidak dikenal, `arguments` bukan objek, `_meta` tidak lengkap, atau `cursor` di `tools/list`. |
| `-32022` | Versi protokol di `_meta` tidak didukung. |

Kesalahan yang bisa diperbaiki model, seperti argumen salah, fitur mati, Tepi tidak jalan, atau batas tercapai, dijawab sebagai hasil alat dengan `isError: true`.

### `POST /mcp`

Jalur internal antara `Tepi.exe --mcp` dan Tepi, bukan untuk plugin. Aturan HTTP, token, dan batas badan 16 KB sama dengan `/activity`. Badannya berisi `op` (`notify`, `progress`, `ask`, `end`, `clear`, `timer`, `remind`), `session` (4 karakter heksadesimal, dibuat acak per proses), dan argumen alatnya. Tepi memeriksa ulang semua argumen. Id aktivitas di island menjadi `mcp<session>.<id>` untuk `progress` dan `mcp<session>-<nomor>` untuk `ask`. Saat **Server MCP** mati, jawabannya `{"ok":false,"error":"off"}`.

## Hook Claude Code: pertanyaan dan rencana

Untuk `tool_name` `AskUserQuestion` dan `ExitPlanMode`, Tepi menahan `PreToolUse` (dan `PermissionRequest`) sampai dijawab, paling lama `agent.wait` detik. Alat lain di `PreToolUse` dijawab kosong saat itu juga. Jawabannya:

- Pertanyaan, `PreToolUse`: `{"hookSpecificOutput":{"hookEventName":"PreToolUse","permissionDecision":"allow","updatedInput":{...tool_input asli...,"answers":{"<teks pertanyaan>":"<label>"}}}}`
- Pertanyaan, `PermissionRequest`: `{"hookSpecificOutput":{"hookEventName":"PermissionRequest","decision":{"behavior":"allow","updatedInput":{...}}}}`
- Rencana disetujui: `allow` dengan `updatedInput` = `tool_input` asli. Lanjut rencanakan: `deny` dengan `permissionDecisionReason` (atau `message`) berisi masukan.
- Tidak dijawab, **Jawab di terminal**, atau izinkan tanpa jawaban: badan kosong, Claude Code memakai prompt terminalnya. Jawaban kosong tidak pernah dikirim.
- Pilihan ganda: label digabung `, `. Aturan ini ada di satu fungsi (`AgentAsk.Joined`).
- Kalau `PreToolUse` sudah dijawab atau dikembalikan ke terminal, `PermissionRequest` untuk permintaan yang sama (dicocokkan tanpa `answers`, 10 menit) langsung mendapat jawaban yang sama tanpa kartu baru.

## Tautan HP: protokol 2

Isi `s` di `/phone/events` membawa `"pv":2`. Tiap item `approvals` punya `kind`: `permission`, `question`, atau `plan`.

- `question`: `questions` = `[{question, header, multiSelect, options:[{label, description}]}]`. Untuk HP lama, `truncated` dan `cut` bernilai `true` dan `detail` berisi ringkasan, jadi HP lama hanya bisa **Tolak**.
- `plan`: `plan` (paling banyak 6 KB) dan `planCut`.

`/phone/decide` menerima, selain `{id, decision}` lama:

- `{id, answers:{"<teks pertanyaan>":"<jawaban>"}}`: semua pertanyaan harus terjawab, kalau tidak diabaikan.
- `{id, approve:true}` atau `{id, approve:false, feedback}`: rencana. Setuju hanya untuk rencana yang tampil utuh di HP.
- `{id, terminal:true}`: kembali ke prompt terminal.
- `{id, decision:"allow"}` dari HP lama untuk `question` dikembalikan ke terminal, bukan dikirim kosong.

## Tautan HP: protokol 3

Isi `s` di `/phone/events` membawa `"pv":3`. Semua tambahan opsional: HP lama mengabaikannya, laptop lama tidak mengirimnya, dan HP memakai fitur protokol 3 hanya kalau `pv` ≥ 3.

| Tempat | Kunci | Isi |
|---|---|---|
| item `approvals` | `similar` | Teks yang dicakup **Izinkan sejenis 10 menit**, misalnya `Bash: git status …`. Hanya ada kalau ditawarkan (bukan pertanyaan, rencana, permintaan berisiko, atau terpotong, dan permintaannya punya pola). |
| item `sessions` | `similar` | `[{label, until}]`: aturan sejenis yang masih berlaku; `until` waktu habis dalam milidetik Unix. |
| `s` | `finished` | `[{id, agent, project, summary, secs, failed, at, hold, until}]`, terbaru dulu, paling banyak 4, paling lama 15 menit. `summary` paling banyak 300 karakter; `secs` lama giliran; `at` milidetik Unix saat selesai (HP memakainya supaya setiap giliran dikabarkan sekali); `hold` `true` selama hook `Stop` menunggu balasan, sampai `until` (milidetik Unix, `0` kalau tidak menunggu). Giliran di bawah 20 detik tidak masuk, kecuali lanjutan dari balasan HP. |
| balasan `/phone/events` | `c` | `{id, text}`: clipboard laptop yang dikirim lewat **Kirim clipboard ke HP**. Ada 2 menit setelah diminta. `id` 12 karakter heksadesimal acak; HP menyalin setiap `id` sekali. `text` paling banyak 64 KB UTF-8. |

`/phone/decide` menerima juga:

- `{id, decision:"allow", similar:true}` (bisa bersama `seen:"all"`): izinkan, lalu izinkan otomatis yang sejenis selama 10 menit di sesi itu. Laptop lama mengabaikan `similar` dan mengizinkan sekali. Aturan potong sama dengan **Izinkan** biasa.
- `{done:<id finished>, reply:"<teks>"}`: balasan untuk giliran yang `hold`. Laptop membersihkannya, memotongnya ke 4.000 karakter, lalu menjawab hook `Stop` dengan `{"decision":"block","reason":"<teks>"}`. Balasan kosong, atau untuk giliran yang tidak menunggu, diabaikan.
- `{done:<id finished>, dismiss:true}`: hook `Stop` dijawab kosong (berhenti biasa) dan giliran itu hilang dari `finished`.

`/phone/push` menerima juga `{clip:{text, from}}`: teks ke clipboard laptop, lalu toast. `from` `clip` (tombol kirim clipboard) atau `share` (menu Bagikan di HP). Paling banyak 65.536 karakter; tautan tidak pernah dibuka. Diabaikan kalau `phone.clip` mati.

### Hook `Stop` Claude Code

Hanya kalau `agent.reply` nyala. `POST /hook` dengan `hook_event_name` `Stop` ditahan di Tepi sampai HP membalas, HP menekan **Selesai saja**, `agent.reply.wait` habis, atau `curl` memutus sambungan. Keputusan menahan dibuat saat itu juga di UI: tidak ditahan kalau HP tidak tersambung, giliran di bawah 20 detik, atau `stop_hook_active` `true` tanpa balasan HP sebelumnya; jawabannya langsung kosong. Jawaban:

- Ada balasan: `{"decision":"block","reason":"<balasan>"}`.
- Selain itu: badan kosong.

Hook yang dipasang mulai versi ini: `curl -s -m 630 ... ; exit 0` dengan `timeout` 640. Hook lama (`-m 3`, `timeout` 5) tetap bekerja, hanya tidak bisa menunggu balasan; hubungkan lagi Claude Code untuk memakainya.

## Tautan HP: protokol 4 (antrean perintah)

Isi `s` membawa `"pv":4`. Format kabelnya sama persis dengan agent-bridge (`docs/protocol.md` di sana), jadi satu aplikasi HP bekerja untuk keduanya. HP di protokol 3 mengabaikan kunci baru ini.

| Tempat | Kunci | Isi |
|---|---|---|
| `s` | `queueOn` | `true` kalau setelan laptop **Antrean perintah dari HP** (`agent.queue`) nyala. |
| item `sessions` | `id` | Pegangan int positif untuk sesi itu, tetap selama sesi, unik per jalannya Tepi. Bukan `session_id` agen. |
| item `sessions` | `agent` | `Claude`, `Codex`, `Gemini`, … |
| item `sessions` | `commands` | `true` kalau sesi bisa menerima perintah: hanya Claude Code (lewat hook `Stop`). |
| item `sessions` | `queue` | `[{id, text, at}]`, terlama dulu; `at` milidetik Unix saat masuk antrean. |

`/phone/decide` menerima juga:

- `{queue:{session:<sessions[].id>, text:"<teks>"}}`: teks dibersihkan seperti balasan (spasi tepi, karakter tersembunyi), dipotong ke 4.000 karakter; teks kosong diabaikan. Diabaikan juga kalau `queueOn` mati, sesinya tidak dikenal atau sudah berakhir, atau `commands` `false`.
  - Sesi sedang ditahan di `Stop` menunggu HP (ada item `finished` dengan `hold:true` untuk sesi itu): langsung dikirim, sama seperti `{done, reply}`, dan kartunya hilang.
  - Selain itu masuk `queue` sesi itu: paling banyak 5 (lebihnya dibuang), tiap item hilang 30 menit setelah `at`. Hanya di memori: hilang kalau Tepi dimulai ulang, dan dihapus saat `SessionEnd`.
- `{queue_cancel:<queue[].id>}`: hapus item itu (sesi mana pun). Id tak dikenal: tidak ada apa-apa.

Di `Stop` berikutnya sesi itu, laptop mengambil item tertua yang masih berlaku dan langsung menjawab hook dengan `{"decision":"block","reason":"<teks>"}`: tanpa menahan, tetap jalan walau `agent.reply` mati, dan juga saat `stop_hook_active` `true` (tiap item perintah eksplisit). Antrean kosong menjawab seperti biasa (ditahan kalau `agent.reply` menahan, selain itu kosong), jadi tidak pernah berputar. Sesi kembali `working` dengan aktivitas `Perintah dari HP`; item berikutnya menunggu `Stop` sesudahnya. `StopFailure` dan agen lain tidak pernah mengambil antrean. Tidak ada yang pernah diketik ke terminal.

HP sebaiknya meminta sidik jari atau kunci layar sebelum mengirim `queue` (Tepi Android begitu); `queue_cancel` tidak perlu. Setiap jawaban decide tetap `{"ok":true}` walau diabaikan; baca state berikutnya untuk hasilnya.

## Paket tema

Satu folder per paket di `%APPDATA%\Tepi\themes\<nama>\`. Folder hanya terdaftar kalau berisi `theme.ini`. Rincian setiap berkas dan contoh ada di [Paket tema](paket-tema.md); ringkasnya:

| Berkas | Isi |
|---|---|
| `theme.ini` | Baris `kunci=nilai`. Warna `#RRGGBB` atau `#AARRGGBB` untuk `bg`, `text`, `sub`, `faint`, `fill`, `fillHover`, `line`, `accent`, `onAccent`, `progress`, `positive`, `negative`, dan versi `card.` dari kunci yang sama. Pilihan: `anim.fps` (1 sampai 30, bawaan 12), `anim.seconds` (1 sampai 20, bawaan 3), `anim.idle` (0 sampai 3600, bawaan 0), `effects` (`water`), `knob.height` (8 sampai 48, bawaan 15), `knob.anchor` dan `knob.x` (0 sampai 1), `eyes` (`0` atau `1`). Nilai di luar rentang dipotong ke batasnya. |
| `emblem*.png`, `corner*.png` | Lambang dan maskot. `nama@N.png` berisi N frame berjajar ke samping. |
| `knob.png` | Pegangan bar progres. |
| `greetings.txt` | Satu sapaan per baris, dengan judul `[pagi]`, `[siang]`, `[sore]`, `[malam]`. |
| `voice\` | `.wav`, langsung atau di subfolder `pagi`, `siang`, `sore`, `malam`. |

Gambar lebih dari 8 MB atau 8 juta piksel dilewati. Paket hanya dibaca dari folder itu; tidak ada kode di dalamnya.

## Ekspor pengaturan

**Pengaturan › Umum › Cadangan dan setel ulang › Ekspor pengaturan** menulis berkas teks UTF-8 tanpa BOM, baris diakhiri CRLF:

```
# Tepi 2.6.6
activity.on=1
lang=id
theme=gelap
```

- Baris pertama `# Tepi <versi>`, lalu `kunci=nilai` urut abjad. Nilai boolean ditulis `1` atau `0`.
- Hanya kunci preferensi yang ikut. Token, port, pasangan HP, distro WSL, sesi integrasi, key dan alamat server AI, lokasi folder simpanan, dan daftar banner yang dimatikan tidak pernah ikut.
- `dockbar.pins`, `dockbar.groups`, `dockbar.trayicons`, dan `start.pins` memuat lokasi aplikasi. Foldernya, dan folder berkas suara pengingat, ditulis menurut perannya (`%USERPROFILE%`, `%APPDATA%`, `%LOCALAPPDATA%`, `%PROGRAMDATA%`, `%PROGRAMFILES%`, `%PROGRAMFILES(X86)%`, atau `%WINDIR%`), jadi folder pengguna Windows tidak ikut. Saat impor, yang diterima hanya aplikasi Store dan berkas yang ada di PC itu; pintasan (`.lnk`) yang tempatnya berbeda dicari dengan nama yang sama di menu Start. Jalur jaringan ditolak, dan kunci yang isinya habis dilewati.
- Saat impor: berkas paling besar 64 KB; baris kosong dan baris berawalan `#` dilewati; spasi di tepi kunci dan nilai dibuang; kunci yang tidak dikenal dilewati; nilai lebih dari 2.000 karakter dilewati (16.000 untuk keempat kunci di atas); karakter kendali di nilai dibuang. Tepi dibuka ulang sesudahnya.

Daftar kunci dan artinya ada di [Pengaturan](pengaturan.md#pengaturan-lanjutan).
