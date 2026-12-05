# 115. Kisah Si Gigi Batu dan umpan ikan utuh

Tanggal: 2026-12-05

## Tujuan

Ini potongan kedua dari empat potongan Si Gigi Batu (desain di
`docs/superpowers/specs/2026-12-05-si-gigi-batu-design.md`, rencana di
`docs/superpowers/plans/2026-12-05-si-gigi-batu-slice-2.md`). Pemain perlu tahu kapan Si Gigi Batu datang dan umpan
apa yang dia mau. Arlo menceritakannya, dan kotak pancing sekarang punya umpan yang dia minta: ikan utuh.

## Yang dikerjakan

- **Kisahnya** (`SiGigiBatu.Tale` dan `SiGigiBatu.TaleDue`). Arlo bercerita kalau empat hal terpenuhi:
  - sedang post-game;
  - Arlo ada di dermaga dan tidak sedang tertidur;
  - kail sudah dipasang, dan bukan di hari ini (jadi paling cepat besok setelah kail dipasang);
  - kisahnya belum pernah diceritakan.
- **Momennya** (`FishingView.TellTale`). Kisah muncul setelah pelampung mendarat, di kotak bicara yang sama dengan
  kenangan Arlo. Kalau di lemparan yang sama ada kenangan, kenangan diceritakan dulu. Isinya dua kalimat:
  - "Kata nelayan tua, Si Gigi Batu cuma lewat kalau laut sedang marah dan air naik paling tinggi, dari senja sampai
    malam."
  - "Cacing tidak cukup buatnya. Dia mau ikan utuh."
- **Kisah hanya sekali** (`Catches.ToldGigi`). Tandanya disimpan di jurnal memancing, jadi tetap ada walau New Game.
- **Umpan ikan utuh** (`Bait.Ikan`). Selama ada ikan yang disimpan, baris Umpan di kotak pancing punya pilihan
  keenam, "Ikan utuh", dengan ikon ikan perak yang digambar dari kode di `game/ArtSource/fishing-view.js`.
  - Untuk ikan biasa, ikan utuh dihitung sama dengan cacing (`FishTable.Pool`). Jadi ikan utuh tidak bisa dipakai
    untuk mengumpulkan ikan ★ lebih cepat.
  - Kalau ikan yang disimpan sudah tidak ada, umpan yang tersimpan sebagai ikan utuh dibaca sebagai cacing.

![Arlo menceritakan Si Gigi Batu, saat senja](img/115/kisah-arlo.png)

![Kotak pancing dengan umpan ikan utuh dipilih](img/115/umpan-ikan-utuh.png)

## Keputusan kecil

- **Labelnya hanya "Ikan utuh", tanpa nama jenis ikannya.** Desain awalnya menulis "Ikan utuh · Belanak". Dengan enam
  umpan, label hanya punya ruang 78 px, jadi nama jenisnya tidak muat. Mock yang disetujui juga hanya menulis "Ikan
  utuh". Dokumen desain sudah saya ubah supaya cocok.
- **Urutan pemasangan kail di dokumen desain diperbaiki.** Dokumen menulis kartu dulu, baru hari pemasangan disimpan.
  Kodenya (dari potongan pertama) menyimpan hari pemasangan dulu, supaya kail tetap terhitung terpasang kalau game
  ditutup saat kartu tampil. Dokumen sekarang mengikuti kode.
- **Ikon ikan utuh digeser satu baris ke bawah**, supaya sejajar dengan ikon nasi dan lumut.

## Cara dicek

- Test baru di `SiGigiBatuTest`:
  - `TheTaleIsDueTheDayAfterTheFitting`: aturannya, satu syarat dipatahkan per kali;
  - `TheTaleIsToldAfterTheFirstCast`: kedua kalimat muncul, lalu kisah tersimpan;
  - `TheTaleIsToldOnce`: lemparan berikutnya tidak bercerita lagi;
  - `TheTaleFitsTheTalkBox`: kedua kalimat muat di kotak bicara, dalam dua bahasa.
- `EveryHookLineHasItsIndonesian` sekarang juga mengecek kalimat kisah.
- Test baru untuk umpan:
  - `CatchesTest.AWholeFishWithoutAKeptFishIsWorms`;
  - `FishTableTest.AWholeFishDrawsAsWorms`: untuk setiap waktu, hujan atau tidak, dan AFK atau tidak;
  - `TackleTest.TheWholeFishIsABaitWhileAFishIsKept`: lima slot umpan tanpa ikan yang disimpan, enam slot kalau ada.
- `TackleTest.EveryWordFitsTheBoxInBothLanguages` sekarang mengecek baris umpan yang terpanjang (enam umpan dan "Ikan
  utuh").
- Suite PlayMode lengkap: 220 dari 220 lulus (tanpa test capture sementara).
- Capture kisah dan kotak pancing diambil dengan test capture sementara yang tidak di-commit, lalu dicocokkan dengan
  kotak bicara kenangan Arlo dan dengan ikon umpan yang lain.
