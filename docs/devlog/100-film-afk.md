# 100. Film AFK: tidur Satria diputar sebagai film, dan ikan yang dilihat dari bawah air

Tanggal: 2026-12-04

## Tujuan

Membangun film AFK sesuai desain di devlog 99. Saat Satria tertidur di dermaga, tampilan memancing berubah menjadi
film: sutradara otomatis memotong gambar menjadi shot, ada letterbox, caption, subtitle, fokus, dan warna film. Setiap
lemparan kedua (mulai dari lemparan pertama tiap film) diperlihatkan dari bawah air sebelum ikan menggigit.

![Film AFK di senja: shot Satria tidur, dengan letterbox dan fokus](img/100/film-senja-tidur.png)

## Yang dikerjakan

- **Garis waktu bawah air** (`Underwater.cs`). Ikan mendekat (2,6 detik), mengitari umpan (1 detik), menggigit kecil
  dua kali, lalu menyambar (1,7 detik): menerjang, kabur sambil menggeleng, lalu ditarik naik kepala lebih dulu. Posisi,
  arah dan sudut ikan dihitung dari waktu saja, sama seperti di mock.
- **Sutradara film** (`FishingFilm.cs`). Kelas biasa tanpa objek Unity, sehingga bisa dites langsung.
  - Shot lebar 2 detik, lalu shot yang ditahan 5 detik dan dissolve 0,75 detik: tidur, Arlo, langit, pantulan, pelampung.
    Urutannya berlanjut antarlemparan. Shot Arlo dilewati kalau Arlo tidak ada, dan langit dilewati saat hujan.
  - Cut keras saat gigitan dan setiap tahap tangkapan. Zoom tidak pernah lebih dari 2x, dan crop selalu di dalam gambar.
  - Film masuk dalam 1 detik dan keluar dalam sepertiga detik begitu tombol apa pun ditekan.
- **Palet bawah air untuk enam cahaya** (`fishing-view.js`, `view.json`, `FishLight.cs`). Senja dan malam memakai warna
  mock. Pagi, siang, hujan, dan hujan malam adalah palet baru.

  ![Palet bawah air: pagi, siang, senja, malam, hujan, hujan malam](img/100/palet-bawah-air.png)

- **Dermaga dari bawah air** (`FishingScene.Under.cs`). Digambar per piksel utuh dengan urutan gambar mock: langit di
  atas permukaan, bayangan dermaga, tiang yang basah, berkas cahaya, dasar pasir, batu, rumput laut, gelembung, dan
  plankton yang menyala di malam hari. Kail, cacing, dan ikan mengikuti garis waktu bawah air.
- **Warna film dan salinan kabur** (`FishingScene.cs`). Kontras, saturasi, dan glow lembut dihitung di CPU dengan tabel,
  tanpa alokasi memori per frame. Salinan kabur (box blur) dipakai di luar pita fokus.
- **Lapisan film** (`FilmLayers.cs`, `FishingView.cs`).
  - Dua rig: gambar kabur di bawah, dan gambar tajam di dalam pita fokus (`RectMask2D` dengan tepi lembut). Rig kedua
    hanya tampil saat dissolve.
  - Vignette, grain 12 fps, letterbox, caption ("Dermaga Arlo", waktu, dan malam ke berapa), dan subtitle untuk
    tangkapan dan kata-kata Arlo.
  - Rumus `uvRect` di dokumen desain ternyata terbalik secara vertikal, karena gambar memancing ditulis dari baris atas.
    Ini ketahuan dari rekaman, lalu diperbaiki dan dikunci dengan tes.
- **Lemparan bawah air** (`FishingView.Cast()`).
  - Di awal menunggu, lemparan bawah air mengacak waktu tunggu 8–14 detik dan ikannya sekaligus, karena ikan itu sudah
    terlihat sebelum menggigit.
  - Kalau Satria dibangunkan sebelum sambaran, kembali ke permukaan dan ikan diacak ulang saat gigitan dengan peluang
    normal. Kalau dibangunkan saat sambaran, Satria langsung menarik ikan yang sama di bar.
  - Lemparan di permukaan tetap memakai urutan acak yang sama seperti sebelumnya.

  ![Bawah air di senja: ikan mendekati umpan](img/100/bawah-air-senja.png)
  ![Bawah air di malam hari: sambaran, ikan ditarik naik](img/100/bawah-air-malam-sambaran.png)

## Cara dicek

- **Tes ditulis lebih dulu.** Tes baru: `UnderwaterTest` (6), `FishingFilmTest` (9), tes palet bawah air, tiga tes
  gambar bawah air dan warna film di `LivingFishTest`, tujuh tes lapisan film, dan tiga tes lemparan bawah air
  (`TheFirstDozingCastGoesUnderWater`, `WakingBeforeTheStrikeComesUp`, `WakingInTheStrikeReelsThatFish`).
  - Tes lemparan bawah air sempat dijalankan dengan properti kosong lebih dulu, dan ketiganya gagal karena alasan yang
    benar. `AfkLandsOnlyCommons` tetap lulus tanpa diubah.
- **Suite PlayMode penuh** dijalankan di editor lewat Unity MCP, karena editor sedang terbuka sehingga batch mode tidak
  bisa dipakai. Hasilnya 118 dari 118 lulus, termasuk `TheSceneFillsTheScreenUnderItsKeys` (tes 16:9 yang selalu gagal
  di batch mode karena layarnya 640x480). Setelah satu tes diubah, grup `FishingTest` dijalankan lagi (28 dari 28), lalu suite penuh di head terakhir: 118
  dari 118.
- **Review akhir** oleh reviewer terpisah: tidak ada temuan Critical atau Important. Temuan kecil dicatat untuk
  dikerjakan nanti, antara lain jendela sambaran tanpa margin (dalam simulasi, ikan lepas 1 dari 200.000 sambaran) dan
  satu alokasi array kecil per frame di lapisan film.
  - `TheFirstCastIsWoundUpOnTheJetty` sempat gagal sekali di satu run panjang, lalu lulus saat dijalankan sendiri dan
    berurutan. Tes ini bergantung pada waktu nyata gelombang, jadi dicatat sebagai tes yang kadang gagal.
- **Waktu per frame** diukur di editor (Release): tanpa film 8,3 ms, dengan film 10,8 ms. Tambahannya 2,4 ms (warna
  film sekitar 1,7 ms, salinan kabur sekitar 0,7 ms), sedikit di atas target 2 ms. Versi pertama warna film makan
  8,4 ms, lalu ditulis ulang dengan float dan tabel.
- **Rekaman dibandingkan dengan mock**, di senja dan malam, 12 fps: tidur → Arlo → bawah air (5,4 detik) → sambaran
  (1,7 detik) → ikan diangkat → tangkapan. Tampilannya cocok dengan mock round 2 dan mock bawah air.
  - Rekaman pertama ternyata berjalan 8 kali lebih cepat, karena `PostGameTest.Run` memasang `Time.timeScale = 8` untuk
    semua tes. Rekaman diulang dengan `timeScale` 1.
- **Palet baru** (pagi, siang, hujan, hujan malam) dikirim ke Praffi sebagai still, dan Praffi menyetujuinya. Praffi
  juga menerima tambahan 2,4 ms per frame, karena hanya terjadi saat Satria tidur.
