# 109. Kenangan Arlo dan joran tua Ayah

Tanggal: 2026-12-05

## Tujuan

Ini potongan pertama dari empat potongan Raja Muara (desain di
`docs/superpowers/specs/2026-12-05-raja-muara-design.md`, rencana di
`docs/superpowers/plans/2026-12-05-raja-muara-slice-1.md`). Di post-game, Arlo menceritakan lima kenangan tentang
Daniel saat Satria memancing di sebelahnya, satu kenangan per hari. Kenangan kelima memberi Satria joran tua Ayah.
Raja Muara sendiri baru muncul di potongan 2.

## Yang dikerjakan

- **Progres di jurnal memancing** (`Catches`). Ada tiga data baru: jumlah kenangan yang sudah diceritakan, hari
  kenangan terakhir, dan hari joran diberikan. Semuanya ikut disimpan di kunci `fishing`, jadi tetap ada setelah New
  Game, sama seperti catatan ikan. Kunci lama tanpa data ini terbaca sebagai nol. Kalau kunci menyimpan joran `ayah`
  padahal jorannya belum pernah diberikan, joran kembali ke bambu.
- **Aturan dan naskah** (`Fishing/RajaMuara.cs`). Kenangan muncul hanya di post-game, saat Arlo ada, Satria tidak
  tertidur, belum ada kenangan hari itu, dan belum lima kenangan diceritakan. Lima naskah Neon yang disetujui Praffi
  dimasukkan apa adanya, bahasa Inggris di kode dan Bahasa Indonesia di `id.json`.
- **Langkah kenangan di tampilan memancing** (`FishingView`). Setelah pelampung jatuh, Arlo bercerita lewat kotak
  dialog dengan potretnya. Satria duduk dan Arlo memakai pose bicara. Selama itu jam berhenti, tidak ada ikan yang
  datang, dan Esc menunggu sampai kenangan selesai. Kenangan baru dihitung setelah kalimat terakhirnya, jadi kalau game
  ditutup di tengah cerita, kenangan itu diulang utuh hari berikutnya. Sebelumnya tampilan memancing mengambil semua
  tombol, jadi kotak dialog di atasnya tidak bisa dilanjutkan. Sekarang tombol diberikan ke kotak dialog selama kotak
  itu terbuka.
- **Kartu joran.** Pada tanda `*` di kenangan kelima, kotak dialog ditutup dan sebuah kartu muncul di kanan atas,
  seperti di mock. Isinya ikon joran, judul "Joran tua Ayah", satu baris keterangan, dan baris emas "Masuk ke kotak
  pancing Arlo". Kartu itu menunggu Spasi atau klik. Joran sudah dimiliki sebelum kartu muncul, jadi joran tidak
  hilang kalau game ditutup saat kartu tampil, dan tidak diberikan dua kali. Potongan 2 akan memakai kartu yang sama
  untuk kail kuningan.
- **Joran Ayah.** Warnanya jati gelap dengan cincin kuningan, plus gulungan kuningan kecil 2 x 2 dekat pegangan.
  Joran ini muncul di tiga tempat dari satu sumber warna (`RODS` di `fishing-view.js`): ikon kotak pancing, adegan
  memancing, dan tangan Satria di dermaga.
- **Kotak pancing.** Joran Ayah baru muncul sebagai joran keempat setelah diberikan. Label nama pilihan sekarang
  mengikuti panjang barisnya. Sebelumnya posisinya dikunci untuk tiga joran, jadi joran keempat akan tertimpa.
- **Joran yang dipanggul saat pulang.** Sebelumnya Satria selalu memanggul joran yang dia bawa waktu datang. Sekarang
  yang dipanggul adalah joran yang terpilih saat dia pergi, jadi joran Ayah yang baru diterima ikut dibawa.

![Arlo bercerita](img/109/kenangan.png)

![Kartu joran tua Ayah](img/109/kartu-joran.png)

| Kotak pancing | Joran di tangan Satria |
|---|---|
| ![Kotak pancing](img/109/kotak-pancing.png) | ![Joran Ayah](img/109/joran-ayah.png) |

## Keputusan kecil

- **Data untuk Raja Muara ditunda.** Data mythic yang sudah ditemui dan malam dia lolos baru ditambahkan di potongan
  2, potongan yang memakainya.
- **Ikon kartu dua kali ukuran asli**, dalam slot 30 piksel. Di mock ikonnya jauh lebih besar dari ikon kotak pancing.
  Skala 2 sama dengan ikon jurnal di tampilan yang sama.
- **Test harness memancing** menganggap kenangan hari itu sudah diceritakan, kecuali untuk test kenangan. Tanpa itu,
  setiap test memancing akan dimulai dengan kenangan 1.

## Cara dicek

- Test baru:
  - `CatchesTest` (3 test): joran diberikan, kunci lama, dan penghitungan kenangan.
  - `RajaMuaraTest` (9 test): aturan, terjemahan, setiap kalimat muat di kotak dua baris dalam dua bahasa, kenangan
    pertama hari itu (jam berhenti, tidak ada gigitan, Esc menunggu), lemparan kedua tidak bercerita, kenangan yang
    terpotong diulang, kartu menunggu tombolnya sendiri, joran Ayah dipanggul saat pulang, dan joran tidak diberikan
    dua kali.
  - `TackleTest.FathersRodJoinsTheRodsRowOnceGiven`.
- Setiap test gagal dulu sebelum fiturnya ada. Dua test lolos sejak awal karena tidak ada yang bisa mereka tangkap
  sebelum fiturnya ada. Untuk keduanya, perbaikannya dimatikan sebentar dan test terbukti gagal:
  - tanpa geseran label, label joran ada di x 162, sedangkan slot keempat berakhir di 178;
  - tanpa pengecekan joran yang sudah dimiliki, kartu muncul lagi.
- Suite PlayMode lengkap: 189 dari 190 lulus (190 termasuk dua test capture sementara).
  - Yang gagal `FishingLeavesTheStoryAlone` ("Waited too long for the jetty again"). Test ini lulus saat dijalankan
    sendiri dan di grup `FishingTest`. Test ini juga pernah gagal sekali tanpa sebab di devlog 94.
  - `TheFirstCastIsWoundUpOnTheJetty`, test timing yang sudah dikenal, lulus di suite penuh, tapi gagal di grup
    `FishingTest` dan saat dijalankan sendiri ("A wave sweeps the view in over the jetty"). Ombak masuk hanya 0,9 detik
    waktu game, sekitar 0,11 detik nyata pada timeScale 8, jadi satu frame lambat di editor yang tidak fokus bisa
    melewatinya.
  - Dua test itu mengecek ayunan joran, ombak, dan keluar dari tampilan memancing. Potongan ini tidak mengubah kode
    bagian itu: kenangan baru dimulai setelah pelampung jatuh, dan `Telling` tidak dibandingkan dengan urutan beat lain.
- Foto diambil dengan test capture sementara yang tidak di-commit, lalu dibandingkan dengan mock B.
