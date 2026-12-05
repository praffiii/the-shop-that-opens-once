# 105. Langit tampilan memancing di post-game

Tanggal: 2026-12-05

## Tujuan

Potongan ketiga bagian A dari post-game yang hidup. Tampilan memancing, dan film AFK di dalamnya, sekarang mengikuti
jam, cuaca, dan bulan post-game. Sebelumnya cahayanya dipilih sekali saat tampilan dibuka, jadi kalau Satria tertidur
saat senja, filmnya tetap senja selamanya. Desainnya ada di `docs/superpowers/specs/2026-12-04-living-postgame-design.md`
(bagian 2 dan 5 di mock) dan rencananya di `docs/superpowers/plans/2026-12-05-postgame-fishing-sky.md`.

## Yang dikerjakan

- **Cahaya ikut jam** (`Fishing/FishLight.cs`). Setiap frame, `FishLight.Now()` membangun cahaya dari fase, jam,
  cuaca, dan bulan.
  - Dalam menit terakhir sebuah fase, cahaya berbaur ke fase berikutnya. Palet bergerak dalam 16 langkah.
  - Matahari benar-benar turun ke laut dan tenggelam, bulan naik dari laut. Bintang, lentera dermaga, dan sorot
    mercusuar menyala di akhir pergantian dan padam di awalnya.
  - Awan atau garis awan yang hanya dimiliki satu cahaya melarut pelan, tidak muncul tiba-tiba.
  - Cache langit menyimpan hanya cahaya campuran yang terakhir, jadi sesi AFK yang panjang tidak menumpuk memori.
- **Caption film ikut berganti.** Cahaya campuran dibaca sebagai fase yang lebih dekat. Mulai setengah pergantian,
  caption film menjadi "Dermaga Arlo · Malam" dan muncul lagi (`UI/FilmLayers.cs`).
- **Bentuk bulan.** Bulan digambar sesuai harinya, dari bulan baru (0) sampai purnama (4). Saat membesar, sisi kanan
  yang terang. Lingkar cahaya dan jalur cahaya bulan di laut ikut besar bagian yang terang. Saat bulan baru tidak ada
  bulan dan jalurnya, langit sedikit lebih gelap, dan bintangnya lebih banyak. Malam di chapter cerita tetap purnama.
- **Cuaca di laut.**
  - Berawan: lapisan awan hujan menutup langit, tanpa matahari, bulan, jalur cahaya, atau bintang.
  - Gerimis: cahaya hujan seperti Night 4.
  - Badai: cahaya hujan yang lebih gelap, tetes hujan dua kali lebih banyak dan lebih panjang, ombak lebih tinggi dan
    kasar, dan kilat yang menyala di dalam gambar tampilan memancing (`Lightning.Glare`). Kilasan layar dunia ada di
    bawah tampilan ini, jadi tanpa itu kilat tidak terlihat saat memancing.
  - Kabut: selubung yang penuh di cakrawala, menipis ke atas langit, dan hilang di air dekat dermaga, dengan lapisan
    tebal yang hanyut pelan.
- **Arlo menunggu Satria selesai memancing** (`Core/Main.cs`). Kalau fase berganti saat tampilan memancing terbuka,
  orang-orang di tempat itu baru berganti setelah tampilan ditutup. Sebelumnya Arlo berjalan pergi di dunia, padahal
  dia masih digambar di samping Satria di tampilan memancing.

| Senja | Pertengahan pergantian | Malam |
|---|---|---|
| ![Senja](img/105/senja.png) | ![Senja ke malam](img/105/senja-ke-malam.png) | ![Malam](img/105/malam.png) |

![Delapan bentuk bulan, dari bulan baru sampai sabit tua](img/105/bulan.png)

| Berawan | Gerimis | Badai |
|---|---|---|
| ![Berawan](img/105/berawan.png) | ![Gerimis](img/105/gerimis.png) | ![Badai](img/105/badai.png) |

| Kilat | Kabut pagi | Kabut malam |
|---|---|---|
| ![Kilat](img/105/kilat.png) | ![Kabut](img/105/kabut.png) | ![Kabut malam](img/105/kabut-malam.png) |

## Keputusan kecil

- **Berawan dibuat dari cahaya yang sudah ada.** Tidak ada palet baru. Cahaya berawan adalah cahaya fase yang dibaurkan
  setengah ke cahaya hujan, dengan lapisan awan dan awan dari cahaya hujan, tanpa matahari, bulan, atau hujan.
- **Tes post-game mulai di hari cerah.** Cuaca diacak per hari, jadi tes yang memakai hari acak kadang mendapat hari
  berawan dan gagal. Harness tes sekarang memakai seed yang hari 9 sampai 11-nya cerah.
- **Dibandingkan dengan mock, lalu diperbaiki tiga hal.** Versi pertama membuat awan berawan tampak kotak-kotak karena
  setengah larut, badai sama terangnya dengan gerimis, dan gumpalan kabut terlihat seperti garis miring. Sekarang awan
  berawan utuh, badai bergeser ke biru gelap seperti di mock, dan kabut hanyut dalam lapisan mendatar dengan warna
  lebih gelap saat langit gelap.
- **Pergantian orang ditunda, bukan dibatalkan.** Setelah tampilan memancing ditutup, `Place.Turn` dijalankan sekali
  dan membandingkan dengan fase saat itu, jadi Arlo langsung berjalan ke tempat fase barunya.

## Cara dicek

- `FishingSkyTest` (9 tes), masing-masing gagal dulu lalu lulus:
  - `HalfwayThroughATurnTheLightLiesBetween` dan `TheSunSetsIntoTheSea`: warna di tengah pergantian berada di antara
    dua fase, dan matahari sudah di bawah cakrawala pada tiga perempat pergantian.
  - `TheViewTurnsWithTheClock` dan `TheFilmsCaptionTurnsWithTheLight`: tampilan yang terbuka ikut berganti, dan caption
    film muncul lagi dengan tulisan malam. Test caption gagal tanpa perbaikan di `FilmLayers`.
  - `TheMoonWaxesAndWanes` dan `ANewMoonSkyIsDarkerAndStarrier`: jumlah piksel bulan yang terang naik sampai purnama
    lalu turun, dan bulan baru lebih gelap dengan bintang lebih banyak.
  - `ACloudyDayHidesTheSun`, `AStormRainsHarderOnARougherSea`, dan `FogHidesTheHorizon`. Kilat dan kabut dicek dengan
    mutasi: kalau gambarnya dimatikan, kedua test gagal.
- `PostGameClockTest.ArloWaitsTillSatriaStopsFishing` gagal dulu (Arlo sudah berganti ke "tend" saat tampilan terbuka),
  lalu lulus.
- Foto di atas diambil dengan tes capture sementara yang tidak di-commit, lalu dibandingkan dengan mock.
