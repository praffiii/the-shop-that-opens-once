# 121. Lentera Laut, paus lentera di bulan purnama

Tanggal: 2026-12-10

## Tujuan

PR ketiga dari sisa proyek 3, sesuai mock yang sudah disetujui
(`docs/superpowers/specs/2026-12-09-project-3-rest-mock.html`). Lentera Laut adalah ikan mitos pertama yang ditemui
dengan rasa takjub, bukan takut. PR ini juga membawa suara baru: nyanyian paus.

## Keputusan

- **Kisah Arlo**, diceritakan sehari setelah kisah Si Mata Malam: "Saat purnama, kalau laut menyala sendiri, diamlah.
  Itu Lentera Laut. Kata ayahku, dia mengantar pulang lampu-lampu perahu yang tidak kembali."
- **Syarat datang:** malam, bulan purnama (fase 4), langit cerah tanpa awan, hujan atau kabut.
- **Jejak:** toples berisi air laut di ujung bangku dermaga. Airnya menyala lembut di malam hari. Saat diperiksa: "Airnya
  masih bercahaya. Seperti dia meninggalkan sedikit lampunya."

## Yang dikerjakan

- **Bar lembut `Gentle`** (`ReelBar.cs`). Paus bergerak pelan (paling cepat sekitar 10 px per detik) dan hanya di separuh
  atas kolom, dekat permukaan. Angkanya disetel lewat simulasi. Pada percobaan pertama, pemain yang tidak pernah menahan
  masih bisa mendaratkannya 2 dari 10 kali, karena paus mulai di tengah zona. Batas bawahnya lalu dinaikkan ke separuh
  kolom, dengan Zone 30 dan Drain 7.
- **Nyanyian paus** (`audio.js`, `export-sound.js`). Suara baru `whale_song`, sepanjang 5,5 detik: empat erangan panjang
  yang meluncur naik-turun di atas desis laut yang rendah. Fungsi `_note` hanya meluncurkan nada dalam 0,08 detik,
  jadi erangannya dibuat langsung dengan oscillator di konteks Sound. Ekspor suara di Chrome ternyata menulis ulang
  semua file suara dengan byte yang sedikit berbeda, jadi hanya `whale_song.ogg` yang disimpan.
- **Adegan** (`FishingScene.Myth.cs`):
  - tanda: deretan cahaya emas dan sian bergerak di bawah laut, di balik pulau;
  - napas tertahan: plankton menyala membentuk jalan dari kejauhan ke ujung dermaga, dan nyanyiannya diputar
    (`Myth.Song`);
  - bayangannya saat bertarung panjang dan biru tua;
  - pergi: tiga frame ekornya (setengah keluar, terangkat di depan bulan, lalu meluncur turun dalam cipratan), dengan
    kail Ayah lepas di tali yang kendur (`Myth.Dives`, `fish/lentera_laut_leave`).
- **Gambar Neon** (`ArtSource/mythics/lentera_laut.py`, `lentera_laut_leave.py`). `bake.py` kini juga membuat strip
  pergi dari modul `<id>_leave` jika modul itu ada. Tatapan diambil dari `render_whale_frame`, dan ikonnya toples
  bercahaya.
- **Toples di dunia** (`village-south.js`, `areas.js`, `Place.cs`, `Places.cs`). Toples 5×7 di ujung bangku dermaga.
  Airnya ditandai `lit`, jadi menyala di malam hari. `Place.cs` kini juga menampilkan atau menyembunyikan cahaya
  jejak (`<trace>_lit_0`).

## Pengecekan

- Test baru di `LenteraLautTest`:
  - `ItsLightsComeThenTheRoadAndTheSongThenAGentleBite`;
  - `AFullMeterMeetsItAndItLeavesTheJar`;
  - `ItsLightsShowUnderTheFarSea`;
  - `ThePlanktonLightsARoadToTheJetty`;
  - `ItsTailRisesBeforeTheMoonAndDives`;
  - `ItsSongIsLongEnoughForTheHeldBreath`.
- Test baru di tempat lain:
  - `MythsTest.LenteraLautRisesOnlyOnAClearFullMoonNight`;
  - `ReelBarTest.AWhaleSwimsSlowAndHigh`;
  - `ReelBarTest.AnAttentivePlayerLandsAWhaleButACarelessOneDoesNot`.
- Kedua test `ReelBarTest` gagal dulu saat `Gentle` masih memakai pengaturan Mythic (16 px per detik, dan pemain ceroboh
  mendarat 10 dari 10), lalu lolos.
- Strip tatapan dan ketiga frame pergi hasil bake sama persis, piksel demi piksel, dengan gambar Neon.
- Belum dicek: nyanyiannya belum didengarkan di dalam game. Yang dites hanya panjang klipnya.

## Berikutnya

PR 4: Penyu Pulau, pulau yang hilang sampai esok hari, dan tunas kelapa.
