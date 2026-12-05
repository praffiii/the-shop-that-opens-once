# 112. Raja Muara jadi teman

Tanggal: 2026-12-05

## Tujuan

Ini potongan terakhir dari empat potongan Raja Muara (desain di `docs/superpowers/specs/2026-12-05-raja-muara-design.md`,
rencana di `docs/superpowers/plans/2026-12-05-raja-muara-slice-4.md`). Setelah ditemui, Raja Muara tidak bisa
dipancing lagi, tetapi sesekali dia lewat di bawah dermaga seperti teman lama. Jurnal menghitungnya di halaman emasnya.
Semua mengikuti mock B bagian 5.

## Yang dikerjakan

- **Aturan lewatnya** (`RajaMuara.Passes`).
  - Dia bisa lewat kalau syaratnya terpenuhi: post-game, malam, langit bersih, dan Satria sudah pernah bertemu dia.
  - Kalau syarat itu terpenuhi, dadu dilempar sekali saat sesi memancing dimulai, dengan peluang 1 dari 3.
  - Dadu hanya dilempar pada malam seperti itu, jadi sesi lain tetap memakai urutan dadu yang sama seperti sebelumnya.
- **Lewat di bawah dermaga** (`FishingView`, `FishingScene`).
  - Satu detik setelah penantian pertama di sesi itu dimulai, dan kalau malamnya masih memenuhi syarat, dia lewat
    sekali.
  - Dia berenang dari kanan ke kiri selama 14 detik. Bayangannya biru malam (`#1b2350`, transparansi 0,28) jauh di
    bawah air, dan 12 bintik cahaya di sisi tubuhnya berkelip.
  - Waktunya berjalan sendiri, tidak bergantung pada pelampung. Dia lewat baik Satria terjaga maupun tertidur, dan
    tidak bisa terkait.
- **Sapaan Arlo.** Kalau Arlo ada, dia berkata "Lihat, dia lewat lagi. Menyapa, katanya." Saat Satria tertidur,
  kalimat ini muncul sebagai subtitle film.
- **Terlihat lagi** (`Catches.SeeAgain`). Setiap kali dia lewat, hitungan "Terlihat lagi" di halaman Legenda bertambah
  satu, dan langsung disimpan.

![Arlo menyapa saat Raja Muara mulai lewat](img/112/sapaan-arlo.png)

| Lewat di bawah dermaga | Lebih dekat |
|---|---|
| ![Raja Muara di tengah lewatnya](img/112/lewat.png) | ![Bayangan dan bintik cahayanya](img/112/lewat-dekat.png) |

## Keputusan kecil

- **Dadu dilempar hanya pada malam yang memenuhi syarat**, sesuai urutan `Passes(rng)` di desain. Akibatnya sesi
  memancing lain tidak berubah.
- **Lewat dimulai satu detik setelah penantian pertama**, kalau malamnya masih memenuhi syarat. Kalau malam keburu
  berawan, dia tidak lewat dan tidak ada yang dihitung. Lewatnya bisa bersamaan dengan gigitan ikan biasa.
- **"Terlihat lagi" dihitung saat dia mulai lewat**, bukan saat selesai. Jadi kalau Satria pergi dengan Esc di
  tengah-tengah, yang sudah terlihat tetap terhitung.
- **Kartu petunjuk menutupi sebagian bayangannya di capture.** Ini terjadi karena jurnal di test kosong. Kartu itu
  hanya tampil sampai ikan pertama disimpan, dan pemain yang sudah bertemu Raja Muara pasti sudah menyimpan ikan.

## Cara dicek

- Test baru di `RajaMuaraTest`:
  - `HePassesOnlyOnceMetOnAClearNight`: aturannya, dengan dadu tetap, satu syarat dipatahkan per kali;
  - `HePassesUnderTheJettyAndIsSeenAgain`: dia lewat saat menunggu, hitungannya jadi 1, Arlo menyapa, lewatnya 14
    detik, dan tidak datang lagi di sesi itu;
  - `NoPassOnAnotherRoll`: dengan lemparan dadu lain, dia tidak lewat;
  - kalimat sapaan masuk ke `EveryMemoryLineHasItsIndonesian`.
- Test aturan, test lewat, dan test terjemahan gagal dulu sebelum fiturnya ada. `NoPassOnAnotherRoll` adalah test
  penjaga, jadi lulus sejak awal.
- Suite PlayMode lengkap: 206 dari 206 lulus (tanpa test capture sementara).
- Foto diambil dengan test capture sementara yang tidak di-commit, lalu dibandingkan dengan mock B bagian 5. Test itu
  juga memastikan 12 bintik cahayanya benar-benar tergambar di layar adegan.
