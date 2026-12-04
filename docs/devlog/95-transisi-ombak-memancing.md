# 95. Lemparan pertama di dermaga dan transisi ombak

Tanggal: 2026-12-04

## Tujuan

Animasi masuk dan keluar dari tampilan memancing sebelumnya terasa jelek: dermaga hanya memudar ke tampilan samping
sementara kamera bergeser ke laut. Setelah riset cara game populer menangani perpindahan seperti ini, kami membuat dua
mock dan memilih dari hasil yang benar-benar terlihat saat diputar:

- `docs/superpowers/specs/2026-12-04-cut-on-cast-mock.html`: varian B, ombak busa yang menutup pergantian, dipilih.
  Varian A (potong langsung saat melempar) terlihat seperti patah, karena dunia HD-2D dan tampilan samping berbeda
  gaya, sudut, dan skala sekaligus.
- `docs/superpowers/specs/2026-12-04-transition-zoom-mock.html`: Z2, dorongan kamera yang pelan dan terus berjalan,
  dipilih.

## Yang dikerjakan

- **Lemparan pertama diancang-ancang di dermaga.**
  - Satria mengeluarkan joran di ujung dermaga dan menghadap ke laut.
  - Kamera mulai mendorong pelan ke arahnya: sekitar 1,6 detik sampai kira-kira 70% jarak semula. Gerakannya pelan di
    awal dan di akhir, dan tidak berhenti sampai lemparan.
  - Tahan Spasi atau tombol mouse untuk mengayun joran ke belakang bahu, lalu lepas untuk melempar. Makin lama ditahan,
    makin jauh lemparannya, sama seperti lemparan di tampilan memancing.
  - Tombol E tetap untuk tas, jadi gerakan ini memakai Spasi atau mouse.
  - Joran di dunia digambar dengan kode yang sama dengan tampilan memancing (panjang, warna batang, dan buku-bukunya
    sama), sehingga terbaca sebagai joran yang sama.
- **Ombak masuk.**
  - Begitu joran dilepas, ombak busa menyapu dari kiri ke kanan, searah lemparan, dalam sekitar seperempat detik.
  - Tampilan memancing muncul di belakang ombak pada ketukan pelampung yang sedang terbang. Pemain langsung melihat
    lemparannya mendarat, tanpa layar krem di antaranya.
  - Ombak berjalan di jam ketukan tampilan memancing, jadi selalu selesai sebelum pelampung mendarat.
- **Keluar.**
  - Esc saat tidak ada ikan di tali: Satria mengangkat joran ke bahu, lalu ombak menyapu balik dari kanan ke kiri dan
    dermaga muncul di belakangnya.
  - Satria bisa langsung berjalan. Kamera mundur pelan ke jarak semula selama 0,8 detik, dan joran disimpan setelah itu
    atau begitu ia melangkah.
  - Esc sebelum melempar: joran disimpan dan tampilan memancing tidak dibuka.
- Keputusan ini dicatat di `GAME-CONTEXT.md` dengan tanggal 2026-12-04, termasuk properti dermaga dari mock 2 yang
  menjadi langkah berikutnya.

## Masalah dan solusinya

- **Ombak tidak terlihat saat frame tersendat.** Ombak hanya 0,26 detik, jadi satu frame lambat bisa menghabiskannya
  sebelum sempat tergambar, dan pergantiannya jadi patah lagi. Sekarang ombak maju paling banyak 1/30 detik per frame.
  Satu frame lambat hanya memperlambatnya, tidak melewatinya. Tes `LeavingSweepsBackAndSatriaWalksAtOnce` gagal di
  grup `FishingTest` sebelum perbaikan ini, saat editor tidak fokus dan frame-nya lambat.
- **Tombol tampil saat ombak masih lewat.** Saat tes, waktu dipercepat 100 kali, dan pelampung sempat mendarat
  sementara ombak masih di layar. Akibatnya kartu tombol tersembunyi saat tes mengeceknya. Ombak masuk sekarang maju
  di jam ketukan yang sama dengan pelampung, jadi selesai lebih dulu dalam kecepatan berapa pun. Tes
  `TheSceneFillsTheScreenUnderItsKeys` menangkap kasus ini.
- **Frame pertama abu-abu.** Tangkapan layar dari game menunjukkan tekstur kosong (abu-abu) di frame pertama tampilan
  memancing, sebelum frame itu sempat digambar. Sekarang tampilan menggambar dirinya sekali saat dibuka, dalam
  keadaan bening, sebelum frame pertama. Tes `TheFirstCastIsWoundUpOnTheJetty` mengecek bahwa tampilan dibuka dengan
  semua piksel bening. Tes ini gagal sebelum perbaikan (0 piksel bening) dan lulus sesudahnya.
- **Wajah yang tertinggal saat tertidur.** Lemparan pertama sekarang selalu dilakukan Satria yang terjaga. Jadi saat
  pemain meninggalkan game, wajah dari gigitan pertama yang tidak disambut bisa masih tampil ketika Satria mulai
  tertidur. Sekarang wajah itu hilang saat ia tertidur. `AfkLandsOnlyCommons` mengecek tidak ada wajah selama tidur.

## Tangkapan layar

Diambil dari game yang berjalan, lewat tes sementara yang tidak di-commit.

![Joran keluar di ujung dermaga](img/95/joran-keluar.png)

![Kamera sudah mendorong, joran diayun ke belakang bahu](img/95/ancang-ancang.png)

![Ombak masuk menyapu dari kiri](img/95/ombak-masuk-1.png)

![Tampilan memancing di belakang ombak, pelampung terbang](img/95/ombak-masuk-2.png)

![Pergi: ombak menyapu balik dari kanan](img/95/ombak-keluar-1.png)

![Dermaga kembali di belakang ombak](img/95/ombak-keluar-2.png)

## Cara dicek

- Tes baru dan tes yang diubah di `FishingTest`:
  - `AWaveSweepsBetweenTheJettyAndTheView`: arah ombak masuk dan keluar, busanya, dan keadaan di awal dan akhir;
  - `TheFirstCastIsWoundUpOnTheJetty`: joran di dunia, kamera mendorong, view dibuka bening pada ketukan pelampung
    terbang, ombak terlihat, dan tanpa tirai krem;
  - `LeavingSweepsBackAndSatriaWalksAtOnce`: ombak balik, Satria bebas berjalan, dan kamera mundur sesudahnya;
  - `EscBeforeTheCastPutsTheRodAway`.
- Grup `FishingTest` dan `BookTest` lulus 21 dari 21. Suite PlayMode penuh lulus 85 dari 85.
- Satu kali grup gagal di `ALostStarLetsHimDownAndLeavingClearsIt`: ikannya malah tertangkap, padahal tes menjauhkan
  zona dari ikan. Tes itu lulus sendiri, lalu grup `FishingTest` lulus 16 dari 16. Bar tangkap memakai angka acak
  tanpa seed, jadi kasus ini dicatat sebagai tes yang kadang gagal, bersama catatan di devlog 94.

## Langkah berikutnya

- Properti dermaga dari mock 2 di tampilan memancing: papan yang lebih pucat, tiang dengan tali yang melengkung,
  tiang lentera di ujung, peti ikan, dan perahu hijau yang ditambat.
- Pemain perlu mencoba sendiri rasa dorongan kamera dan panjang ombak, lalu angkanya disetel kalau perlu.
