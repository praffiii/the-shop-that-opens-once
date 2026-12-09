# 123. Senandung Senja, putri duyung yang bernyanyi saat senja

Tanggal: 2026-12-10

## Tujuan

PR kelima dari sisa proyek 3, sesuai mock yang sudah disetujui
(`docs/superpowers/specs/2026-12-09-project-3-rest-mock.html`). Senandung Senja adalah semut berekor ikan yang
bernyanyi di atas batu karang di kanan view memancing. Dia bukan mitos, tidak pernah ditangkap, dan ini bukan minigame.

## Keputusan

- **Kapan dia datang:** di post-game, saat senja yang tidak hujan, setelah Si Gigi Batu ditemui. Pertama kali di senja
  pertama Satria memancing. Sesudah itu 2 sampai 4 hari kemudian, ditentukan dari seed (rata-rata 3 hari).
- **Batunya** muncul di setiap senja post-game, karena gambarnya dibuat untuk cahaya senja. Dia duduk di atasnya hanya
  di hari dia bernyanyi.
- **Petunjuk** setelah lagu, tentang mitos pertama yang belum ditemui, sesuai urutan kisah Arlo:
  - Naga Kabut: "Yang panjang itu suka kabut pagi."
  - Si Mata Malam: "Yang berlengan banyak itu suka lentera di malam tanpa bulan."
  - Lentera Laut: "Saat bulan purnama dan langit bersih, laut menyala dan bernyanyi."
  - Penyu Pulau: "Hitunglah napas pulau di kejauhan itu, suatu siang yang cerah."
  - Kalau semuanya sudah ditemui: "Kamu sudah bertemu mereka semua. Jadi senja ini aku bernyanyi hanya untukmu."
- **Bagian yang belum dibuat:** lagunya yang samar di malam-malam cerita utama belum dibuat. Barang hilang dan centangnya
  di halaman jurnal masuk PR 6.

## Yang dikerjakan

- **Lagunya** (`audio.js`, `export-sound.js`). Musik baru `music_senandung`, sekitar 44 detik:
  - akor dermaga dalam D mayor, tempo 66;
  - suara tanpa kata yang membengkak pelan di tiap nada;
  - harpa yang naik-turun di tiap akor, dan pad lembut di bawahnya.

  Saat dia bernyanyi, `Sound.Mood("senandung")` menggantikan musik memancing. Setelah 20 detik musik memancing kembali.
  Dia juga punya suara bicara sendiri, `voice_senandung`.
- **Gambar Neon** (`ArtSource/mythics/senandung_senja.py`). Keenam frame hasilnya sama persis, piksel demi piksel,
  dengan frame Neon. `bake.py` membuat tiga hasil:
  - `fish/senandung_rock`: batunya saja;
  - `fish/senandung_senja`: dia, dipotong terhadap batu (6 frame);
  - plate jurnalnya.
- **Di scene** (`FishingScene.Senandung.cs`):
  - empat frame bernyanyi bergantian;
  - not-not lagunya melayang naik dari dirinya;
  - setelah lagu, dia menatap Satria (frame 4) dan bicara;
  - lalu dia turun ke laut di samping batu (frame 5) dan pergi.
- **Kata-katanya** (`FishingView.cs`). `Speak` kini bisa memakai nama dan suara pembicara lain. Bubble-nya bernama
  Senandung Senja dengan warna mawar.
- **Catatan** (`Senandung.cs`, `Catches.cs`). Lagunya dicatat seperti mitos yang ditemui. `MetDay` adalah hari lagu
  pertama, `SeenAgain` jumlah lagu sesudahnya, dan field baru `LastDay` hari lagu terakhir.
- **Halaman jurnal** (`Book.cs`). Halamannya memakai halaman emas mitos:
  - potretnya, nama, dan julukan;
  - hari lagu pertama di segel;
  - "Senja, tidak hujan" dan jumlah lagu yang sudah didengar;
  - tempat dia bernyanyi, dan kalimat Arlo.

## Pengecekan

- Test baru di `SenandungSenjaTest`:
  - `SheSingsTheFirstDuskAfterSiGigiBatuThenEveryFewDays`;
  - `HerHintIsAboutTheFirstMythNotYetMet`;
  - `EverythingSheSaysHasItsIndonesian`;
  - `HerSongTakesTheMusicThenSheGivesAHintAndLeaves`;
  - `HerPageCountsTheSongsHeard`;
  - `SheSingsOnHerRockThenSlipsOffIt`.
- Kelima test perilaku gagal dulu saat `Senandung` masih stub, lalu lolos.
- Frame batu, bernyanyi, selesai, dan pergi digambar ke PNG lalu dicek dengan mata.
- Belum dicek: lagu dan suaranya belum didengarkan di dalam game.

## Berikutnya

PR 6: barang yang hilang di laut, yaitu surat untuk Helen, cincin untuk Nenek Nora, dan peluit kereta untuk Kapten Bram.
