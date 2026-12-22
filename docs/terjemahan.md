# Terjemahan

[← Kembali ke README](../README.md)

Teks Tepi ditulis dalam bahasa Indonesia, dan bahasa Inggris sudah ada di dalam exe. Bahasa lain dibaca dari berkas teks biasa di folder data Tepi. Berkas itu hanya berisi teks: tidak ada kode, tidak ada perintah, tidak ada rujukan ke berkas lain.

## Letak berkas

```
%APPDATA%\Tepi\lang\<kode>.txt
```

`<kode>` adalah kode bahasa dua atau tiga huruf kecil, boleh diikuti tanda hubung dan 2 sampai 8 huruf atau angka: `es.txt`, `ms.txt`, `pt-br.txt`, `zh-cn.txt`. `id` dan `en` tidak dipakai karena keduanya sudah ada di exe. Berkas dengan nama lain, misalnya `templat.txt`, tidak muncul di daftar bahasa.

Daftar bahasa di **Pengaturan › Umum › Bahasa** berisi Indonesia, English, lalu setiap berkas di folder `lang`. Folder dibaca saat halaman Umum dibuka, bukan saat Tepi mulai. Berkas bahasa baru dibaca kalau bahasanya dipilih; dengan Indonesia atau English tidak ada berkas yang dibaca.

## Format

UTF-8, dengan atau tanpa BOM, baris CRLF atau LF.

```
# Komentar diawali #
name = "Español"
translator = "Nama penerjemah"
fallback = "en"

id = "Pengaturan…"
en = "Settings…"
tr = "Configuración…"

id = "Perbarui ke Tepi {0}"
en = "Update to Tepi {0}"
tr = "Actualizar a Tepi {0}"
```

- Setiap baris berbentuk `kunci = "nilai"`. Spasi di sekitar `=` boleh ada atau tidak. Nilai selalu diapit tanda kutip ganda, termasuk nilai kosong `""`.
- Tanda kutip di dalam nilai tidak perlu di-escape: nilai adalah semua teks di antara kutip pertama dan kutip terakhir di baris itu. `\"` juga diterima.
- Escape yang dikenal hanya `\n` (baris baru), `\r`, `\t` (tab), `\\` (garis miring terbalik), dan `\"`. Garis miring terbalik lain membuat baris itu ditolak.
- Baris kosong dan baris yang diawali `#` dilewati.

Kepala berkas, sebelum `id` pertama:

| Kunci | Isi |
|---|---|
| `name` | Nama bahasa di daftar Pengaturan, paling banyak 40 karakter. Kosong: kode berkasnya |
| `translator` | Nama penerjemah, boleh kosong |
| `fallback` | `en` (bawaan): teks yang belum diterjemahkan tampil dalam bahasa Inggris. `id`: tampil dalam bahasa Indonesia |

Setiap entri terdiri atas `id` (teks Indonesia persis seperti di Tepi), `en` (acuan bahasa Inggris, tidak dibaca Tepi, boleh dihapus), lalu `tr` (terjemahan).

## Aturan saat dimuat

- `tr` kosong berarti belum diterjemahkan, dan teksnya memakai bahasa cadangan.
- Placeholder `{0}`, `{1}`, `{0:N2}`, dan seterusnya di `tr` harus sama persis dengan yang ada di `id`. Urutannya boleh berbeda, satu placeholder boleh dipakai lebih dari sekali, tapi tidak boleh ada yang hilang, bertambah, atau berubah format. Entri yang tidak cocok ditolak dan memakai bahasa cadangan, jadi terjemahan yang salah tidak pernah membuat Tepi error. Kurung kurawal biasa ditulis `{{` dan `}}`.
- Baris yang rusak (tanpa tanda kutip, escape tidak dikenal, kunci tidak dikenal, `tr` tanpa `id`) dilewati bersama entrinya. Baris lain tetap dimuat.
- `id` yang muncul dua kali: yang pertama dipakai.
- Batas: berkas paling besar 2 MB, paling banyak 10.000 entri, dan satu teks paling panjang 4.000 karakter. Berkas yang lebih besar tidak dimuat sama sekali. Berkas yang bukan UTF-8 yang sah juga tidak dimuat.
- Berkas yang tidak ada, tidak bisa dibaca, atau tidak punya satu entri pun membuat Tepi memakai bahasa Inggris.

## Membuat terjemahan

1. Buka **Pengaturan › Umum › Cadangan dan setel ulang**, lalu klik **Buat berkas terjemahan** di baris **Bahasa lain**. Tepi menulis `templat.txt` ke folder `lang` dan membuka foldernya. Templat berisi setiap teks yang sudah punya pasangan bahasa Inggris, dengan `tr` kosong.
2. Salin `templat.txt` menjadi `<kode>.txt`, misalnya `es.txt`.
3. Isi `name`, `translator`, dan setiap `tr`. Biarkan `id` apa adanya; satu huruf yang berubah membuat entri itu tidak pernah dipakai.
4. Simpan sebagai UTF-8.

Templat dibuat dari daftar pasangan bahasa Inggris, jadi beberapa teks tidak ikut:

- teks yang tampil dalam bahasa Indonesia juga di mode English, karena belum punya pasangan Inggris (sekitar 16 teks pendek, kebanyakan kata yang sama di kedua bahasa, seperti "Timer" atau "CPU");
- nama menu bar atas (Berkas, Tampilan, Jendela, Bantuan) dan beberapa label yang ditulis langsung di kode tanpa lewat penerjemah;
- teks dari layanan luar, misalnya judul lagu, notifikasi, dan jawaban AI.

Format tanggal dan angka mengikuti bahasa cadangan: Inggris kalau `fallback = "en"`, Indonesia kalau `fallback = "id"`.

## Menguji

1. Pilih bahasanya di **Pengaturan › Umum › Bahasa**. Teks berganti tanpa membuka ulang Tepi.
2. Baris **Bahasa lain** menampilkan jumlah teks yang dimuat, jumlah baris rusak, dan jumlah placeholder yang salah.
3. Detailnya ada di `%APPDATA%\Tepi\tepi.log`, satu baris per pemuatan: `lang es: 2480 entries, 2 bad lines, 1 placeholder mismatches`.
4. Setelah berkas diubah, pilih bahasa lain lalu pilih lagi bahasanya untuk memuat ulang.

Untuk melihat teks mana yang belum diterjemahkan, isi sementara setiap `tr` dengan teks berkurung, misalnya `[Settings…]`. Teks tanpa kurung di layar adalah teks yang belum masuk berkas.

## Mengirim terjemahan

Lampirkan berkasnya di issue baru di [github.com/odlaver/tepi](https://github.com/odlaver/tepi/issues). Sertakan nama bahasa dan versi Tepi yang dipakai saat menerjemahkan. Bahasa Indonesia dan Inggris dipegang pemilik proyek; terjemahan lain dirawat penerjemahnya.

Saat Tepi diperbarui, teks baru bisa muncul dan teks lama bisa berubah. Buat templat baru dari versi terbaru dan bandingkan `id`-nya dengan berkas lama; entri yang `id`-nya sudah tidak ada di Tepi dibiarkan saja, tidak mengganggu.
