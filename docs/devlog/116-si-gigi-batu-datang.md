# 116. Si Gigi Batu datang

Tanggal: 2026-12-05

## Tujuan

Ini potongan ketiga dari empat potongan Si Gigi Batu (desain di
`docs/superpowers/specs/2026-12-05-si-gigi-batu-design.md`, rencana di
`docs/superpowers/plans/2026-12-05-si-gigi-batu-slice-3.md`). Setelah kail kuningan dipasang dan Arlo bercerita,
sekarang Si Gigi Batu benar-benar datang: siripnya, napas yang tertahan, gigitannya, tarikan di bar Deep, lalu dia
naik, menatap Satria, dan pergi. Kalau Satria gagal, dia lepas sampai badai berikutnya. Gigi dan halaman emas di
jurnal masuk di potongan keempat.

## Yang dikerjakan

- **Aturannya** (`SiGigiBatu.Rises`). Dia datang kalau semua ini terpenuhi:
  - sedang post-game, saat senja atau malam;
  - langit badai (`Sky.Stormy`) di hari air pasang tertinggi (`Almanac.HighTide`);
  - kail sudah dipasang, joran Ayah dipakai, dan umpannya ikan utuh dengan ikan yang masih disimpan;
  - Satria tidak tertidur, dia belum pernah ditemui, dan dia tidak lepas di hari yang sama.
- **Bar Deep** (`ReelKind.Deep`). Lebih berat dan lebih cepat dari bar ikan mitos. Angkanya dicari dengan simulasi:
  pemain yang memperhatikan selalu berhasil, yang terlambat 0,4 detik masih sering berhasil, dan yang asal tekan
  hampir selalu gagal.
- **Ketenangan** (`Shot.Calm`, `Sound.Still`, `Lightning.Held`). Saat napas tertahan, hujan, ombak, petir, dan suara
  badai hilang, tapi langit badai yang gelap tetap ada.
- **Gambarnya** (`game/ArtSource/si-gigi-batu.js`). Lima layer digambar dari kode, hasil port gambar Neon yang
  sudah disetujui: sirip, bayangan, rahang naik (terbuka dan tertutup), mata dengan selaput, dan ekor. Ada juga ikon
  gigi dan tiga suara baru: `gigi_thrum`, `gigi_surge`, `gigi_jaws`.
