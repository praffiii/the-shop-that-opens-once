# 96. Dermaga di tampilan memancing sama dengan dermaga di dunia

Tanggal: 2026-12-04

## Tujuan

Dengan transisi ombak (devlog 95), pemain sekarang melihat dermaga di dunia lalu langsung tampilan memancing. Kedua
dermaga itu harus terbaca sebagai tempat yang sama. Sebelumnya, tampilan memancing memakai kayu madu, kotak hijau,
ember, dan lentera kecil yang tidak ada di dermaga dunia. Properti dari mock 2
(`docs/superpowers/specs/2026-12-03-jetty-seam-mock.html`) sekarang digambar di game.

## Yang dikerjakan

Semua digambar dengan kode di `FishingScene`, mengikuti kode gambar di mock piksel demi piksel:

- **Papan pucat.** Papan dan tiang di bawah dek memakai warna kayu yang memucat kena garam, seperti di
  `village-south.js`, dengan sambungan papan setiap 9 piksel.
- **Pagar tali.** Tiga tiang di sisi kiri dermaga dengan tali yang melengkung di antaranya, dan segulung tali di papan.
- **Peti ikan** di antara Arlo dan Satria, menggantikan kotak hijau dan ember.
- **Tiang lentera di ujung dermaga.** Lampunya menggantung ke arah laut. Saat cahayanya menyala (malam dan hujan),
  lampu berpendar dan memantulkan garis cahaya di air tepat di bawahnya.
- **Perahu nelayan hijau** yang ditambat di sisi dekat, seperti perahu hijau di sebelah barat dermaga di dunia:
  - lambung hijau dengan pinggiran putih, layar tergulung di tiangnya, dan bendera merah;
  - keranjang tangkapan di haluan, dan tali tambat ke tiang pagar terakhir;
  - perahu naik turun satu piksel mengikuti ombak, dan bayangannya sendiri ada di bawah lambung.

Dua hal digambar langsung ke layar sesudah lapisan properti, tidak di lapisan itu:

- Perahu. Ia lebih dekat ke kamera daripada dermaga. Kalau masuk lapisan properti, air di bawahnya akan memantulkan
  dermaga dan semut, bukan perahunya.
- Pendar lampu. Kalau masuk lapisan properti, air akan memantulkannya sebagai gumpalan kuning yang padat.

## Tangkapan layar

Digambar dari `FishingScene` untuk tiap cahaya, lewat tes sementara yang tidak di-commit.

![Senja](img/96/dermaga-senja.png)

![Siang](img/96/dermaga-siang.png)

![Malam: lentera menyala](img/96/dermaga-malam.png)

![Malam yang hujan](img/96/dermaga-malam-hujan.png)

## Cara dicek

- Keenam cahaya (pagi, siang, senja, malam, hujan, malam yang hujan) dirender dan dibandingkan dengan mock 2.
- Tidak ada tes baru untuk posisi piksel properti, karena tes seperti itu hanya mengulang angka gambarnya.
  `EveryLightPaintsTheWholeScene` tetap mengecek bahwa setiap cahaya menggambar seluruh layar.
- Suite PlayMode penuh lulus 85 dari 85.

## Langkah berikutnya

- Pemain perlu mencoba sendiri transisi ombak, dorongan kamera, dan dermaga baru ini di game.
- PR untuk `feat/jetty-fishing` setelah review.
