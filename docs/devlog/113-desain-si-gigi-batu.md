# 113. Desain Si Gigi Batu

Tanggal: 2026-12-05

## Tujuan

Ini desain bagian C proyek 3. Kail kuningan Ayah dipasang lagi di joran Ayah dan membuka mitik laut dalam. Mitik
pertama adalah megalodon "Si Gigi Batu". Belum ada kode game yang ditulis di langkah ini. Hasilnya dua mock yang
disetujui Praffi, satu dokumen desain, dan keputusan yang dicatat di `GAME-CONTEXT.md`.

## Yang dikerjakan

- **Memasang kail** (mock `docs/superpowers/specs/2026-12-05-deep-sea-hook-mock.html`). Ada empat opsi: A sekali
  pasang dengan satu momen, B baris "Kail" di kotak pancing, C otomatis, dan D perahu ke tempat baru. Opsi D dibuang.
  Praffi memilih A: kartu "Kail kuningan dipasang" muncul, Arlo bilang bahwa dengan kail itu Ayah dulu sampai ke laut
  dalam, dan sesudahnya slot joran Ayah membawa kail kecil.
- **Gambar Si Gigi Batu.** Gambar pertama saya ditolak karena warnanya terlalu pucat, ada dither dan noise, dan
  bentuknya tidak seperti hiu. Atas permintaan Praffi, Gemini Neon menggambarnya dari kode, di atas capture game yang
  asli (320 × 180 piksel).
  - Gambar pertama Neon masih terlalu kasar, jadi saya rapikan.
  - Mulutnya dua kali terlihat aneh. Neon menemukan sebabnya: mulut digambar dari depan, padahal kepalanya miring 3/4.
    Neon lalu membangun ulang mulutnya, dengan lengkung gigi belakang yang terpisah dan rahang bawah yang jelas.
  - Lima momen lain lalu digambar Neon dengan palet yang sama: sirip robek, napas tertahan, tatapan (dua gambar), dan
    pergi.
- **Mock pertemuan** (`docs/superpowers/specs/2026-12-05-si-gigi-batu-mock.html`). Isinya enam momen dengan
  subtitle Arlo, usulan aturan, dan tambahan gigi yang patah di tiang dermaga. Praffi menyetujui semuanya.
- **Skrip gambar Neon disimpan di repo** (`docs/superpowers/specs/2026-12-05-si-gigi-batu-art/`), supaya builder bisa
  memindahkannya ke `game/ArtSource/` dan mengecek hasilnya. Kalau skripnya dijalankan ulang, hasilnya sama persis
  dengan gambar yang disetujui, byte demi byte.
- **Dokumen desain** (`docs/superpowers/specs/2026-12-05-si-gigi-batu-design.md`). Isinya aturan, alur pertemuan,
  gambar, kalimat dalam bahasa Inggris dan Indonesia, cara mengecek, dan empat potongan kerja. Seorang reviewer
  membacanya sebagai builder dan mengajukan empat pertanyaan.

| Rahang naik | Tatapan |
|---|---|
| ![Rahang Si Gigi Batu naik di samping dermaga](../superpowers/specs/2026-12-05-si-gigi-batu-art/neon-rise-2.png) | ![Matanya memenuhi layar](../superpowers/specs/2026-12-05-si-gigi-batu-art/neon-gaze.png) |

## Keputusan kecil

- **Dia hanya datang dari senja sampai malam.** Ini jawaban Praffi atas pertanyaan reviewer. Semua gambar yang
  disetujui adalah adegan malam yang diterangi lampu dermaga, dan lampu itu baru menyala mulai senja. Kisah Arlo
  sekarang menyebut "dari senja sampai malam".
- **Kail dipasang di fishing view, setelah pelampung mendarat**, bukan saat kotak pancing ditutup. Kenangan ke-5
  sudah memilihkan joran Ayah, jadi pemain bisa tidak pernah membuka kotak pancing lagi. Keputusan kail di
  `GAME-CONTEXT.md` sudah saya ubah supaya cocok.
- **Lampu itu milik dermaga, bukan milik Arlo.** Lampu tetap meredup jadi bara saat napas tertahan, ada Arlo atau
  tidak.
- **Untuk ikan biasa, ikan utuh dihitung sebagai cacing.** Dengan begitu ikan utuh tidak bisa jadi umpan terbaik
  untuk mengumpulkan ikan ★.
- **Halaman Legenda dan gigi di tiang belum punya gambar yang disetujui.** Potongan keempat dimulai dengan mock untuk
  Praffi.

## Cara dicek

- Kedua mock dibuka dan disetujui Praffi bagian demi bagian.
- Skrip Neon dijalankan ulang dari folder repo, dan ketujuh gambarnya sama dengan yang disetujui (`cmp`).
- Reviewer membaca dokumen desain sebagai builder dan mencocokkannya dengan kode. Ada empat pertanyaan: tiga saya
  putuskan sendiri, dan satu dijawab Praffi.
