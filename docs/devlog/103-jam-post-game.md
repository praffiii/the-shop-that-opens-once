# 103. Jam post-game: hari yang berjalan sendiri

Tanggal: 2026-12-05

## Tujuan

Di post-game, waktu belum bergerak sendiri. Satria hanya bisa mengganti fase lewat kasur, jadi Bellwood terasa berhenti
di satu jam. Proyek 3 (post-game yang hidup) dibuka dengan bagian A: jam yang berjalan, cuaca, bulan, radio, dan
bangku di dermaga.

Praffi memilih jawaban A untuk pertanyaan malam: setelah malam selesai, hari langsung bergulir ke pagi berikutnya tanpa
menunggu Satria tidur. Desain bagian A ada di `docs/superpowers/specs/2026-12-04-living-postgame-design.md`, dengan
mock di `docs/superpowers/specs/2026-12-04-living-postgame-mock.html`.

## Desain bagian A

Bagian A dibangun dalam empat potongan, satu PR untuk tiap potongan:

1. **Jam** (entri ini): fase berganti sendiri, cahaya berbelok perlahan, warga keluar-masuk, dan istirahat ke hari ini
   atau besok.
2. **Almanak**: cuaca harian (cerah, berawan, gerimis, badai, kabut), fase bulan, pasang tinggi, dan radio Daniel yang
   memberi ramalan untuk besok.
3. **Pemandangan memancing dan bulan**: langit di layar memancing dan film AFK mengikuti jam, dan bulan terlihat di
   langit malam.
4. **Bangku di dermaga**: tempat kedua untuk beristirahat sampai fase yang dipilih.

## Yang dikerjakan

- **Hari yang berjalan sendiri.**
  - Satu fase berlangsung 6 menit nyata, jadi satu hari 24 menit.
  - Setelah malam datang pagi hari berikutnya, dan `Game.Day` bertambah satu. Hari pertama post-game adalah hari 9,
    tepat setelah tujuh malam cerita dan Epilog.
  - Jam disimpan di `Clock` (`Core/Clock.cs`), berisi hitungan waktu saja. `Main` menjalankannya setiap frame, hanya di
    post-game.
- **Cahaya berbelok di menit terakhir.** Di 60 detik terakhir setiap fase, warna dunia perlahan berbaur ke fase
  berikutnya (`Grade.Blend`), sama seperti pergantian lewat kasur, hanya lebih lambat. Saat fase berganti, musik ikut
  berganti suasana.
- **Jarum jam merayap.** Jarum di dial maju satu dari 16 langkahnya setiap 90 detik. Label di atasnya menunjukkan hari
  post-game, dan saat disorot tertulis "Pagi, Hari 9. Hari berjalan dengan sendirinya." Tidak ada jam digital.
- **Jam berhenti saat Satria tertahan.** Selama kotak dialog, tas, jurnal, menu, atau transisi terbuka, jam berhenti.
  Di layar memancing jam tetap berjalan, kecuali saat kotak dialog, kotak pancing, jurnal, atau tas terbuka. Kalau fase
  berganti di layar memancing, tema memancing tetap diputar; musik tempat kembali saat Satria keluar dari layar itu.
- **Warga keluar-masuk saat fase berganti.** Untuk tempat yang sedang dikunjungi Satria:
  - warga yang tidak ada di fase baru berjalan ke jalan keluar terdekat, lalu hilang di sana, dan sudah tidak bisa
    diajak bicara sejak mulai pergi;
  - warga yang baru keluar datang dari jalan keluar terdekat dengan tempatnya, lalu berjalan ke kegiatannya;
  - warga yang ada di kedua fase tetap orang yang sama dan berjalan ke kegiatan barunya. Contohnya Mia: pagi ia
    mengangkut peti, siang ia mengobrol dengan Baker di lapaknya.
- **Kerja warga bertahan sehari.** Di post-game, progres kerja warga yang membawa barang disimpan per hari, bukan per
  fase. Tumpukan porter di stasiun tidak muncul lagi saat pagi berganti siang.
