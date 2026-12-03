# 92. Desain fitur memancing di dermaga Arlo: ikan langka, megalodon, putri duyung, dan jurnal

Tanggal: 2026-12-03

## Tujuan

Ada teman yang ikut playtest dan minta fitur mancing supaya bisa santai. Langkah ini merancang fitur itu sebagai
kegiatan sampingan yang tenang, terpisah dari cerita dan 14 minigame. Hasilnya berupa keputusan desain dan mockup;
belum ada kode game yang dibuat.

## Yang dikerjakan

- Brainstorming desain bersama, setiap pilihan dicek lewat mockup HTML. Mockup memakai semut asli dari
  `game/ArtSource/chars.js` dan ikan yang digambar dengan kode sesuai `ART.md`.
- Mockup yang dibuat: tiga pilihan kamera, versi visual yang paling berani, generator ikan dengan 12 spesies, animasi
  memancing dari melempar sampai halaman jurnal, AFK sinematik, Raja Muara, ikan langka laut dalam dengan ukuran dan
  morph acak, pertemuan dengan megalodon, dan jurnal Satria sebagai buku dengan lima bagian.
- Semua keputusan dicatat di `GAME-CONTEXT.md` pada bagian *Fishing at Arlo's jetty*. Keputusan lama "tidak ada
  fitur memancing" (2026-09-26) ditandai sudah direvisi.

## Keputusan

- Memancing jadi istirahat di antara malam di ujung dermaga Arlo. Kameranya berpindah dari tampilan HD-2D biasa ke
  kamera rendah di atas air.
- Joran, umpan, dan pelampung sudah tersedia dari awal. Umpan menentukan ikan yang datang, sedangkan joran dan
  pelampung hanya kosmetik.
- Ikan biasa cukup satu tekan dan tidak pernah lepas. Ikan ★ memakai tarik-menarik ringan dan boleh lepas tanpa
  hukuman.
- Ada mode AFK yang hanya menangkap ikan biasa, ditampilkan seperti film.
- Jurnal ikan tidak memberi hadiah, kecuali satu: kail ayah.
- Teman di dermaga diacak setiap sesi: Arlo, warga yang mampir, atau Satria sendirian.
- Selama tujuh malam, cuaca mengikuti cerita. Setelah tamat ada post-game dengan cuaca acak.
- Di post-game, Arlo bercerita tentang Daniel lalu memberikan joran ayah. Dengan joran itu Raja Muara muncul dan
  menyerahkan kail ayah. Kail itu membuka ikan mitik laut dalam: megalodon, ular laut raksasa, cumi raksasa, paus
  lentera, dan penyu pulau. Ikan mitik hanya ditemui, tidak pernah ditangkap.
- Megalodon dan makhluk mitik lain dibuat lebih seram di versi asli. Caranya lewat skala yang tidak muat di layar,
  jeda sebelum muncul, anatomi yang benar, dan suara. Paletnya tetap cerah.
- Putri duyung digambar sebagai semut berekor ikan dan jadi satu-satunya pengecualian. Dia tidak ditangkap dan punya
  fitur sendiri. Dia mengumpulkan barang yang hilang di laut untuk diantar Satria ke pemiliknya. Kadang dia muncul di
  batu karang dan bernyanyi, dan selama dia bernyanyi lagunya menggantikan musik memancing. Dia juga memberi petunjuk
  tentang makhluk mitik.
- Jurnal Satria jadi buku sungguhan yang bisa dibuka kapan saja. Isinya catatan malam, ikan, ikan langka, mitik, dan
  halaman putri duyung, dengan tab pita dan animasi balik halaman.
- Ikan langka seramnya dari bentuk, bukan dari warna gelap, supaya palet tetap cerah sesuai `ART.md`.
- Pengerjaan dibagi tiga proyek dengan urutan: (1) inti memancing, (2) visual berani dan AFK sinematik, (3) post-game
  bersama Raja Muara dan ikan mitik.

## Masalah dan solusinya

- **Ikan pertama terlihat kasar.** Generatornya ditulis ulang supaya pixel perfect. Bentuk badan dibuat dari fungsi
  profil, warnanya pita bertingkat dengan bagian atas lebih gelap, dan garis tepinya satu piksel tinta.
- **Ikan langka masih terlihat seperti ikan biasa.** Diganti dengan makhluk laut dalam yang siluetnya jelas berbeda.
  Setiap tangkapan juga mendapat ukuran dan morph warna acak.
- **Pola sisik sempat menyerupai dither, yang dilarang `ART.md`.** Diganti dengan beberapa tanda yang disengaja.
- **Gigi megalodon tidak terbaca.** Mulutnya dibuka dengan rongga berwarna, lalu giginya digambar sebagai segitiga
  kecil di atasnya.

## Tangkapan layar

![Ikan langka laut dalam dengan ukuran dan morph acak](img/92/ikan-langka.png)

![Megalodon naik di samping dermaga saat badai](img/92/megalodon.png)

![Jurnal Satria, bagian Ikan](img/92/jurnal.png)

## Cara dicek

Setiap mockup diperiksa di setiap beat animasinya lewat salinan uji yang waktunya dibekukan, termasuk tampilan zoom 6
sampai 8 kali untuk mengecek detail piksel. Console tidak menunjukkan error. Belum ada build atau tes Unity karena
langkah ini masih desain.

## Commit

Belum di-commit.

## Langkah berikutnya

Menulis design doc untuk proyek 1 (inti memancing), lalu membuat rencana implementasinya.

Tambahan keputusan di hari yang sama:

- Putri duyung baru muncul di post-game. Selama tujuh malam, nyanyiannya kadang terdengar samar dari laut, tapi dia
  tidak pernah terlihat.
- Jurnal dibuka dengan tombol J dan bisa diakses di mana saja, kecuali saat cutscene, minigame, dialog, atau saat
  ikan sedang di tali. Halaman malam tetap hanya ditulis di meja rumah sebelum tidur.
- Setelah tamat, waktu tidak lagi mengikuti cerita. Satu hari berjalan sendiri sekitar 20–30 menit nyata, dan kasur di
  rumah serta bangku di dermaga bisa dipakai untuk istirahat sampai fase yang dipilih. Cuaca diacak setiap hari dan
  tidak bisa dipilih. Radio AM peninggalan Daniel memberi ramalan cuaca untuk besok. Bulan berganti fase mengikuti
  hari-hari post-game.
- Pintu post-game masuk proyek 1, supaya pemain yang sudah tamat bisa langsung mancing tanpa mengulang cerita. Save
  disimpan di PlayerPrefs, di luar folder game. Jadi mengekstrak update tidak menghapus progres, asal nama company dan
  nama produk di Project Settings tidak diganti.
