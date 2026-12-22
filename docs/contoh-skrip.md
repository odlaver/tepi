# Contoh skrip

[← Kembali ke README](../README.md)

Plugin Tepi adalah skrip atau program biasa yang berjalan di prosesnya sendiri dan bicara ke Tepi lewat [protokol](protokol.md). Tepi tidak memuat kode orang lain dan tidak pernah menjalankan perintah dari skrip. Tombol di island hanya mengembalikan label yang dipilih, lalu skripnya sendiri yang memutuskan langkah berikutnya.

Keempat contoh di bawah butuh **Pengaturan › Agen coding › Skrip dan MCP › Aktivitas dari skrip** menyala. Simpan sebagai berkas `.ps1` dan jalankan dari PowerShell. Kalau Tepi tidak sedang jalan, perintah utamanya tetap berjalan seperti biasa, hanya tanpa island.

Semua contoh memakai dua baris pembuka yang sama:

```powershell
$exe = (Get-Process Tepi -ErrorAction SilentlyContinue | Select-Object -First 1).Path
function Tepi { $k = $global:LASTEXITCODE; if ($exe) { & $exe @args | Out-Null }; $global:LASTEXITCODE = $k }
```

Baris pertama mengambil lokasi `Tepi.exe` yang sedang jalan. Fungsi `Tepi` menunggu `Tepi.exe` selesai (`| Out-Null` membuat PowerShell menunggu program berjendela), sehingga pembaruan tiba berurutan, dan mengembalikan `$LASTEXITCODE` supaya kode keluar perintah utama tidak tertimpa.

Setiap panggilan `Tepi.exe` adalah satu proses baru, sekitar 150 ms. Karena itu contoh progres di bawah mengirim pembaruan paling sering sekali per detik.

## Bungkus perintah build

`bangun.ps1`: aktivitas sibuk selama perintah berjalan, lalu toast **selesai** atau **gagal** dengan lamanya.

```powershell
# Pakai: .\bangun.ps1 npm run build
$exe = (Get-Process Tepi -ErrorAction SilentlyContinue | Select-Object -First 1).Path
function Tepi { $k = $global:LASTEXITCODE; if ($exe) { & $exe @args | Out-Null }; $global:LASTEXITCODE = $k }

$id = "bangun-$PID"
Tepi --activity $id --title ($args -join ' ') --busy --icon build --ttl 3600
$mulai = Get-Date
& $args[0] @($args | Select-Object -Skip 1)
$kode = $LASTEXITCODE
$lama = ((Get-Date) - $mulai).ToString('m\:ss')
if ($kode -eq 0) { Tepi --activity $id --done --detail "selesai dalam $lama" }
else { Tepi --activity $id --fail --detail "kode $kode setelah $lama" }
exit $kode
```

Versi cmd, `bangun.cmd`. Di berkas `.cmd`, cmd menunggu `Tepi.exe` selesai dengan sendirinya. Ganti baris `set` dengan lokasi `Tepi.exe`, dan tulis perintahnya tanpa tanda kutip.

```bat
@echo off
rem Pakai: bangun.cmd npm run build
set "TEPI=C:\Alat\Tepi.exe"
set "ID=bangun-%RANDOM%"
"%TEPI%" --activity %ID% --title "%*" --busy --icon build --ttl 3600
call %*
set KODE=%ERRORLEVEL%
if %KODE%==0 ("%TEPI%" --activity %ID% --done) else ("%TEPI%" --activity %ID% --fail --detail "kode %KODE%")
exit /b %KODE%
```

## Pantau GitHub Actions

`ci.ps1`: menunggu run GitHub Actions lewat `gh run watch`. Kalau lulus, toast **lulus**. Kalau gagal, island bertanya dengan dua tombol, dan **Buka log** membuka halaman run di browser.

```powershell
# Pakai: .\ci.ps1 [nomor-run]   tanpa nomor: run terbaru di repo ini
$exe = (Get-Process Tepi -ErrorAction SilentlyContinue | Select-Object -First 1).Path
function Tepi { $k = $global:LASTEXITCODE; if ($exe) { & $exe @args | Out-Null }; $global:LASTEXITCODE = $k }

$run = if ($args[0]) { $args[0] } else { gh run list --limit 1 --json databaseId --jq '.[0].databaseId' }
$nama = gh run view $run --json workflowName --jq .workflowName
$id = "ci-$run"
Tepi --activity $id --title $nama --detail 'GitHub Actions' --busy --icon cloud --ttl 7200
gh run watch $run --exit-status | Out-Null
if ($LASTEXITCODE -eq 0) { Tepi --activity $id --done --detail 'lulus'; exit 0 }
if ($exe) {
    $pilih = (& $exe --activity $id --title "$nama gagal" --icon warning --button 'Buka log' --button 'Tutup' --ttl 900 --wait | Out-String).Trim()
    if ($pilih -eq 'Buka log') { gh run view $run --web }
}
exit 1
```

