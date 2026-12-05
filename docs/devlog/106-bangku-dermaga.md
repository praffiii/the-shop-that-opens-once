# 106. Bangku di dermaga

Tanggal: 2026-12-05

## Tujuan

Potongan keempat dan terakhir bagian A dari post-game yang hidup. Di dermaga Arlo sekarang ada bangku kayu, dan
Satria bisa beristirahat di situ seperti di kasurnya. Desainnya ada di
`docs/superpowers/specs/2026-12-04-living-postgame-design.md` (bagian 4 di mock).

## Yang dikerjakan

- **Bangku digambar dengan kit dermaga** (`ArtSource/village-south.js`, `jettyBench`). Papannya pucat seperti papan
  dermaga, dengan garis tinta gelap. Bangku berdiri di sepanjang pagar timur dermaga, di antara dua tiang tengah, dan
  menghadap laut ke kanan. Kursinya dua papan yang memanjang utara-selatan, sandarannya di sisi barat, kakinya di ujung
  dekat.
- **Hanya ada di post-game.** Bangku dipasang di area pantai sebagai item (`areas.js`) dan `Place.FollowStory`
  hanya menampilkannya di post-game. Hotspot "Bench" juga hanya ada di post-game.
- **Kaki tidak menembus bangku.** Walk mask dipakai bersama oleh semua chapter, jadi bangku tidak bisa ditulis di
  sana. Hotspot sekarang bisa punya `Blocks`, yaitu tanah yang dihindari kaki selama hotspot itu ada.
  `WalkMap.Block` menutup area itu saat tempat dibangun, jadi Arlo dan Satria berjalan di samping bangku. Di chapter
  cerita dek dermaga tetap bebas.
- **Istirahat seperti kasur** (`Chapters/PostGame.cs`). Bangku membuka menu yang sama dengan kasur: Pagi, Siang, Senja,
  Malam, Belum. Aturannya juga sama: fase yang belum lewat hari ini berarti hari ini, selain itu besok. Satria duduk di
  ujung dekat bangku menghadap laut, layar memudar, dan dia bangun masih duduk di situ.

| Bangku, siang | Satria duduk, senja | Satria duduk, malam |
|---|---|---|
| ![Bangku siang](img/106/bangku-siang.png) | ![Duduk senja](img/106/duduk-senja.png) | ![Duduk malam](img/106/duduk-malam.png) |

![Bangku dari dekat](img/106/bangku-dekat.png)

![Pantai dengan bangku di dermaga](img/106/pantai.png)

## Keputusan kecil

- **Tempatnya di pagar timur, di antara tiang tengah.** Kotak pancing ada di sisi barat, dan tempat memancing serta
  tempat Arlo ada di ujung dermaga. Di antara tiang tengah sisi timur, bangku tidak mengganggu semuanya, dan masih
  ada jalan selebar sekitar 25 piksel di sisi barat.
- **Satria duduk di ujung dekat bangku.** Kamera hampir tegak lurus ke bawah, jadi menaikkan Satria (`Seat`) hampir
  tidak menggesernya di layar. Kalau kakinya digeser ke tengah kursi, dia tertutup gambar bangku. Jadi dia duduk di
  ujung dekat, dan sandaran serta ujung jauh kursi terlihat di belakangnya. Karena itu bangku dibuat untuk tiga orang.
- **Ruang garam dan studio Theo ikut diekspor ulang.** Keduanya dipotong dari gambar pantai, jadi gambar bangku juga
  ada di sana dan disembunyikan dengan aturan yang sama.
- **Ekspor area lewat pembungkus Chrome.** `export.py areas` gagal dengan "Chrome closed the DevTools pipe", bahkan
  tanpa perubahan apa pun. Bagian lain tetap bisa diekspor. Lewat skrip pembungkus yang mengalirkan log Chrome ke file,
  ekspornya berhasil, dan hanya file pantai, ruang garam, dan studio Theo yang berubah.

## Cara dicek

- `JettyBenchTest.TheBenchRestsLikeTheBed` gagal dulu (bangku belum ada), lalu lulus. Test ini memeriksa:
  - bangku terlihat dan bisa dipakai;
  - kaki tidak bisa berdiri di bangku, tapi bisa lewat di sampingnya;
  - dari senja, memilih Malam berarti malam ini, dan Satria bangun duduk di bangku menghadap laut;
  - memilih Pagi berarti pagi besok;
  - memilih Belum tidak mengubah apa pun.
- `JettyBenchTest.TheStoryHasNoBench`: di chapter cerita bangku tidak terlihat, tidak bisa dipakai, dan deknya bebas.
- Dicek dengan mutasi: kalau baris `FollowStory` dimatikan, atau `Blocks` tidak dipakai, kedua test gagal.
- Foto di atas diambil dengan tes capture sementara yang tidak di-commit.
