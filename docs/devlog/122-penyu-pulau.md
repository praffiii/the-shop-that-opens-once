# 122. Penyu Pulau, pulau yang berenang

Tanggal: 2026-12-10

## Tujuan

PR keempat dari sisa proyek 3, sesuai mock yang sudah disetujui
(`docs/superpowers/specs/2026-12-09-project-3-rest-mock.html`). Penyu Pulau adalah penyu tua yang cangkangnya ternyata
pulau di cakrawala. Dia ditemui dengan rasa takjub. PR ini juga membuat pulau itu hilang dari cakrawala di hari dia
ditemui, dan meninggalkan kelapa yang tumbuh menjadi tunas.

## Keputusan

- **Kisah Arlo**, sehari setelah kisah Lentera Laut: "Pulau di kejauhan itu, di hari cerah yang tenang, hitunglah
  napasnya. Biasanya ia cuma pulau. Kadang-kadang ia bernapas."
- **Syarat datang:** siang hari, langit cerah tanpa awan, hujan atau kabut.
- **Jejak:** kelapa terdampar di pasir sebelah timur kaki dermaga. Dua hari setelah penyu ditemui, kelapa itu berganti
  menjadi tunas kelapa. Saat diperiksa: "Dari pulau yang berenang."

## Yang dikerjakan

- **Bar berat `Heavy`** (`ReelBar.cs`). Pengaturan baru `Lift` membuat tekanan tangan hanya mengangkat zona 0,6 kali
  biasanya, jadi zonanya terasa berat. Penyu bergerak sangat pelan (paling cepat sekitar 10 px per detik), dan meternya
  terisi lambat (Fill 14), jadi tarikannya selalu lebih dari 7 detik. Angkanya disetel lewat simulasi Python baru
  (`reelsim3.py`): pemain yang memperhatikan selalu mendarat, pemain ceroboh sekitar 7 dari 100.
- **Pulau di cakrawala** (`FishingSky.cs`). Pulau dipisah dari gambar pesisir menjadi lapisan sendiri, jadi bisa
  diangkat atau dihilangkan tanpa menggambar ulang pesisir:
  - tanda: pulau naik dua piksel lalu turun lagi pelan-pelan, seperti bernapas, dengan buih di kakinya;
  - pulau hilang sejak penyu naik di samping dermaga, dan tetap hilang sampai hari berganti.
- **Adegan** (`FishingScene.Myth.cs`):
  - napas tertahan: tujuh burung terbang dari pulau ke kiri dan kanan, dengan suara `flutter` yang sudah ada;
  - ombak panjang bergulung dari cakrawala ke dermaga, satu demi satu, selama napas tertahan sampai dia pergi;
  - bayangannya saat bertarung paling panjang dan hijau gelap;
  - naik: sirip raksasa lewat di bawah dermaga dulu, lalu kepalanya muncul.
- **Gambar Neon** (`ArtSource/mythics/penyu_pulau.py`). Dibuat dari painter Neon yang sudah disetujui, dengan tali
  pancing yang dilukis dihapus karena game menggambar talinya sendiri. Tatapan diambil dari `render_turtle_frame`.
  Ikonnya kelapa dengan tunas kecil.
- **Kelapa dan tunas di dunia** (`village-south.js`, `areas.js`, `Place.cs`, `Places.cs`). `Myth` punya field baru
  `Grows` dan `GrownLabel`, dengan `GrowDays = 2`. `Place.cs` menampilkan jejak sampai hari ke-2, lalu menggantinya
  dengan bentuk tumbuhnya.

## Pengecekan

- Test baru di `PenyuPulauTest`:
  - `TheIslandBreathesThenItsBirdsFlyThenAHeavyBite`;
  - `AFullMeterMeetsItAndItsCoconutSproutsOnTheSand`;
  - `TheIslandBreathesOnTheHorizonThenItsBirdsFly`;
  - `TheIslandIsGoneTheDayItIsMet`.
- Test baru di tempat lain:
  - `MythsTest.PenyuPulauRisesOnlyOnAClearMidday`;
  - `ReelBarTest.ATurtleIsHeavyToLiftAndSlowToMove`;
  - `ReelBarTest.AnAttentivePlayerLandsATurtleButACarelessOneDoesNot`.
- Ketujuh test gagal dulu sebelum kodenya ada, lalu lolos.
- Frame tiap beat digambar ke PNG dan dicek dengan mata: pulau bernapas, burung, sirip, naik, tatapan, dan pergi.
- Belum dicek: belum dimainkan langsung di editor.

## Berikutnya

PR 5: Senandung Senja, putri duyung yang bernyanyi di batu karang saat senja.
