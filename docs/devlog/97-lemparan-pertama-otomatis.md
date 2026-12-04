# 97. Lemparan pertama langsung dari tombol Memancing

Tanggal: 2026-12-04

## Tujuan

Setelah mencoba transisi ombak (devlog 95), pemain merasa langkah menekan Spasi lagi di ujung dermaga berlebihan.
Memilih "Memancing" sudah berarti ingin memancing, jadi lemparan pertama sekarang langsung terjadi.

## Yang dikerjakan

- Begitu "Memancing" dipilih, Satria mengeluarkan joran, menahannya sebentar (0,3 detik), mengayunnya ke belakang bahu,
  lalu melempar sendiri. Totalnya sekitar satu detik, tanpa tombol apa pun.
- Kamera tetap mendorong pelan sepanjang satu detik itu dan sampai di sekitar 70% jaraknya tepat saat lemparan. Ombak
  busa lalu menyapu masuk seperti sebelumnya.
- Lemparan pertama selalu ke tengah laut. Jauh dekatnya lemparan tetap bisa diatur dengan menahan Spasi di tampilan
  memancing, mulai lemparan kedua.
- Esc selama ayunan masih membatalkan dan menyimpan joran, untuk jaga-jaga kalau salah pilih.
- Keputusan di `GAME-CONTEXT.md` diperbarui dengan tanggal 2026-12-04.

## Cara dicek

- `TheFirstCastIsWoundUpOnTheJetty` sekarang tidak menekan tombol apa pun dan menunggu tampilan memancing terbuka.
  Sebelum perubahan, tes ini gagal karena lemparannya masih menunggu Spasi. Sesudahnya lulus.
- Tes lain di `FishingTest` tidak lagi menekan Spasi untuk lemparan pertama.
- Pengecekan frame pertama di tes itu dilonggarkan dari "semua piksel bening" menjadi "lebih dari separuh bening".
  - Di suite penuh, tes kadang baru melihat tampilan terbuka satu frame kemudian, saat ombak sudah maju sedikit
    (52252 dari 57600 piksel bening).
  - Bug yang dijaga tes ini (tekstur abu-abu di frame pertama) memberi 0 piksel bening, jadi tetap tertangkap.
- Grup `FishingTest` dan `BookTest` lulus 21 dari 21. Suite PlayMode penuh lulus 85 dari 85.