- **Kedatangannya** (`FishingView`):
  - **Sirip.** Enam detik sebelum napas tertahan, sirip yang robek masuk dari kanan menuju pelampung, dengan suara
    dengung rendah. Arlo: "Si Gigi Batu... dia cuma lewat kalau laut sedang marah."
  - **Napas tertahan.** Tiga detik sebelum gigitan, laut menjadi tenang dalam setengah detik, pelampung tertarik ke
    bawah, dan bayangannya lewat di bawah dermaga. Arlo: "...Hujannya berhenti. Jangan bergerak, Nak."
  - **Ditanya lagi.** Di sirip dan di napas tertahan, aturannya dicek ulang. Kalau badai sudah lewat, lemparan itu
    jadi lemparan biasa.
  - **Gigitan.** Ikan utuh di kail dimakan dulu, dan umpan kembali ke cacing. Lalu ada tiga detik untuk menyambut
    gigitan, lalu tarikan di bar Deep.
  - **Bertemu.** Sepuluh detik tanpa input: dia naik dengan rahang terbuka dan senar di sudut rahangnya ("Tahan,
    Satria! Jangan lepaskan!"); potongan ke matanya dengan selaput yang menutup; rahangnya menutup; lalu dia berbalik
    ke bawah dalam buih, ekornya menyapu dan memudar ke laut ("Dia sudah melihatmu. Itu cukup buatnya."). Lalu kartu
    "Si Gigi Batu · Bertemu · Halaman emas di jurnal". Setelah kartu ditutup, badai kembali dalam dua detik.
  - **Lepas.** Kalau gigitan tidak disambut atau meteran habis: dia menyelam, ada riak dan percikan, wajah kecewa
    Satria, dan Arlo diam. Hari itu dicatat sebagai hari dia lepas, jadi lemparan berikutnya di hari itu ikan biasa.
  - **Pergi di tengah.** Kalau pemain pergi (Esc) saat napas tertahan, badai langsung kembali, ikannya tidak hilang,
    dan harinya tidak terpakai.

![Sirip Si Gigi Batu masuk dari kanan, saat badai](img/116/sirip.png)

![Napas tertahan: laut tenang, pelampung tertarik, bayangan di bawah dermaga](img/116/napas-tertahan.png)

![Dia naik dengan rahang terbuka, senar di sudut rahangnya](img/116/rahang-naik.png)

![Matanya, dengan selaput yang menutup](img/116/mata.png)

![Ekornya menyapu ke bawah, kail tergantung di senar yang kendur](img/116/ekor.png)

![Kartu setelah bertemu](img/116/kartu-bertemu.png)

![Dia lepas: senar kendur, percikan, wajah kecewa](img/116/lepas.png)

## Keputusan kecil

- **Mata memudar di atas dia yang sudah naik.** Rencana tidak menyebut cara memudarkan mata. Saya menambah
  `Shot.GigiCover`. Selama mata belum penuh, scene menggambar dia dalam pose naik di bawahnya, jadi tidak ada laut
  kosong di tengah transisi.
- **Dia digambar sebelum pelampung.** Dari capture, sirip dan bayangan menutupi pelampung, padahal di mock Neon
  pelampung ada di depan. Sekarang pelampung, riaknya, dan percikan ada di depan dia.
- **Rahang yang menutup tidak tenggelam.** Layer rahang terpotong di atas layar, jadi kalau diturunkan, bagian atas
  kepalanya terlihat terpotong datar. Rahang menutup dan diam sebentar, lalu dia berbalik ke bawah dalam buih besar
  dan ekornya muncul. Kalau Praffi mau gerakan tenggelam, perlu satu frame baru.
- **Ekor memudar di detik terakhir**, supaya kartu tampil di atas laut yang bersih. Kail Ayah tidak ikut memudar:
  kail tetap tergantung di senar yang kendur (temuan dari review akhir).
- **Saat gigitan dan tarikan, yang terlihat adalah bayangannya di bawah pelampung.** Neon tidak menggambar frame
  untuk tarikan. Arlo tetap di tempatnya, dengan pose bicara selama gelembungnya tampil.
- **Umpan kembali ke cacing setelah ikannya dimakan.** Ini catatan tertunda dari potongan kedua. Tanpa ini, umpan
  yang tersimpan tetap "Ikan utuh", jadi ikan berikutnya yang disimpan langsung terpasang di kail tanpa dipilih
  pemain.
- **Judul kartu "Si Gigi Batu" sekarang punya entri bahasa Indonesia** (namanya sendiri), seperti "Raja Muara".

## Cara dicek

- Test baru di `SiGigiBatuTest`:
  - `AStormAtHighTideBringsTheFinThenTheHeldBreath`: sirip, lalu napas tertahan dengan ketenangan penuh, lalu
    gigitan dengan ikan yang sudah dimakan, lalu bar Deep;
  - `AFullMeterMeetsHimWithoutACatch`: dia naik, kartunya, catatan bertemu tanpa tangkapan, lalu badai kembali dalam
    tiga detik waktu game;
  - `AnEmptyMeterLetsHimGo`: dia lepas, Arlo diam, dan lemparan berikutnya ikan biasa;
  - `AMissedBiteIsAnEscape`: dia lepas, ikannya dimakan, dan ikan yang disimpan sesudahnya tidak otomatis jadi umpan;
  - `WormsBringAnOrdinaryFish`;
  - `AStormThatPassesBeforeTheBreathBringsAFish`;
  - `LeavingTheHeldBreathPutsTheStormBack`;
  - `TheEyeFadesOverHimRisen` (gagal kalau aturan "dia naik di bawah mata" dihapus);
  - `TheHookStaysOnTheSlackLine` (gagal kalau kail ikut memudar bersama ekor).
- `EveryHookLineHasItsIndonesian` sekarang juga mengecek judul kartu.
- Suite PlayMode lengkap: 237 dari 237 lulus (tanpa test capture sementara).
- Capture tiap adegan diambil dengan test capture sementara yang tidak di-commit, dalam bahasa Indonesia, lalu
  dicocokkan dengan `neon-fin`, `neon-breath`, `neon-rise-2`, `neon-gaze` / `neon-gaze-lid`, dan `neon-leave`.
