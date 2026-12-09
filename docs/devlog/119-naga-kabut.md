# 119. Naga Kabut dan kerangka ikan mitos berikutnya

Tanggal: 2026-12-10

## Tujuan

PR pertama dari sisa proyek 3. Praffi menyetujui seluruh usulan ("setuju semua") dari mock
`docs/superpowers/specs/2026-12-09-project-3-rest-mock.html`. Di PR ini masuk Naga Kabut, naga laut yang datang di pagi
berkabut, sekaligus kerangka bersama yang nanti dipakai Si Mata Malam, Lentera Laut dan Penyu Pulau.

## Keputusan

- **Dongeng Arlo, satu sehari.** Setelah Si Gigi Batu ditemui, mulai hari berikutnya Arlo menceritakan satu dongeng
  ikan mitos setelah lemparan pertama. Syaratnya: post-game, Arlo di dermaga, dan Satria tidak tertidur. Urutannya
  tetap, dimulai dari Naga Kabut. Jumlah dongeng yang sudah diceritakan disimpan (`Catches.Tales`, `TaleDay`).
- **Syarat ikan mitos berikutnya.** Si Gigi Batu sudah ditemui, joran Ayah dengan kail kuningan, Satria terjaga, dan
  langit yang cocok dengan ikan mitos itu. Umpannya bebas. Kalau satu ikan mitos lepas, hari itu habis untuk semua
  ikan mitos.
- **Naga Kabut** datang di pagi hari, saat kabut minimal setengah tebal.

## Yang dikerjakan

- **Bar zigzag `Coil`** (`ReelBar.cs`). Setiap kali memilih tempat baru, naga pindah ke separuh kolom yang lain, jadi
  dia berayun dari ujung ke ujung. Awalnya `Rate` 1,3, tetapi naga cuma sampai di tengah sebelum memilih lagi, sehingga
  hanya melayang di tengah. Sekarang `Rate` 2,6 dengan jeda 0,8–1,3 detik.
- **Aturan ikan mitos** (`Myth.cs`). Satu kelas `Myth` menyimpan nama, julukan, dongeng, syarat langit, kalimat Arlo,
  bar dan jejaknya. `Myths.All` berisi urutan dongeng.
- **Ketukan** (`MythBeats.cs`). Tanda, napas tertahan, gigitan dan pertarungan memakai ketukan Si Gigi Batu. Muncul,
  tatapan dan pergi punya waktunya sendiri, dalam dua rasa: menyeramkan (naga, cumi) dan takjub (paus, penyu).
- **Gambar di adegan** (`FishingScene.Myth.cs`). Punuk naga melintas di kabut. Saat napas tertahan, kabut menebal
  sampai mercusuar hilang. Naga naik dari kabut dan laut, lalu layar dipotong ke matanya (5 frame: kelopak terangkat,
  terbuka, celah menyempit, berkedip). Setelah itu dia mundur ke kabut, dan kail lepas di tali yang kendur.
- **Alur di game** (`FishingView.cs`). Dongeng, tanda, napas, gigitan 3 detik, bar `Coil`, lalu adegan bertemu sampai
  kartu "Naga Kabut · Met". Kalau lepas, dia pergi dengan cincin riak dan Arlo diam. Pegas pose Si Gigi Batu
  dipisah jadi `Springs()` supaya dipakai bersama.
- **Gambar Neon** (`ArtSource/mythics/`). Gambar naga naik dan tatapannya dilukis dalam kode Python oleh Gemini Neon.
  `bake.py` hanya mengambil piksel yang dilukis di atas latar game, lalu menulis `fish/naga_kabut_risen.png` (dengan
  titik kail dan baris air), strip tatapan `fish/naga_kabut_gaze.png`, ikon sisik untuk kartu, dan potongan gambar
  untuk jurnal. Jalankan dengan `python3 ArtSource/export.py mythics`.
- **Halaman emas** (`Book.cs`, `book.js`). Bingkai emas dengan jendela gambar berlapis emas di kiri, nama dan julukan,
  segel "BERTEMU · Hari N", baris Cuaca dan Joran, "Dia meninggalkan ini: Sisik besar", dan kalimat Arlo saat dia pergi.
- **Sisik di dunia** (`village-south.js`, `areas.js`, `Place.cs`, `Places.cs`). Sisik besar di pagar dermaga pantai,
  hanya tampil di post-game setelah naga ditemui. Saat diperiksa: "Dingin, dan berkilau seperti bagian dalam kerang."

## Pengecekan

- Test baru di `NagaKabutTest`:
  - `HisSignComesThenTheHeldBreathThenTheBite`;
  - `AFullMeterMeetsHimAndHeLeavesHisScale`;
  - `AnEmptyMeterLetsHimGoTillAnotherFog`;
  - `ArloTellsHisTaleAfterTheFirstCast`;
  - `HisTaleFitsTheTalkBox`;
  - `HeRisesOutOfTheFogAndTheSea`;
  - `HisEyeFillsTheFrame`;
  - `TheFogThickensInTheHeldBreath`;
  - `HisArtIsExported`.
- Test baru di `MythsTest`: aturan dongeng dan syarat langit. Test baru di `ReelBarTest`: ayunan `Coil` dan peluang
  mendaratkannya.
- Strip tatapan hasil bake sama persis, piksel demi piksel, dengan gambar Neon.

## Berikutnya

PR 2: Si Mata Malam, cumi raksasa di malam bulan mati.
