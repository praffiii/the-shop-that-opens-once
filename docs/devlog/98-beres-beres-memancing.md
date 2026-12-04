# 98. Beres-beres memancing: tes yang kadang gagal dan empat catatan kecil

Tanggal: 2026-12-04

## Tujuan

Setelah PR memancing di-merge, masih ada beberapa hal kecil yang tertunda. Ada satu tes yang kadang gagal, yaitu
`ALostStarLetsHimDownAndLeavingClearsIt` (devlog 94 dan 95). Ada juga empat catatan kecil dari review akhir di devlog 94.

## Yang dikerjakan

- **Tes yang kadang gagal.**
  - Penyebabnya bukan bug di game. Gerakan ikan di bar tangkap memakai angka acak tanpa seed, dan panjang tiap frame
    di editor tidak pernah sama. Akibatnya, ikan kadang lewat di zona cukup lama sampai tertangkap, padahal tes
    sedang menjauhkan zona darinya.
  - Bar tangkap disimulasikan dengan Python, memakai cara tes menjauhkan zona. Dari 20.000 percobaan, ikan ★
    tertangkap sekitar 10%.
  - Sekarang tes memancing memakai seed tetap (`FishingView.Seed`). Tes ini juga memakai `Time.captureDeltaTime` 1/60
    detik, sehingga ikan bertarung dengan cara yang sama setiap kali tes dijalankan.
  - Game tetap memakai angka acak baru setiap kali memancing.
- **Ikan pertama yang diminta tes.**
  - Karena lemparan pertama sekarang otomatis, tes mengatur `NextBite` sebelum tampilan memancing terbuka, bukan
    sesudahnya.
  - Pada kecepatan tes (100 kali), gigitan pertama bisa datang sebelum tes sempat memilih ikannya. Inilah sebab
    "ikan yang menggigit bukan ikan yang diminta tes" di devlog 94.
- **Tombol J saat ikan di tali.** `EscWaitsForTheFish` sekarang juga menekan J saat ikan sedang ditarik, dan mengecek
  bahwa buku tidak terbuka.
- **Ukuran window berubah.** Buku dan tampilan memancing sekarang menata ulang dirinya begitu ukuran layar berubah.
  Sebelumnya, keduanya baru tertata benar setelah ditutup lalu dibuka lagi.
  - Kartu tombol tetap menampilkan K kalau tombol itu sedang tampil.
  - Gelembung kata-kata Arlo ikut pindah.
- **Kalimat J di `GAME-CONTEXT.md`.**
  - Keputusan lama bilang J membuka buku "di mana saja", termasuk di dermaga. Kodenya mengikuti keputusan yang lebih
    baru: J tidak bekerja di dalam tampilan memancing.
  - Keputusan lama sekarang ditandai sudah direvisi dan menunjuk ke keputusan buku.
- **Alokasi memori per frame.** Array kecil yang dibuat ulang setiap frame sekarang dibuat sekali saja. Array itu ada
  di pose lemparan, kaki serangga air, dan saat menyembunyikan tangkapan.

## Cara dicek

- Tes baru `AResizedWindowLaysTheBookOutAgain` dan `AResizedWindowLaysTheViewOutAgain`. Tanpa perbaikan, keduanya gagal:
  buku dan tampilan tetap di posisi untuk ukuran lama. Dengan perbaikan, keduanya lulus.
- Tes dijalankan lewat Unity batch mode, karena editor sedang tidak terbuka.
  - Grup `FishingTest`, `BookTest`, `ReelBarTest` dan `LivingFishTest` lulus 40 dari 41.
  - Satu-satunya yang gagal adalah `TheSceneFillsTheScreenUnderItsKeys`. Tes itu menganggap layarnya 16:9, sedangkan
    batch mode memakai layar 640x480. Di `main` tanpa perubahan ini, tes itu juga gagal dengan cara yang sama.
  - Suite PlayMode penuh lulus 86 dari 87, dengan tes 16:9 tadi sebagai satu-satunya yang gagal.
    `ALostStarLetsHimDownAndLeavingClearsIt` lulus di kedua kali jalan.
  - Di editor dengan Game view 16:9, tes itu lulus di suite penuh terakhir (85 dari 85, devlog 97). Di head ini belum
    dicek di editor.
- Tidak ada tes khusus untuk alokasi memori. Perubahannya hanya memindahkan array ke field `static readonly`.
