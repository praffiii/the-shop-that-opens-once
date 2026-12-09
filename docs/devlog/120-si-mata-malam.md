# 120. Si Mata Malam, cumi raksasa di malam tanpa bulan

Tanggal: 2026-12-10

## Tujuan

PR kedua dari sisa proyek 3, sesuai mock yang sudah disetujui
(`docs/superpowers/specs/2026-12-09-project-3-rest-mock.html`). Si Mata Malam memakai kerangka ikan mitos dari PR
Naga Kabut. Yang ditambahkan hanya bagian miliknya sendiri.

## Keputusan

- **Kisah Arlo**, diceritakan sehari setelah kisah Naga Kabut: "Di malam tanpa bulan, jangan gantung lenteramu terlalu
  rendah. Ada yang suka cahaya di bawah sana."
- **Syarat datang:** malam, bulan baru (fase 0), tanpa hujan atau badai. Mendung masih boleh.
- **Jejak:** bekas cincin pengisap di tiang lentera ujung dermaga. Saat diperiksa: "Bulat-bulat, sebesar telapak
  tangan. Dari sesuatu yang memeluk tiang ini."
- **Raja Muara tidak lewat** selama ikan mitos sedang datang. Sebelumnya Arlo bisa menyapa Raja Muara di tengah
  adegan cumi.

## Yang dikerjakan

- **Bar sentakan `Jerk`** (`ReelBar.cs`). Setiap kali memilih tempat baru, cumi menyentak cepat ke arah kebalikan dari
  sentakan sebelumnya. Angkanya disetel lewat simulasi Python dari `ReelBar.Step`. Dengan Zone 28 dan Drain 8, pemain
  yang tidak pernah menahan masih bisa mendaratkannya 4 dari 10 kali. Dengan Zone 26 dan Drain 6, pemain yang
  memperhatikan selalu mendarat, sedangkan yang tidak menahan hampir tidak pernah. Pertarungannya sekitar 11 detik.
- **Adegan** (`FishingScene.Myth.cs`, `FishingView.cs`):
  - ujung lengan pucat melengkung naik dari laut di bawah lentera, lalu tenggelam lagi;
  - saat napas tertahan, lentera berkedip lalu padam, dan tinta ungu tua menyebar dari bawahnya sampai menelan laut;
  - lentera menyala lagi setelah lengan-lengannya turun;
  - bayangannya saat bertarung berwarna ungu.
- **Naik dari air masing-masing.** Gambar yang naik kini dipotong per kolom, di baris terbawah yang dilukis pada kolom
  itu. Jadi tiap lengan muncul dari garis airnya sendiri, tidak dari satu baris laut untuk semuanya. Naga Kabut
  tidak berubah.
- **Gambar Neon** (`ArtSource/mythics/si_mata_malam.py`). Skrip Neon diadaptasi: tanpa tali pancing (tali digambar
  game), dan `paint()` mengembalikan titik kail. Latarnya `bg/newmoon-night-clean.png`. Tatapan diambil dari
  `render_squid_frame` di `gazes.py`. Ikonnya tiga bekas pengisap di papan (`icons.py`). Potongan untuk jurnal
  menampilkan lengan, lentera, Satria dan bagian atas matanya.
- **Bekas pengisap di dunia** (`village-south.js`, `areas.js`, `Places.cs`). Tiga cincin 5×9 di tiang lentera, dengan
  hotspot "Bekas pengisap". `Place.cs` sudah menampilkan jejak semua ikan mitos, jadi tidak perlu diubah.
- **Halaman emas** memakai halaman bersama dari PR Naga Kabut, tanpa perubahan kode.

## Pengecekan

- Test baru di `SiMataMalamTest`:
  - `ItsTipComesThenTheLanternGoesOutThenTheBite`;
  - `AFullMeterMeetsItAndItLeavesItsRings`;
  - `ItsTipCurlsUpUnderTheLantern`;
  - `TheInkSwallowsTheSeaInTheHeldBreath`;
  - `ItsArmsRiseEachOutOfItsOwnWater`.
- Test baru di tempat lain:
  - `MythsTest.SiMataMalamRisesOnlyOnAMoonlessNightWithoutRain`;
  - `MythsTest.EveryMythsArtIsExported`, yang menggantikan test ekspor khusus Naga;
  - `ReelBarTest.ASquidJerksOneWayThenTheOther`;
  - `ReelBarTest.AnAttentivePlayerLandsASquidButACarelessOneDoesNot`.
- Kedua test `ReelBarTest` gagal dulu saat `Jerk` masih memakai pengaturan Mythic (0 sentakan, dan pemain ceroboh
  mendarat 10 dari 10), lalu lolos.
- Strip tatapan hasil bake sama persis, piksel demi piksel, dengan gambar Neon.
- Belum dites: larangan Raja Muara lewat. Lewatnya ditentukan acak satu banding tiga, jadi belum ada test yang pasti
  mengenainya.

## Berikutnya

PR 3: Lentera Laut dan suara nyanyian paus.