- **Istirahat ke hari ini atau besok.** Di kasur, memilih fase yang belum lewat berarti hari ini. Memilih fase yang
  sudah lewat, atau fase yang sedang berjalan, berarti fase itu besok. Hari disimpan setelah istirahat dan setiap hari
  baru.

![Pagi di alun-alun: Mia mengangkut petinya](img/103/pagi.png)
![Setelah pergantian: Baker datang dari jalan keluar kiri, Mia berjalan ke lapaknya](img/103/baker-masuk.png)
![Siang: Mia dan Baker mengobrol di lapak sayur](img/103/siang.png)

## Keputusan kecil

- **Leo dan Nora muncul dan pergi di tempatnya.** Leo ada di atas atap dan Nora di teras. Tempat mereka tidak ada di
  peta jalan, dan kalau mereka berjalan dengan tinggi lantainya, mereka akan terlihat melayang.
- **Warga yang tidak punya jalan masuk langsung berada di tempatnya**, tidak berdiri di jalan keluar.
- **Barang di tangan dilepas** kalau kegiatan baru warga tidak membawa barang. Sisa tumpukan Mia tetap di tanah.
- **Waktu di dalam hari tidak disimpan.** "Back to Bellwood" selalu membangunkan Satria pada pagi setelah hari terakhir
  yang disimpan, jadi jam fase tidak pernah dibaca.
- **Kerja yang dimulai tepat saat pergantian langsung menaruh tumpukannya** di depan mata pemain. Ini dianggap wajar.

## Cara dicek

- Tes baru gagal dulu, lalu lulus:
  - `ClockTest` (5 tes): fase 6 menit, cahaya berbelok di menit terakhir, jarum merayap, istirahat ke hari ini atau
    besok, dan hari yang berlanjut antarkunjungan. Tes ini gagal karena `Clock` belum ada.
  - `PostGameClockTest` (9 tes):
    - `TheDayTurnsByItself` mempercepat jam 60 kali dan menunggu hari 10. Fase harus berurutan dari pagi sampai malam
      lalu pagi lagi, dan hari 10 tersimpan.
    - `TheLightBlendsBeforeATurn`, `TheHandFollowsTheClock`, dan `FishingKeepsTheClock` gagal karena belum ada yang
      menjalankan jam.
    - `TalkStopsTheClock` sudah lulus sebelum kode ditulis, jadi tes ini dicek dengan mutasi: kalau jam dibuat selalu
      berjalan, tes ini gagal.
    - `VillagersWalkInAndOutByTheWaysOut` gagal karena tidak ada yang datang saat siang. Sekarang setiap warga yang
      muncul atau hilang berada dalam 12 piksel dari jalan keluar, dan Mia tetap objek yang sama.
    - `AJobCarriesOverTheTurn` menjaga porter tetap sama, dengan kerja yang tidak berubah saat pergantian.
    - `RestingWakesTodayOrTomorrow` gagal dengan hari 9, padahal pagi yang sudah lewat seharusnya hari 10.
    - `TheFishingThemePlaysOnAcrossATurn` ditemukan saat review diri: pergantian fase di layar memancing menimpa tema
      memancing dengan musik pantai. Tes ini gagal dengan "Expected: fishing But was: coast" sebelum diperbaiki.
  - `VillagerJobsTest.AJobLastsTheDay` menggantikan `AJobRemembersItsPhase`. Tes ini gagal dengan "Expected: (1, 1, 1)
    But was: (0, 2, 0)" saat kerja masih disimpan per fase.
- Tes post-game lama sekarang membekukan jam (`Clock.Speed = 0`), supaya tidak ada tes yang melewati pergantian fase
  tanpa sengaja.
- Foto di atas diambil dengan tes capture sementara yang tidak di-commit.
- Suite PlayMode penuh di editor lewat Unity MCP: 143 dari 143 lulus.
