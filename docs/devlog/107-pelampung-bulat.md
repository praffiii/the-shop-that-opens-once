# 107. Pelampung bulat merah-putih

Tanggal: 2026-12-05

## Tujuan

Praffi bilang pelampung merah-putih terlihat aneh: bentuknya seperti balok kecil. Dari empat pilihan yang digambar,
Praffi memilih D, yaitu pelampung bulat dengan antena pendek. Perubahan ini dikerjakan di PR sendiri, terpisah dari
Raja Muara.

## Yang dikerjakan

- **Gambar pelampung baru** (`ArtSource/fishing-view.js`). Ukurannya 7 x 9 piksel: merah di atas, putih di bawah,
  diberi cahaya dari kiri atas, dan ujung merah di atas antena pendek tempat senar diikat. Pelampung bulu dan labu
  tidak berubah. Ekspor sekarang memakai ukuran masing-masing pelampung, bukan 5 x 8 untuk semuanya.
- **Pelampung selalu di tengah titik jatuhnya** (`FishingScene.Float`). Dulu keempat tempat yang menggambar pelampung
  (di air, saat dilempar, di atas bar tarik, dan di film bawah air) memakai geseran tetap untuk ukuran 5 x 8. Sekarang
  semuanya lewat satu fungsi yang menaruh kolom tengah pelampung di titik jatuh dan kakinya satu baris di bawah garis
  air, berapa pun ukurannya. Ujung senar juga mengikuti tinggi pelampung, jadi senar tetap terikat di antena.

| Sebelum | Sesudah |
|---|---|
| ![Sebelum](img/107/sebelum.png) | ![Sesudah](img/107/sesudah.png) |

![Kotak pancing dengan pelampung baru](img/107/kotak-pancing.png)

## Keputusan kecil

- **Pelampung lain tetap 5 x 8.** Hanya merah-putih yang dikeluhkan, dan bulu serta labu sudah terbaca dengan jelas.
- **Kaki pelampung tetap di tempat yang sama.** Pelampung baru satu piksel lebih tinggi ke atas, jadi riak, senar, dan
  bar tarik tidak perlu digeser.

## Cara dicek

- `FishingTest.TheFloatStandsCentredOnWhereItLands` menggambar scene memancing dengan setiap pelampung, lalu
  memeriksa bahwa garis tepinya simetris di sekitar titik jatuh dan kakinya satu baris di bawah garis air. Test ini
  lulus dengan gambar lama. Setelah gambar diganti, test gagal (`Expected: 524, But was: 526`, pelampung bergeser satu
  piksel ke kanan). Setelah `Float` dipakai, test lulus lagi.
- Foto di atas diambil dengan tes capture sementara yang tidak di-commit.
