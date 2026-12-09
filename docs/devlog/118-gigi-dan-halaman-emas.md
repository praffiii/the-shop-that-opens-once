# 118. Gigi di tiang dermaga dan halaman emas Si Gigi Batu

Tanggal: 2026-12-09

## Tujuan

Potongan keempat dan terakhir dari Si Gigi Batu. Setelah bertemu dia, pemain mendapat dua jejak: halaman emas di
bagian Legenda jurnal, dan gigi yang tertancap di tiang ujung dermaga. Semuanya sesuai mock yang disetujui Praffi
(`docs/superpowers/specs/2026-12-09-si-gigi-batu-journal-mock.html`).

## Keputusan Praffi

- **Halaman emas (hal. 9–10)** bergaya sama dengan Raja Muara: ikon gigi emas pengganti mahkota, judul
  "Si Gigi Batu", subjudul "Hiu bergigi batu dari laut dalam", sirip robek di garis air pensil di atas bayangan
  gelap, hujan pensil, buih dan riak, catatan "sirip robek" dan "lebih panjang dari dermaga", segel "BERTEMU · Hari
  N", sketsa tiang ujung dermaga dengan gigi, baris Cuaca dan Joran, kalimat "Dia meninggalkan sebuah gigi di tiang
  dermaga.", dan kalimat biru Arlo. Tidak ada "Terlihat lagi".
- **Halaman berputar.** A/D memutar halaman dalam satu lingkaran; halaman emas diurutkan menurut hari tiap ikan
  mitos ditemui. Kalau baru Raja Muara yang ditemui, halamannya langsung lanjut ke Malam.
- **Gigi di dunia** ada di tiang ujung barat dermaga pantai. Label hotspot-nya "Gigi hiu", karena sudah ada NPC
  bernama Gigi. Saat diperiksa: "Sekeras batu. Itu sebabnya mereka menamainya begitu."

## Yang dikerjakan

- **Gambar jurnal** (`game/ArtSource/book.js`). Bingkai emas Raja Muara dipisah jadi `gold()` dan dipakai bersama;
  gambar `legenda.png` milik Raja tetap sama persis. Lapisan baru: `legenda_gigi.png`, catatan dua frame,
  `gigi_post.png` (sketsa tiang) dan `rain.png`.
- **Jurnal** (`Book.cs`). Halaman Legenda kini per ikan mitos yang sudah ditemui (`Mythics`, urut hari bertemu).
  Halaman Si Gigi Batu menghidupkan siripnya (naik-turun di garis air), hujan, buih, riak, dan kilau emas yang sama
  dengan halaman Raja.
- **Gigi di tiang lampu** (`FishingScene`). Gigi 5×6 piksel di tiang lampu, muncul setelah dia ditemui.
- **Gigi di dunia** (`village-south.js`, `areas.js`, `Place.cs`, `Places.cs`). Item `gigi_tooth` di tiang ujung
  barat dermaga, hanya tampil di post-game setelah bertemu dia. Hotspot kini bisa terikat ke item dunia
  (`Hotspot.Item`): hotspot hanya ada selama itemnya tampil.

![Halaman emas Si Gigi Batu](img/118/halaman-emas.png)

![Halaman Raja Muara tetap sama](img/118/halaman-raja.png)

![Gigi di tiang lampu saat memancing](img/118/gigi-tiang-lampu.png)

![Gigi di tiang ujung dermaga](img/118/gigi-dermaga.png)

## Pengecekan

- Halaman emas dan tiang lampu ditangkap dari game dan dibandingkan dengan mock; cocok.
- Test baru: `TheGoldPagesTurnInTheOrderTheyWereMet` dan `SiGigiBatusPageNamesTheDayHeWasMet` di `BookTest`,
  `HisToothStaysInTheEndPost` dan `HisToothIsInTheJettyPostOnceMet` di `SiGigiBatuTest`.

## Berikutnya

Si Gigi Batu selesai. Bagian C dari proyek 3 tinggal digabung ke `main`.
