# 117. Si Gigi Batu bergerak

Tanggal: 2026-12-09

## Tujuan

Praffi merasa Si Gigi Batu kaku: dia "tiba-tiba muncul", dan tiap beat-nya hanya gambar diam yang berganti. Sekarang
setiap beat dihidupkan seperti mock v6 yang sudah disetujui
(`docs/superpowers/specs/2026-12-05-si-gigi-batu-animated-mock-v6.html`), dan Satria serta Arlo bereaksi di tiap
beat. Desain ada di `docs/superpowers/specs/2026-12-05-si-gigi-batu-animated-design.md`, rencananya di
`docs/superpowers/plans/2026-12-09-si-gigi-batu-animated.md`.

## Keputusan Praffi

- **Pendekatan B (hybrid).** Bagian yang dilukis (kepala dengan langkah rahang dan insang, sirip punggung, mata,
  ekor per sudut, kail) di-bake di `ArtSource`. Yang bergerak dihitung di C# setiap frame: bayangan di bawah laut,
  garis air, buih, cipratan, tetesan, riak, guncangan layar, dan senar.
- **Senar tidak pernah putus.** Kalau dia lepas di tengah tarikan, senar tersentak keras lalu kendur, dan kail Ayah
  tetap di senar.
- **Arlo ikut menarik** di belakang Satria saat tarikan.

## Yang dikerjakan

- **Pose baru** (`game/ArtSource/chars.js`). Satria: `knocked` (terhempas rebah di papan sambil tetap memegang
  joran), `rise` (bangkit), `shield` (menangkis semburan). Arlo: `startled` (antena tegak, tangan terangkat) dan
  `shield`. Semua 1646 frame lama tetap sama persis.
- **Waktu tiap beat** (`GigiBeats.cs`). Semua dihitung dari waktu beat, sama seperti mock:
  - pose Satria dan Arlo per beat;
  - target pegas mereka (condong, squash, langkah, posisi Arlo, ketegangan dan sudut joran);
  - dorongan pegas di momen besar (gigitan, ledakan naik, rahang membanting, kail lepas, bangkit, ekor menampar);
  - kecepatan renang (dijumlahkan tiap frame, jadi gelombang bayangan tidak pernah melompat);
  - guncangan layar saat rahang membanting dan saat ekor menampar.
- **Gambarnya** (`FishingScene.Gigi.cs`). Port langsung dari mock:
  - bayangan ikan yang berenang di bawah laut, dengan dither tiga tingkat yang dilewati buih dan cahaya lampu, dan
    tidak pernah di bawah dermaga;
  - sirip yang tenggelam di balik garis air yang bergelombang, dengan buih dan jejaknya;
  - air yang menggembung sebelum dia meledak naik, tirai buih, kepala yang naik lalu bergoyang, rahang dan insang
    per langkah, air mengalir di kulitnya, lalu tenggelam diagonal;
  - ekor yang berayun naik lalu menampar laut, semburannya sampai ke dermaga;
  - potongan ke mata lewat gelap sesaat, pupil menyempit 8 langkah, selaput naik 14 langkah;
  - senar ke sudut rahang dengan kail kuningan, lalu kail lepas dan berayun bebas di senar yang kendur.
- **Beat di view** (`FishingView`):
  - setelah meteran penuh, dia menggulung 0,8 detik di bawah pelampung, lalu naik; kartu muncul di 12,15 detik;
  - jalur lepas ada dua: **Lepas** (lepas di tengah tarikan: senar tersentak, Satria terlempar lalu terengah) dan
    **Slack** (gigitan tidak disambut: senar cuma kendur, tanpa sentakan);
  - posisi bayangan saat tarikan mengikuti ikan di bar;
  - suara di waktu mock: `gigi_surge` saat meledak naik, `gigi_jaws` saat rahang membanting, `dive` saat tenggelam,
    dan suara baru `gigi_slap` saat ekor menampar.
- **Kartu memudar keluar** dalam 0,4 detik setelah ditutup, sama seperti saat muncul. Berlaku untuk semua kartu
  hadiah.

## Waktu (detik sejak dia mulai naik)

| Momen | Detik |
|-------|-------|
| Meledak naik | 0,48 |
| Kepala berdiri | 2,05 |
| Potongan ke mata | 3,45–6,05 |
| Rahang membanting | 6,45–6,69 |
| Tenggelam | 7,18–8,38 |
| Ekor naik, puncak, menampar | 8,20 / 9,15 / 10,22 |
| Kartu | 11,35 |

![Sirip masuk ke arah pelampung](img/117/sirip.png)

![Tarikan: Arlo menarik di belakang Satria, bayangan menerjang](img/117/tarikan.png)

![Dia naik, Satria terhempas rebah di papan](img/117/naik-knocked.png)

![Rahang membanting di sudut senar](img/117/rahang.png)

![Dia tenggelam, kail Ayah lepas berayun di senar](img/117/kail-lepas.png)

![Ekor menampar, Satria dan Arlo menangkis semburan](img/117/ekor-shield.png)

![Lepas: senar tersentak lalu kendur, kail tetap di senar](img/117/lepas.png)

## Pengecekan

- Setiap beat ditangkap dari game dan dibandingkan berdampingan dengan frame mock v6 di waktu yang sama. Semua beat
  cocok. Satu perbedaan disengaja: di jalur Lepas, kail tergantung di ujung senar yang kendur (keputusan Praffi).
- Test baru di `SiGigiBatuTest`: pose dan waktu, renang yang tidak melompat, guncangan, bayangan yang tidak naik ke
  langit, dermaga di depan dia, potongan mata lewat gelap, kail di senar kendur, batas waktu gambar per frame, Arlo
  menarik, gulungan sebelum naik, menangkis ekor, dua jalur lepas, tanpa Arlo, suara tamparan, dan kartu yang memudar.

## Berikutnya

Potongan keempat: gigi di tiang dermaga dan halaman emas di jurnal, dimulai dari mock.