`--wait` menahan skrip sampai salah satu tombol ditekan atau aktivitasnya habis waktu (15 menit di contoh ini). Label tombol keluar di stdout. PowerShell hanya menunggu program berjendela seperti `Tepi.exe` kalau keluarannya dialirkan ke perintah lain, karena itu `| Out-String`; menangkap langsung dengan `$pilih = & $exe ...` tidak menunggu. Cara lain: `| Out-Null`, lalu baca `$LASTEXITCODE`, yaitu 11 untuk tombol pertama dan 12 untuk tombol kedua.

## Render ffmpeg

`render.ps1`: progres render dari `-progress pipe:1`, dibandingkan dengan durasi berkas masukan dari `ffprobe`.

```powershell
# Pakai: .\render.ps1 masuk.mov keluar.mp4 [opsi ffmpeg lain]
$exe = (Get-Process Tepi -ErrorAction SilentlyContinue | Select-Object -First 1).Path
function Tepi { $k = $global:LASTEXITCODE; if ($exe) { & $exe @args | Out-Null }; $global:LASTEXITCODE = $k }

$masuk, $keluar = $args[0], $args[1]
$opsi = @($args | Select-Object -Skip 2)
$durasi = [double](ffprobe -v error -show_entries format=duration -of csv=p=0 $masuk)
$id = "ffmpeg-$PID"
Tepi --activity $id --title (Split-Path $keluar -Leaf) --detail 'ffmpeg' --progress 0 --icon video --ttl 120
$jam = [Diagnostics.Stopwatch]::StartNew()
ffmpeg -hide_banner -loglevel error -nostats -y -i $masuk @opsi -progress pipe:1 $keluar | ForEach-Object {
    if ($_ -match '^out_time_us=(\d+)$' -and $durasi -gt 0 -and $jam.ElapsedMilliseconds -ge 1000) {
        $jam.Restart()
        Tepi --activity $id --progress ([math]::Min(100, [math]::Floor([double]$Matches[1] / 1e4 / $durasi))) --ttl 120
    }
}
if ($LASTEXITCODE -eq 0) { Tepi --activity $id --done --detail 'render selesai' }
else { Tepi --activity $id --fail --detail "ffmpeg kode $LASTEXITCODE" }
```

Setiap pembaruan memperpanjang `--ttl 120`. Kalau ffmpeg macet atau skripnya dihentikan, aktivitasnya hilang sendiri dua menit kemudian.

## Unduh dengan yt-dlp

`unduh.ps1`: persen dan judul dari `--progress-template`. Baris lain dari yt-dlp tetap tampil di terminal.

```powershell
# Pakai: .\unduh.ps1 <url> [opsi yt-dlp lain]
$exe = (Get-Process Tepi -ErrorAction SilentlyContinue | Select-Object -First 1).Path
function Tepi { $k = $global:LASTEXITCODE; if ($exe) { & $exe @args | Out-Null }; $global:LASTEXITCODE = $k }

$id = "ytdlp-$PID"
Tepi --activity $id --title 'yt-dlp' --progress 0 --icon download --ttl 300
$jam = [Diagnostics.Stopwatch]::StartNew()
yt-dlp --newline --progress-template 'download:[tepi] %(progress._percent_str)s %(info.title)s' @args | ForEach-Object {
    if ($_ -match '\[tepi\]\s*([\d.]+)%\s*(.*)$') {
        if ($jam.ElapsedMilliseconds -ge 1000) {
            $jam.Restart()
            $judul = if ($Matches[2]) { $Matches[2] } else { 'yt-dlp' }
            Tepi --activity $id --title $judul --progress ([int][double]$Matches[1]) --ttl 300
        }
    }
    else { $_ }
}
if ($LASTEXITCODE -eq 0) { Tepi --activity $id --done --detail 'unduhan selesai' }
else { Tepi --activity $id --fail --detail "yt-dlp kode $LASTEXITCODE" }
```

## Agent lewat MCP

Agent coding yang mendukung MCP tidak perlu skrip: daftarkan `Tepi.exe --mcp` sebagai server MCP di pengaturan agent itu, dengan isi dari tombol **Salin konfigurasi** di **Pengaturan › Agen coding › Skrip dan MCP** (nyalakan **Server MCP** dulu). Agent lalu bisa memanggil `progress` selama build, `ask` untuk keputusan singkat saat pengguna jauh dari terminal, dan `notify` saat selesai. Rinciannya di [Protokol](protokol.md#--mcp).

## Butir di bar atas

Butir kecil di bar atas atau Dock butuh **Pengaturan › Agen coding › Skrip dan MCP › Butir dari skrip** menyala. Contoh: sisa baterai mouse dari skrip lain, diperbarui setiap 5 menit lewat Task Scheduler, dengan masa berlaku sedikit lebih lama dari jedanya supaya butirnya hilang sendiri kalau skripnya berhenti.

```powershell
& $exe --item mouse --text "Mouse $persen%" --icon bell --where bar --ttl 360 | Out-Null
```
