# 93. Memancing di dermaga Arlo: proyek 1 selesai, dari lempar kail sampai buku jurnal

Tanggal: 2026-12-03

## Tujuan

Menutup proyek 1 fitur memancing (inti memancing) yang dirancang di entri 92. Langkah ini menjalankan seluruh tes,
mengecek fitur langsung di game, lalu mencatat hasilnya.

## Yang dikerjakan

- Post-game dibuka dari layar judul lewat *Back to Bellwood* untuk save yang sudah tamat, tanpa cerita dan dengan
  semua jalan terbuka.
- Ikan yang menggigit ditentukan oleh umpan, fase hari, dan hujan. Ada enam belas ikan yang digambar dengan kode,
  lengkap dengan ukuran, morph warna, dan sketsa pensil untuk yang belum tertangkap.
- Alur memancing di ujung dermaga Arlo: melempar (ditahan lebih lama, lebih jauh), menunggu pelampung tenggelam,
  menyambut gigitan, lalu menarik ikan. Kalau dibiarkan 30 detik, Satria tertidur dan joran menangkap ikan biasa
  sendiri.
- Arlo mengobrol tentang malam itu sambil menemani memancing.
- Kotak pancing Arlo untuk memilih joran, umpan, dan pelampung.
- Tampilan memancing memenuhi layar dengan air yang hidup, langit dengan enam cahaya, dan pesisir. Dermaga larut
  pelan ke tampilan memancing tanpa layar krem.
- Ikan baru menggantung tag kertas kecil, sedangkan tangkapan lain hanya naik sebagai satu baris teks.
- Jurnal Satria jadi buku yang dibuka dengan J, berisi catatan malam dan semua ikan.

## Masalah dan solusinya

- **Teks kotak pancing tidak muat dalam Bahasa Indonesia.** Saat dicek langsung, "Pelampung" terpotong sehingga
  huruf "g"-nya turun ke baris berikutnya dan terlihat seperti angka "9". Petunjuk tombolnya juga keluar dari kartu.
  Label baris dilebarkan, kartu sedikit diperlebar, dan petunjuknya diberi dua baris. Ada tes baru
  (`EveryWordFitsTheBoxInBothLanguages`) yang memastikan setiap teks muat di kotaknya dalam kedua bahasa. Tes itu
  gagal sebelum perbaikan dan lulus sesudahnya.

## Tangkapan layar

![Menunggu gigitan saat senja di post-game](img/93/memancing-senja.png)

![Ikan biasa yang sudah pernah tertangkap hanya naik sebagai satu baris, malam hari](img/93/tangkapan-malam.png)

![Ikan langka dengan tag kertasnya](img/93/ikan-langka.png)

![Kotak pancing Arlo setelah teksnya diperbaiki](img/93/kotak-pancing.png)

![Memancing di tengah cerita, pagi Night 4 yang gerimis](img/93/malam-4-hujan.png)

![Buku jurnal, bagian Ikan Bellwood](img/93/buku-ikan.png)

![Buku jurnal, halaman Night 3](img/93/buku-malam.png)

## Cara dicek

- Seluruh tes PlayMode lulus, 56 dari 56, termasuk tes semua malam, playthrough, dan tes kotak pancing yang
  baru.
- Dicek langsung lewat tes sementara yang menyimpan tangkapan layar dan tidak di-commit:
  - memancing di post-game pada pagi, siang, senja, dan malam;
  - satu ikan langka;
  - kotak pancing;
  - memancing di pagi Night 4 yang gerimis. Di sini fase dan save tetap sama sesudah memancing.
- Save lama: kunci save, penanda tamat, serta nama perusahaan dan produk tidak berubah di branch ini. Jadi save
  yang tamat di `main` tetap menawarkan *Back to Bellwood*, dan jalurnya sudah dites di `PostGameTest`.
- Tempat buku boleh dan tidak boleh dibuka sudah dites di `BookTest`.

## Commit

- `fix(fishing): the tackle box's words fit its card in Indonesian`
- `docs(devlog): jetty fishing's first project is done`

## Langkah berikutnya

Mengganti cara menarik ikan dengan bar tangkap vertikal, panel wajah Satria, ikan yang hidup, serta Satria dan Arlo
yang ikut bereaksi. Desainnya sudah disetujui
(`docs/superpowers/specs/2026-12-03-fishing-reel-bar-design.md`) dan rencananya ada di
`docs/superpowers/plans/2026-12-03-fishing-reel-bar.md`.
