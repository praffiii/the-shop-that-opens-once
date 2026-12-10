# 125. Mythic bergerak di game

Tanggal: 2026-12-10

## Tujuan

Memasukkan semua film dari mock "mythics in motion" yang sudah disetujui ke game Unity. Filmnya ada lima: Naga Kabut,
Si Mata Malam, Lentera Laut, Penyu Pulau, dan Senandung Senja versi laut. Sebelumnya mythic di game hanya berupa still
yang muncul dan memudar. Sekarang naiknya, momen saat dia muncul, dan kepergiannya diputar frame demi frame, persis
seperti di mock.

## Keputusan

- **Film di-bake, bukan digambar ulang di C#.** Script mock di `ArtSource/mythics/motion/` merender setiap frame dua
  kali pada jam yang sama: sekali dengan mythic-nya, sekali tanpa. Yang dipakai hanya piksel yang berbeda (tubuhnya,
  cipratan, riak, dan cahayanya), lalu dipotong rapat dan disusun dalam satu sheet `fish/<id>_motion`. Game menaruh
  frame itu di atas adegannya sendiri yang hidup, jadi langit, cuaca, dermaga, dan semut-semutnya tetap milik game.
- **Tali pancing dan guncangan disimpan sebagai data, bukan digambar ke film.** Untuk setiap frame JSON menyimpan:
  - di mana kail Ayah berada, dan apakah talinya tegang atau kendur;
  - seberapa jauh frame itu bergeser (guncangan).

  Game menggambar talinya sendiri dan menggeser kameranya sendiri, ke samping maupun ke atas-bawah.
- **Kabut Naga Kabut jadi lapisan semi-transparan.** Di mock, kabut menutup seluruh layar. Kalau ikut di-bake, Satria
  dan dermaga akan "membeku" di dalam film. Karena itu kabutnya disimpan dengan alpha sebagian, lalu digambar di atas
  dermaga dan semut-semutnya, seperti di mock.
- **Waktu tiap mythic diambil dari filmnya** (`Myth.Boom`, `Up`, `Leave`):
  - kapan dia menerobos laut;
  - kapan kamera pindah ke matanya;
  - berapa lama dia pergi.

  Reaksi Satria dan Arlo digeser supaya terlempar tepat saat dia menerobos (`MythBeats.React`).
- **Senandung Senja tanpa batu.** Kunjungannya dibagi jadi empat bagian:
  - naik dari laut (2,4 dtk);
  - bernyanyi (film nyanyinya diputar dua kali, 20,8 dtk);
  - menatap Satria (5,2 dtk);
  - lompat seperti lumba-lumba (4 dtk).

  Not-not lagunya hanya muncul saat dia bernyanyi.

## Yang dikerjakan

- `ArtSource/mythics/motion/`: script film dari mock, ditambah `film.py` yang merekam dan memadatkan setiap film.
  `bake.py` sekarang mengekspor `<id>_motion` untuk empat mythic dan Senandung Senja.
- Aset lama dihapus karena tidak dipakai lagi:
  - `<id>_risen`;
  - `lentera_laut_leave`;
  - `senandung_rock`;
  - `senandung_senja` (frame lama di atas batu).

  Plate jurnal masih dibuat dari still yang sama.
- `FishingScene.Myth`: `MotionFrame`, `MythMotion`, `MythVeil` (kabut) dan `MythShake`. Kode gambar still, penyelaman
  Lentera Laut, dan sirip Penyu Pulau yang lama dihapus.
- `FishingScene.Senandung`, `Senandung.Frame` dan `Senandung.Singing` diganti ke film versi laut. Field `Shot.Rock`
  dihapus.
- `FishingView`: suara breach dan kalimat Arlo mengikuti `Boom` milik tiap mythic. Cipratan buatan game saat breach
  dihapus karena cipratan sudah ada di film. Guncangan diambil dari film.

## Test

- `MythsTest`: sheet tiap mythic utuh, jumlah frame sesuai `Up`/`Leave`, dan urutan frame dari akhir reel sampai dia
  pergi.
- `NagaKabutTest`: dia naik sesuai filmnya, lalu kabutnya menutupi dermaga dan hilang di langit yang kosong.
- `SiMataMalamTest`: lengannya naik sesuai filmnya, dan guncangan breach-nya sama dengan film.
- `LenteraLautTest`: ekornya terangkat, lalu dia hilang di bawah laut.
- `SenandungSenjaTest`: empat bagian kunjungannya, not hanya saat bernyanyi, dan tidak ada batu di jam berapa pun.

Full suite: lihat PR.
