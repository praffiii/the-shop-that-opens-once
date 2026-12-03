# 94. Bar tangkap, panel wajah Satria, dan ikan yang hidup

Tanggal: 2026-12-03

## Tujuan

Mengganti cara menarik ikan yang lama (tarik-ulur tegangan) dengan bar tangkap vertikal, sesuai mock yang sudah
disetujui (`docs/superpowers/specs/2026-12-03-fishing-reel-mock.html`). Sekalian membuat momen memancing terasa hidup:
wajah Satria muncul sebagai panel komik, ikannya berenang dan melompat, dan Satria serta Arlo ikut bereaksi.

## Yang dikerjakan

- **Bar tangkap.** Setiap ikan yang gigitannya disambut ditarik lewat bar di sisi kanan layar. Tahan Spasi untuk
  menaikkan zona, lepas untuk menurunkannya. Meteran terisi selama ikan ada di dalam zona dan berkurang saat ikan
  keluar. Penuh berarti ikan didapat, kosong berarti lepas.
  - Ikan biasa: zona lebar, cepat didapat, dan tidak bisa lepas dalam empat detik pertama.
  - Ikan ★: zona lebih kecil, ikannya suka melesat ke ujung bar.
  - Aturan ikan mitos sudah ada di kode (zona khusus, peringatan sebelum menyentak). Ikannya sendiri baru muncul di
    proyek 3.
- **Panel wajah Satria.** Panel komik muncul di atas kepala Satria saat:
  - ikan menggigit (kaget);
  - dapat ikan baru (senang);
  - dapat ikan ★ (takjub);
  - ikan ★ lepas (kecewa).

  Ikan biasa yang sudah pernah tertangkap tidak memunculkan panel, supaya layar tidak ramai. Saat Satria tertidur,
  panel juga tidak muncul. Keempat wajah digambar dengan kode di `game/ArtSource/fishing-view.js`.
- **Ikan yang hidup.**
  - Bayangan ikan di bawah air bergerak mengikuti posisinya di bar dan meliuk saat berenang.
  - Ikan yang terkait sesekali melompat keluar dari air, lengkap dengan cipratan. Ikan ★ lebih sering dan lebih
    tinggi.
  - Saat diangkat, ikan tergantung dari mulutnya dan berayun seperti bandul, bukan lagi berputar per seperempat
    putaran.
  - Di tangan Satria, ikan menggelepar.
- **Satria dan Arlo bereaksi.**
  - Saat ikan keluar dari zona, Satria condong ke depan, terseret ke arah laut, dan berkeringat. Saat ikan di dalam
    zona, ia menahan sambil condong ke belakang.
  - Gigitan membuatnya tersentak, lalu ia mengangkat ikan dengan hentakan.
  - Debu mengepul di papan dermaga saat kakinya terseret.
  - Arlo kaget saat ikan ★ menggigit, menyemangati selama tarikan, lalu bersorak. Pose kaget Arlo baru ditambahkan di
    `chars.js`.
- Keputusan desainnya dicatat di `GAME-CONTEXT.md` dengan tanggal 2026-12-03.

## Masalah dan solusinya

- **Unity membeku saat seluruh tes dijalankan.**
  - Gejalanya: test grup per tugas semuanya lulus, tetapi suite penuh membuat editor macet. Sampel main thread
    menunjukkan satu `Update` yang tidak pernah selesai, berakhir di loop garis Bresenham.
  - Penyebabnya: saat tes berjalan, waktu dipercepat 8 kali, sehingga satu frame yang lambat bisa sepanjang beberapa
    detik. Pegas tubuh Satria yang kaku meledak menjadi `NaN` pada langkah sepanjang itu. Posisi tangannya berubah
    menjadi angka raksasa, dan garis joran dari tangan itu digambar sepanjang miliaran piksel setiap frame.
  - Perbaikannya: pegas dan ayunan ikan sekarang melangkah paling jauh 0,05 detik sekali, berapa pun panjang frame-nya.
    Tes `ALongHitchCannotThrowABodyOrAFishOffTheScreen` gagal dengan `NaN` sebelum perbaikan dan lulus sesudahnya.
    Setelah itu suite penuh lulus tanpa macet.
- **Gambar yang diputar meleset satu piksel.** Saat sprite diputar setengah lingkaran, piksel yang jatuh tepat di batas
  dua piksel bisa bergeser karena galat float. Koordinatnya sekarang digeser sedikit (1e-4) sebelum dicek. Tes
  `TurningHalfWayRoundMirrorsBothWays` menangkap kasus ini.
- **Panel lama bisa tertinggal.** Kalau pemain pergi saat panel kecewa masih tampil, panel itu muncul lagi ketika
  tampilan memancing dibuka kembali. Panel dan bar sekarang direset setiap tampilan dibuka. Tes
  `ALostStarLetsHimDownAndLeavingClearsIt` gagal kalau reset itu dihapus.

- **Jurnal dari build lain (temuan review akhir).** Kunci `fishing` yang JSON-nya valid tetapi berisi joran,
  pelampung, umpan, atau warna yang tidak dikenal build ini membuat game melempar error di setiap frame. Selain itu,
  satu nama umpan yang tidak dikenal saja sudah cukup untuk mengosongkan seluruh jurnal. Sekarang nilai yang tidak
  dikenal dibuang satu per satu, tangkapan lain tetap tersimpan, dan perlengkapan kembali ke perlengkapan awal. Tes
  `AJournalFromAnotherBuildKeepsWhatItKnows` gagal sebelum perbaikan dan lulus sesudahnya. Ini penting untuk proyek 3,
  karena di sana ada joran Daniel.
