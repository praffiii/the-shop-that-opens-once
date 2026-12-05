# 114. Kail kuningan dipasang

Tanggal: 2026-12-05

## Tujuan

Ini potongan pertama dari empat potongan Si Gigi Batu (desain di
`docs/superpowers/specs/2026-12-05-si-gigi-batu-design.md`, rencana di
`docs/superpowers/plans/2026-12-05-si-gigi-batu-slice-1.md`). Kail kuningan Ayah, yang dikembalikan Raja Muara,
diikat lagi di joran Ayah. Sejak itu joran Ayah bisa mencapai laut dalam. Semua mengikuti opsi A di mock
`docs/superpowers/specs/2026-12-05-deep-sea-hook-mock.html`.

## Yang dikerjakan

- **Aturannya** (`SiGigiBatu.FitDue`). Kail dipasang kalau empat hal terpenuhi:
  - sedang post-game;
  - joran Ayah yang dipilih;
  - kail ada di tas;
  - kail belum pernah dipasang.
- **Hari pemasangannya** (`Catches.HookDay`). Hari itu disimpan di jurnal memancing, jadi tetap ada walau New Game,
  sama seperti joran Ayah.
- **Momennya** (`FishingView.FitHook`).
  - Muncul setelah pelampung mendarat, di tempat yang sama dengan kenangan Arlo, dan sebelum kenangan.
  - Kartu "Kail kuningan dipasang" tampil. Kalau Arlo ada, dia berkata: "Nah, sekarang lengkap. Dengan kail itu
    ayahmu dulu sampai ke laut dalam."
  - Hari pemasangan disimpan sebelum kartu muncul. Jadi kalau game ditutup saat kartu tampil, kail tetap terhitung
    terpasang.
  - Di sesi saat Raja Muara mengembalikan kail, momen ini tidak muncul. Kail baru dipasang di sesi berikutnya.
- **Kotak pancing.** Slot joran Ayah sekarang membawa kail kecil, dan namanya jadi "Joran Ayah · kail kuningan".

![Kartu kail dipasang dan kalimat Arlo, saat senja](img/114/kartu-kail.png)

![Kotak pancing dengan kail kecil di slot joran Ayah](img/114/kotak-pancing.png)

## Keputusan kecil

- **Ombak pembuka ditunggu dulu.** Capture pertama memperlihatkan kartu muncul saat ombak pembuka masih di tengah
  layar, lalu ombaknya membeku. Penyebabnya: kalau frame lebih lambat dari 30 fps, pelampung bisa mendarat sebelum
  ombak selesai, sedangkan kartu menahan tampilan diam. Sekarang, setelah pelampung mendarat, tampilan menunggu ombak
  lewat dulu, baru kemudian kartu atau kotak bicara muncul. Perbaikan ini juga menutup masalah yang sama pada kenangan
  Arlo.
- **Label di kotak pancing diberi ruang sampai tepi kanan kartu**, karena "Father's rod · brass hook" tidak muat di
  110 px. Teksnya tidak dipendekkan.
- **Nama method-nya `FitHook`**, karena fishing view sudah punya method `Fit` untuk ukuran layar.

## Cara dicek

- Test baru di `SiGigiBatuTest`:
  - `TheHookIsFittedOnceOnFathersRod`: aturannya, satu syarat dipatahkan per kali;
  - `EveryHookLineHasItsIndonesian`: setiap kalimat baru punya terjemahan Bahasa;
  - `TheFirstCastFitsTheHook`: kartu muncul, hari pemasangan sudah tersimpan, dan Arlo bicara;
  - `TheHookIsFittedOnlyOnce` dan `AnotherRodFitsNothing`: test penjaga;
  - `TheCardWaitsForTheWave`: dengan frame 10 fps, ombak sudah lewat sebelum kartu muncul.
- `RajaMuaraTest.AFullMeterGivesFathersHookBack` diperluas: lemparan berikutnya di malam yang sama tidak memasang
  kail.
- Test baru di `TackleTest`: `FathersRodCarriesTheHookOnceFitted`. `EveryWordFitsTheBoxInBothLanguages` sekarang juga
  mengecek label terpanjang ini.
- Setiap test fitur gagal dulu sebelum fiturnya ada. Test penjaga lulus sejak awal.
- Suite PlayMode lengkap: 213 dari 213 lulus (tanpa test capture sementara).
- Capture kartu dan kotak pancing diambil dengan test capture sementara yang tidak di-commit, lalu dicocokkan dengan
  gambar mock A.
