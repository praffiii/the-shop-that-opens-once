# 108. Desain Raja Muara: mock B, naskah kenangan, dan dokumen desain

Tanggal: 2026-12-05

## Tujuan

Bagian B dari proyek 3 adalah Raja Muara, mythic pertama di post-game. Ikan tua penjaga muara ini membawa kail
kuningan Daniel di bibirnya selama dua puluh tahun. Langkah ini membuat mock, menyetujui pilihan dan naskahnya bersama
Praffi, lalu menulis dokumen desainnya. Belum ada kode game yang berubah.

## Yang dikerjakan

- **Mock B** (`docs/superpowers/specs/2026-12-05-raja-muara-mock.html`). Gambar dasarnya diambil dari game: tampilan
  memancing malam, kotak pancing, tas, ruang keluarga, dan layar judul. Di atasnya digambar lima bagian:
  - kenangan Arlo, satu per hari, di kotak dialog di atas tampilan memancing;
  - joran tua Ayah di kotak pancing;
  - Raja Muara naik: laut menahan napas, gigitan, tarik bersama Arlo, Raja Muara menatap, dan kail melayang ke tangan
    Satria (adegan 16 detik yang bisa diputar);
  - kail kuningan di tas (tiga sisi, sisi huruf D membuka foto kenangan sepia), di rumah, dan di layar judul;
  - Raja Muara sebagai teman yang kadang lewat di bawah dermaga.
- **Pilihan Praffi.** Semua usulan diterima. Arlo bercerita saat memancing (A), dan kalau tarikan gagal Raja Muara
  pergi dan bisa datang lagi di malam cerah lain (A).
- **Naskah oleh Neon.** Praffi minta naskah kenangan ditulis ulang oleh Neon (Antigravity Gemini 4 Neon) supaya lebih
  manusiawi. Setiap kenangan bertumpu pada satu momen kecil, seperti serbuk kuningan di lengan baju Daniel, sepatunya
  yang menyembul dari kolong bangku perahu, atau sandal rumah di malam Satria lahir. Saya memeriksanya dan mengubah tiga
  hal:
  - gudang garam menjadi gudang perahu, karena gudang garam milik pekerja garam dan namanya mirip merek rokok;
  - alasan joran disimpan, karena di tahun 1952 Satria baru sekitar 8 tahun;
  - kalimat saat gagal dibuat lebih jelas.

  Praffi menyetujui naskahnya.
- **Dokumen desain** (`docs/superpowers/specs/2026-12-05-raja-muara-design.md`).
  - Progres memancing (kenangan, joran, mythic yang sudah ditemui) disimpan di `Catches`, sama seperti jurnal ikan,
    jadi tetap ada setelah New Game.
  - Aturannya ada di `Fishing/RajaMuara.cs`, sebagai fungsi murni.
  - `FishingView.Cast` bercabang ke langkah kenangan atau jalur mythic. Jam, kotak dialog, bar tarik, dan kartu
    tangkapan dipakai ulang.
  - Dibangun dalam empat potongan: kenangan dan joran, Raja Muara naik, kail kuningan, lalu Raja Muara sebagai teman.

## Keputusan kecil

Seorang reviewer membaca dokumen ini sebagai builder dan mengajukan tiga pertanyaan. Saya memutuskannya sendiri:

- **Raja Muara menggigit di lemparan mana pun** setelah semua syarat terpenuhi, bukan hanya gigitan pertama sesi.
  Pemain yang memancing dari senja sampai malam tetap bisa bertemu dengannya tanpa meninggalkan dermaga.
- **"Malam cerah" adalah langit yang terlihat**, bukan cuaca hari itu. Malam di hari berkabut, setelah kabutnya
  hilang, juga dihitung cerah.
- **Kenangan tidak bisa ditinggal di tengah.** Esc menunggu sampai kalimat terakhir. Reviewer juga menemukan bahwa kotak
  dialog di atas tampilan memancing belum menerima tombol, karena tampilan memancing mengambil semua input lebih dulu.
  Dokumen sekarang mencatat bahwa input harus diteruskan ke kotak dialog.

## Cara dicek

- Mock dicek dengan screenshot Chrome headless di beberapa detik (`?t=`), dan setiap bagian dibandingkan dengan game.
- Klaim di dokumen desain dicocokkan dengan kode oleh reviewer yang terpisah.
