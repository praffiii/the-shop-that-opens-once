# 110. Raja Muara muncul

Tanggal: 2026-12-05

## Tujuan

Ini potongan kedua dari empat potongan Raja Muara (desain di `docs/superpowers/specs/2026-12-05-raja-muara-design.md`,
rencana di `docs/superpowers/plans/2026-12-05-raja-muara-slice-2.md`). Pada malam yang cerah di post-game, kalau
Satria memakai joran Ayah dan Arlo ada di dermaga, Raja Muara menggigit setelah laut mendadak diam. Satria dan Arlo
menariknya bersama. Kalau meteran penuh, dia naik ke permukaan dan mengembalikan kail kuningan Ayah. Kalau meteran
habis, dia lolos dan bisa muncul lagi di malam cerah berikutnya. Semua mengikuti mock B.

## Yang dikerjakan

- **Data di jurnal memancing** (`Catches`). Ada dua data baru: mythic yang sudah ditemui (dengan harinya) dan hari
  terakhir Raja Muara lolos. Keduanya disimpan di kunci `fishing`. Kunci lama tanpa data ini terbaca kosong.
- **Aturan munculnya** (`RajaMuara.Rises`). Dia muncul hanya kalau semua syarat terpenuhi: post-game, malam, langit
  bersih (tanpa awan, hujan, atau kabut, termasuk awan besok yang mulai datang), joran Ayah terpilih dan diberikan
  sebelum hari ini, Arlo ada, Satria tidak tertidur, belum pernah bertemu, dan belum lolos malam ini.
- **Gambar dan suara dari kode.**
  - `raja-muara.js` memindahkan `makeKing` dari mock apa adanya: 24 frame (4 frame berenang, 3 posisi mata, dengan
    atau tanpa kail di bibir), ditambah kail kuningan untuk kartu dan versi kecilnya.
  - Arlo dapat pose baru `haul` (menarik joran di belakang Satria).
  - Ada dua suara baru hasil sintesis, `rumble` dan `dive`. Saat kail terbang, dipakai lagi `ting` yang sudah ada.
- **Adegan memancing** (`FishingScene`).
  - Bagian tubuhnya di bawah garis air dicampur dengan warna laut, selang-seling 0,76 dan 0,86 per baris seperti
    `drawKing` di mock. Di tempat badannya memecah permukaan ada buih.
  - `Still` menghentikan jam adegan: ombak, riak, plankton, dan serangga air diam.
  - `LampOut` mematikan lentera tanpa cahaya dan pantulan.
  - Bar mythic menampilkan siluet gelap dengan mata emas. Ujung yang akan dituju sentakannya berkedip.
- **Pertemuan di tampilan memancing** (`FishingView`).
  - **Tahan napas.** Syaratnya dicek saat menunggu dimulai, lalu dicek lagi 3 detik sebelum gigitan. Kalau malam
    berubah atau Satria tertidur di antara keduanya, yang menggigit ikan biasa dan malam itu tidak terpakai. Kalau
    syaratnya masih terpenuhi, laut diam, musik meredup (`Sound.Hush`), lentera berkedip, pelampung tidak disentuh,
    dan Arlo berbisik.
  - **Gigitan.** Ada tanda "!", cipratan besar, panel kaget, dan `rumble`. Jendelanya 3 detik.
  - **Tarik-menarik.** Satria melawan di bar mythic. Arlo menarik di belakangnya, dan senar ke pelampung yang
    tertahan di bawah.
  - **Bertemu.** Selama sekitar 9 detik, tanpa input, dia naik dengan kail di bibir, menatap Satria, berkedip dua
    kali, kailnya berkilau, lalu terbang ke tangan Satria. Setelah itu dia tenggelam dan kartu "Kail kuningan Ayah"
    muncul.
  - **Lolos.** Kalau gigitan terlewat atau meteran habis, dia menyelam dengan riak besar, senar kendur, dan Arlo
    tertawa.
  - **Musik kembali** setelah kartu, setelah dia lolos, saat Satria pergi dengan Esc, atau saat tampilan ditutup.
  - Raja Muara tidak pernah tercatat sebagai tangkapan.

![Laut mendadak diam](img/110/tahan-napas.png)

![Tarik bareng Arlo](img/110/tarik-bareng.png)

| Tatapan | Kail kembali |
|---|---|
| ![Raja Muara menatap Satria](img/110/tatapan.png) | ![Kail di tangan Satria](img/110/kail-kembali.png) |

| Kartu kail | Lolos |
|---|---|
| ![Kartu kail kuningan Ayah](img/110/kartu-kail.png) | ![Raja Muara lolos](img/110/lolos.png) |

## Keputusan kecil

- **Data gambarnya di file sendiri**, `fish/raja_muara.json`, bukan di `fish/view.json`.
- **Ditemui sebelum kartu.** Pertemuan dicatat sebelum kartu kail muncul, sama seperti joran Ayah, jadi tetap
  tercatat kalau game ditutup saat kartu tampil.
- **Senar saat tarik-menarik ke pelampung.** Saat itu mulutnya masih jauh di bawah layar, jadi garis ke mulutnya akan
  jatuh lurus ke bawah. Di mock frame 5, senar ke pelampung.
- **Kail masuk tas di potongan 3.** Aturan "kail dikembalikan setiap kali post-game dimulai" juga akan mencakup
  pemain yang sudah bertemu sebelum potongan 3.

## Cara dicek

- Test baru:
  - `CatchesTest.AMythicMetAndANightEscapedAreKept`, dan test kunci lama diperluas.
  - `RajaMuaraTest`:
    - aturan munculnya, satu syarat dipatahkan per kali;
    - langit cerah;
    - gambar dan suara terekspor;
    - terjemahan;
    - `StillHoldsTheSea`;
    - `HeIsTheSeasColourUnderTheWater`;
    - lima test pertemuan: tahan napas sebelum gigitan, meteran penuh memberi kail, meteran habis membuatnya lolos
      sampai malam lain, malam tiba tanpa keluar dari tampilan, dan Esc saat tahan napas mengembalikan musik.
- Setiap test gagal dulu sebelum fiturnya ada.
  - Dua test adegan ditulis setelah kodenya. Untuk keduanya, perbaikannya dimatikan sebentar dan test terbukti gagal.
  - Lima test pertemuan gagal dulu pada member kosong.
- Suite PlayMode lengkap: 194 dari 194 lulus (tanpa test capture sementara).
- Foto diambil dengan test capture sementara yang tidak di-commit, lalu dibandingkan dengan mock B.
