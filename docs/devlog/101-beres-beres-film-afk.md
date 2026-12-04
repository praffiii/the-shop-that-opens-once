# 101. Beres-beres film AFK: tujuh catatan kecil dari review akhir

Tanggal: 2026-12-04

## Tujuan

Setelah PR film AFK (#8) di-merge, masih ada tujuh catatan kecil dari review akhir di devlog 100. Langkah ini
membereskan enam di antaranya. Yang ketujuh, tambahan 2,4 ms per frame, sudah diterima Praffi dan tidak diubah.

## Yang dikerjakan

- **Sambaran di bawah air tidak bisa lepas.**
  - Sebelumnya, jendela sambaran sama panjang dengan sambarannya (1,7 detik). Jam jendela dan jam sambaran
    dijumlahkan terpisah, sehingga pembulatan float bisa membuat jendela habis satu frame lebih dulu. Dalam simulasi
    float32 dengan frame yang tidak rata, ikan lepas 1 dari 200.000 sambaran.
  - Sekarang, selama Satria masih tidur di sambaran bawah air, jendelanya tidak pernah habis. Ikan selalu naik begitu
    sambaran selesai. Kalau Satria bangun, gigitannya langsung dihitung terjawab seperti sebelumnya.
- **Lapisan film tidak lagi membuat sampah memori setiap frame.**
  - Daftar lapisan (vignette, grain, bar, caption, subtitle) sekarang dibuat sekali, bukan setiap frame.
  - Ternyata ada sumber yang lebih besar: `Mathf.Min` dengan tiga angka memakai overload `params`, yang membuat array
    baru setiap kali dipanggil. Sekarang dipecah menjadi dua `Mathf.Min`.
  - Dua aliran gelembung di bawah air juga sekarang array statis.
- **Keluar dari dermaga langsung memotong film.** Kalau Esc ditekan dua kali dengan cepat (bangun, lalu pergi), film
  masih memudar saat ombak kembali menyapu layar. Salinan kabur film menutupi dunia di belakang ombak sebagai warna
  gelap. Sekarang film dipotong begitu Satria mengangkat jorannya untuk pergi.
- **Shot langit benar-benar menengadah.** Matahari siang ada di tepi atas gambar, jadi kedua ujung gerakan kamera
  terpotong di tepi atas dan shot-nya diam. Sekarang gerakan berakhir paling tinggi di tepi atas gambar dan mulai 18
  piksel di bawahnya, untuk semua cahaya. Malam hari sekarang juga menengadah penuh 18 piksel, bukan hanya 7.
- **Tangkapan tetap terlihat saat Satria bangun.** Kalau Satria bangun di detik pertama tangkapan, baris tangkapan
  sebelumnya ikut hilang bersama subtitle film. Sekarang baris itu langsung naik di atas ikan seperti saat terjaga, dan
  kartu tombol K ikut muncul.
- **Tes yang lebih ketat.**
  - `AResizedWindowFitsTheFilm` sekarang membandingkan gambar dengan jendela itu sendiri (skala utuh dan di tengah),
    lalu mengecek bar dan lapisan kabur terhadap gambar.
  - `WakingBeforeTheStrikeComesUp` sekarang mengecek bahwa gigitan mengacak ikannya sendiri setelah Satria bangun.
  - `FishingFilmTest` memakai posisi matahari dan bulan yang sebenarnya untuk tiap cahaya.

## Cara dicek

- Tes baru gagal dulu, lalu lulus setelah perbaikan:
  - `TheSkyShotTilts`: "midday: the camera tilts up to the sky, Expected: greater than or equal to 15 But was: 0".
  - `LeavingCutsTheFilm`: "no film over the wave going back, Expected: 0 But was: 0.714".
  - `WakingInTheCatchShowsItsLine`: "awake, the catch's line rises over the fish, Expected: True But was: False".
  - `ShowingTheFilmAllocatesNothing` memakai constraint Unity `Is.Not.AllocatingGCMemory()`. Tes ini gagal untuk
    terjaga dan tidur sebelum perbaikan.
    - Versi pertama tes memakai `GC.GetAllocatedBytesForCurrentThread`, yang ternyata selalu 0 di Mono Unity.
    - Versi kedua menghitung kompilasi lambda (JIT) sebagai alokasi, jadi lambda-nya sekarang dipanggil sekali dulu.
    - Sumber alokasi saat tidur, `Mathf.Min` tiga angka, ditemukan dengan tes probe sementara yang tidak di-commit.
- Dua tes yang diperketat diuji dengan mutan:
  - re-fit saat ukuran window berubah dimatikan, dan `AResizedWindowFitsTheFilm` gagal ("Expected: 800 But was: 640");
  - ikan awal tidak dibuang saat bangun, dan `WakingBeforeTheStrikeComesUp` gagal ("Expected: sungut But was:
    tembang").
  - Setelah kodenya dikembalikan, keduanya lulus.
- Jendela sambaran tidak bisa diuji langsung di Unity, karena bug-nya hanya muncul pada urutan frame tertentu. Simulasi
  float32 kode lama: 1 dari 200.000 lepas. Kode baru tidak bisa lepas, karena jendelanya tidak habis selama Satria
  tidur.
- Suite PlayMode penuh di editor lewat Unity MCP (editor sedang terbuka, jadi batch mode tidak dipakai): 122 dari 122
  lulus.
