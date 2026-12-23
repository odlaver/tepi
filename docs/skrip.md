# Skrip

[← Kembali ke README](../README.md)

```
Tepi.exe --notify "Backup selesai" "12 berkas"
Tepi.exe --notify "Build" --progress 40 --id build
Tepi.exe --run "npm run build"
```

Yang pertama memunculkan toast. Yang kedua menampilkan bilah progres dengan nama `build`. Kirim angka baru dengan `--id` yang sama untuk memperbaruinya, dan `100` untuk menutupnya. Bilah yang tidak diperbarui selama 2 menit hilang sendiri. `Tepi.exe` tidak ada di PATH, jadi tulis lokasi lengkapnya, misalnya `C:\Tepi\Tepi.exe`. Toast dan bilahnya hanya tampil kalau Tepi sedang berjalan.

`--run` menjalankan perintah di terminal itu sendiri lewat `cmd /c`, outputnya tetap di terminal. Selama berjalan, island menampilkan perintah dan lamanya; setelah selesai, island bilang berapa lama atau kode galatnya. Island hanya menerima kabar mulai dan selesai, tidak pernah menjalankan apa pun yang dikirim ke server hook. Di PowerShell dan cmd, Windows tidak menunggu program jendela seperti Tepi, jadi pakai `start /wait Tepi.exe --run "..."` di cmd atau `Start-Process -Wait -NoNewWindow Tepi.exe '--run','...'` di PowerShell kalau perintah berikutnya harus menunggu.

Perintah ini memakai server hook dan token yang sama dengan agen, jadi hanya program di komputer ini yang bisa memakainya.

## Aktivitas, butir, dan MCP

Tepi 2.6.5 menambah tiga perintah. Ketiganya mati sampai dinyalakan di Pengaturan › Agen coding › Skrip dan MCP.

```
Tepi.exe --activity build --title "Build" --progress 40 --icon build
Tepi.exe --activity ci --title "CI gagal" --button "Buka log" --button "Tutup" --wait
Tepi.exe --item ci --text "CI hijau" --icon check --where bar
Tepi.exe --mcp
```

- `--activity` memasang aktivitas yang menetap di island: judul, progres atau lama berjalan, ikon, masa berlaku, dan sampai tiga tombol. Dengan `--wait`, perintah menunggu sampai tombol ditekan, lalu mencetak labelnya dan keluar dengan kode 11, 12, atau 13. Tepi tidak menjalankan apa pun saat tombol ditekan. Nyalakan **Aktivitas dari skrip**.
- `--item` menaruh teks pendek dan ikon di bar atas atau Dock, dan hilang sendiri setelah masa berlakunya. Nyalakan **Butir dari skrip**.
- `--mcp` menjalankan server MCP lewat stdio untuk agen coding yang mendukung MCP. Nyalakan **Server MCP**; tombol **Salin konfigurasi** menyalin isi konfigurasi untuk agen.

Isi request, batas, dan kode keluar ada di [Protokol](protokol.md). Contoh siap pakai (bungkus build, GitHub Actions, ffmpeg, yt-dlp) ada di [Contoh skrip](contoh-skrip.md).
