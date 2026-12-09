# 124. Barang yang hilang di laut

Tanggal: 2026-12-10

## Tujuan

PR keenam dan terakhir dari sisa proyek 3, sesuai mock yang sudah disetujui
(`docs/superpowers/specs/2026-12-09-project-3-rest-mock.html`). Setelah Senandung Senja bernyanyi, lemparan
berikutnya mengangkat satu barang yang dulu hilang di laut. Satria mengantarnya ke pemiliknya, ada adegan pendek, lalu
barang itu dicentang di halaman jurnal Senandung Senja.

## Keputusan

- **Tiga barang, berurutan, satu per hari:**
  1. Surat dalam botol, untuk Helen. Surat Marcus tahun 1952 yang tidak pernah sampai.
  2. Cincin perak, untuk Nenek Nora. Jatuh dari dermaga di malam badai saat dia menyelamatkan anak-anak.
  3. Peluit kereta dari kayu, untuk Kapten Bram. Diukir untuk anak-anak di kereta terakhir.
- **Kapan barang naik:** di post-game, di lemparan sesudah lagunya hari itu selesai. Barang berikutnya baru naik kalau
  barang sebelumnya sudah sampai ke pemiliknya. Lemparan itu tidak memakai gigitan atau minigame, dan tidak dihitung
  sebagai tangkapan.
- **Mengantar:** Satria cukup bicara dengan pemiliknya, di mana pun dan kapan pun pemilik itu ada.
- **Halaman jurnal:** baris "tempat dia bernyanyi" diganti dengan daftar tiga barang. Barang yang belum naik ditulis "?".
  Barang yang sudah naik ditulis namanya, dan diberi centang setelah sampai di rumah.

## Yang dikerjakan

- **Gambar barang** (`ArtSource/interiors.js`, `export-rooms.js`). Ketiganya digambar dalam kode, dalam ukuran xs, sm
  dan lg. Botol punya dua sisi: botolnya, dan suratnya yang sudah dibuka (HELEN di atas, "M. 1952" di bawah).
- **State** (`Catches.cs`): berapa barang sudah naik, berapa sudah pulang, dan hari barang terakhir naik. Nilainya
  dibatasi saat save dibaca.
- **`Fishing/LostThings.cs`:** daftar barang, kartu dan kata-kata pemiliknya, `Due()`, `Lift()`, `Return()`, serta
  `KeepCarried()` yang mengembalikan barang yang sedang dibawa ke tas saat post-game dimulai.
- **Di view memancing** (`FishingView.LiftLost`): tali naik berat, lalu muncul kartu barangnya, misalnya
  "Masuk ke tas · untuk Helen".
- **Adegan antar** (`PostGame.BringHome`): Satria menyerahkan barangnya, lalu pemiliknya memegangnya sambil mengucapkan
  tiga kalimat.
- **Keepsake** untuk ketiga barang, dengan dua sisi masing-masing, dan semua teks Bahasa Indonesianya.

## Test

`LostThingsTest` (6 test):

- urutan barang, satu per hari, dan barang berikutnya baru naik setelah yang sebelumnya pulang;
- terjemahan, gambar, dan sisi tiap barang;
- lemparan setelah lagu mengangkat surat;
- Helen, Nenek Nora dan Kapten Bram masing-masing menerima barangnya, dan adegannya hanya sekali;
- centang di halaman jurnal.

Full suite: lihat PR.