- **Garis tanpa batas (tindak lanjut review).** `Pixmap.Line` dulu menelusuri garis piksel demi piksel berapa pun
  panjangnya, jadi satu ujung bernilai raksasa (misalnya `NaN` yang dibulatkan) bisa membuat editor macet lagi.
  Sekarang garis yang ujungnya jauh di luar gambar dipotong dulu ke batas di sekeliling gambar. Garis di dekat gambar
  tidak berubah. Tes `ALineFromFarOffTheScreenIsCutNotWalked` butuh hampir 2 detik sebelum perbaikan dan lulus
  sesudahnya.
- **Gigitan yang termakan frame lambat (tindak lanjut review).** Jendela 1,5 detik untuk menyambut gigitan dulu
  dihitung dengan `deltaTime` mentah, jadi satu frame yang tersendat bisa menghabiskannya sebelum pemain sempat
  menekan Spasi. Sekarang setiap frame memotong jendela itu paling banyak 0,05 detik. Tes `AHitchDoesNotEatTheBite`
  gagal sebelum perbaikan (ikannya sudah pergi) dan lulus sesudahnya.

## Tangkapan layar

![Gigitan di senja hari: panel kaget Satria](img/94/gigitan-kaget.png)

![Bar tangkap untuk ikan biasa](img/94/bar-ikan-biasa.png)

![Ikan tergantung di tali, berayun saat diangkat](img/94/ikan-tergantung.png)

![Ikan baru: panel senang dan tag BARU!](img/94/ikan-baru-senang.png)

![Ikan ★ menggigit di malam hari](img/94/gigitan-langka-malam.png)

![Bar tangkap untuk ikan ★, zonanya lebih kecil](img/94/bar-ikan-langka.png)

![Ikan ★ didapat: panel takjub](img/94/ikan-langka-takjub.png)

![Hujan: ikan ★ melompat saat meteran hampir habis](img/94/hujan-ikan-melompat.png)

![Ikan ★ lepas: panel kecewa](img/94/hujan-lepas-kecewa.png)

![Satria tertidur di malam yang hujan](img/94/tertidur.png)

![Joran mendapat ikan biasa sendiri saat Satria tidur](img/94/tangkapan-saat-tidur.png)

## Cara dicek

- Seluruh tes PlayMode lulus, 82 dari 82, termasuk tes semua malam dan playthrough.
  - Satu kali suite penuh gagal di dua tes `FishingTest`: `ALostStarLetsHimDownAndLeavingClearsIt` dan
    `FishingLeavesTheStoryAlone`. Pada keduanya ikan yang menggigit bukan ikan yang diminta tes.
  - Tanpa perubahan kode, grup `FishingTest` lulus 13 dari 13, dan dua kali suite penuh berikutnya lulus 82 dari 82.
  - Penyebabnya belum ketemu, jadi dicatat sebagai tes yang kadang gagal.
- Tes baru:
  - `ReelBarTest`: aturan bar tangkap, 9 tes;
  - `LivingFishTest`: sprite yang diputar dan dibengkokkan, ayunan ikan, pegas, pose Arlo, Satria yang condong, dan
    frame yang lambat, dan garis dari luar layar, 9 tes;
  - tes panel dan bar di `FishingTest` dan `FishArtTest`.
- Dicek langsung lewat tes sementara yang menyimpan tangkapan layar dan tidak di-commit:
  - senja: satu ikan biasa sampai kartunya;
  - malam: satu ikan ★ sampai kartunya;
  - hujan: satu ikan ★ yang sengaja dilepas;
  - malam yang hujan: Satria tertidur dan tiga gigitan masuk tanpa panel wajah.

  Hasilnya dibandingkan dengan mock.

## Commit

- `feat(fishing): a catch bar's rules for commons, ★ fish and mythics`
- `feat(fishing): every answered fish is reeled on a catch bar instead of a tug-of-war`
- `feat(fishing): a comic panel of Satria's face marks the bite, a new fish, a ★ catch and a ★ lost`
- `feat(fishing): the fish swims, leaps, swings on the line and flops in Satria's hand`
- `feat(fishing): Satria and Arlo lean, stagger and cheer with the fish`
- `fix(fishing): a slow frame no longer throws Satria's body or the hooked fish to NaN and freezes the editor`
- `docs(devlog): the catch bar, Satria's face panels and a living fish`
- `fix(fishing): a journal from another build keeps its catches and falls back on tackle this build lacks`
- `fix(fishing): a line with a runaway end is cut to a margin round the picture instead of walked pixel by pixel`
- `fix(fishing): a frame hitch no longer eats the bite's window`

## Langkah berikutnya

Proyek 3: ikan mitos. Aturan barnya sudah ada (zona khusus dan peringatan sebelum menyentak), tetapi ikannya,
kemunculannya dari laut, dan reaksi besar Satria dan Arlo seperti di mock belum dibuat. Dari enam catatan kecil review akhir,
dua sudah dikerjakan (batas `Pixmap.Line` dan jendela gigitan). Empat sisanya masih ditunda:
- tes untuk tombol J saat ikan sedang ditarik;
- tata letak ulang saat ukuran layar berubah;
- satu kalimat di `GAME-CONTEXT.md` tentang tombol J yang bertentangan dengan kode;
- alokasi memori di setiap frame.
