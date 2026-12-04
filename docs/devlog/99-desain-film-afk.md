# 99. Desain film AFK: mock, shot bawah air, dan dokumen desain

Tanggal: 2026-12-04

## Tujuan

Sisa proyek 2 memancing adalah AFK sinematik. Saat Satria tertidur di dermaga, tampilan memancing berubah menjadi film
yang enak ditonton. Langkah ini membuat mock, menyetujui tampilannya bersama Praffi, lalu menulis dokumen desainnya.
Belum ada kode game yang berubah.

## Yang dikerjakan

- **Mock film AFK** (`docs/superpowers/specs/2026-12-04-afk-cinematic-mock.html`).
  - Mock ini memakai rekaman asli dari game: 20 detik saat Satria tertidur dan joran menangkap ikan sendiri, di senja
    dan malam. Di atas rekaman itu, sutradara di canvas memilih shot, menambah letterbox, caption, dan subtitle
    tangkapan.
  - Ronde 1 terasa "ada yang kurang". Ronde 2 menambah empat hal: fokus dan kedalaman, warna film, gerak pelan dengan
    dissolve, dan zoom maksimal 2x. Praffi memilih keempatnya dan kamera A (dorongan halus).
  - Sudut kamera 3D tidak mungkin, karena sprite dunia digambar untuk satu sudut kamera saja. Jadi sutradara hanya
    meng-crop, menggeser, dan memperbesar gambar 320x180.
- **Mock shot bawah air** (`docs/superpowers/specs/2026-12-04-underwater-shot-mock.html`).
  - Ikan mendekat, mengitari umpan, menggigit kecil dua kali, lalu menyambar. Setelah itu film dipotong kembali ke
    permukaan saat ikan diangkat.
  - Semua digambar per piksel utuh: tiang dermaga yang basah di bawah air, berkas cahaya, dasar pasir, rumput laut, dan
    plankton yang menyala di malam hari.
  - Animasi sambaran sempat terasa aneh, karena kail tidak berada di mulut ikan dan ikan naik dengan kaku. Gerakannya
    ditulis ulang: ikan terkait, berbalik, kabur sambil menggeleng, lalu ditarik naik kepala lebih dulu, dan kamera
    mengikutinya. Praffi menyetujuinya.
- **Dokumen desain** (`docs/superpowers/specs/2026-12-04-afk-cinematic-design.md`).
  - Dibangun dengan efek di CPU dan lapisan UI, bukan shader. Crop lewat `uvRect`. Fokus dibuat dari gambar kabur di
    bawah dan gambar tajam di atasnya, yang hanya tampil di satu pita (`RectMask2D` dengan tepi lembut).
  - Reviewer (builder check) membaca dokumen dan bertanya dua hal:
    - Kalau Satria bangun sebelum sambaran, shot bawah air dibatalkan dan ikan diacak ulang dengan peluang normal.
      Kalau bangun saat sambaran, Satria langsung menarik ikan itu di bar.
    - Seberapa sering ke bawah air: Praffi memilih selang-seling, mulai dari lemparan pertama tiap film.
- **`GAME-CONTEXT.md`.** Keputusan film AFK, shot bawah air, pengecualian `ART.md` untuk efek film (blur, warna,
  vignette, grain hanya di film AFK), dan langit senja ke malam yang menunggu proyek 3.

## Cara dicek

- Kedua mock dibuka di browser dan disetujui Praffi.
- Dokumen desain dibaca reviewer terpisah, lalu disetujui Praffi.
- Langkah berikutnya adalah rencana implementasi, lalu tes yang ditulis lebih dulu sebelum kodenya.
