# 111. Kail kuningan Ayah

Tanggal: 2026-12-05

## Tujuan

Ini potongan ketiga dari empat potongan Raja Muara (desain di `docs/superpowers/specs/2026-12-05-raja-muara-design.md`,
rencana di `docs/superpowers/plans/2026-12-05-raja-muara-slice-3.md`). Setelah Raja Muara mengembalikan kail kuningan
Ayah, kail itu punya tempat di dunia game:

- di tas, dengan foto lama di baliknya;
- di dinding rumah;
- di layar judul;
- di halaman emas jurnal.

Tas, rumah, dan judul mengikuti mock B bagian 4. Halaman jurnal mengikuti opsi C yang diperkaya, pilihan Praffi.

## Yang dikerjakan

- **Kail di tas** (`Keepsakes`, `RajaMuara.KeepHook`).
  - Kail masuk tas begitu Raja Muara memberikannya.
  - Kail juga dimasukkan lagi setiap kali post-game dimulai, kalau Satria sudah pernah bertemu dia. Jadi pemain yang
    bertemu sebelum potongan ini tetap mendapatkannya.
  - Kail punya tiga sisi: depan, batang dengan huruf D, dan mata kail yang dikikir tumpul. Gambarnya dibuat dari kode
    di `interiors.js`.
- **Foto dari batang kail** (`Card.Photo`).
  - Di sisi batang, tas menulis "I untuk melihat lebih dekat". Tombol I membuka foto sepia Daniel dan Arlo di dermaga,
    dengan bingkai kertas, selotip, dan keterangan "Daniel & Arlo, dermaga".
  - Fotonya bidikan lebar mock B (160 × 96). Esc atau I menutup foto saja, dan tas tetap terbuka di sisi batang.
- **Kail di rumah.** Di post-game, kalau sudah bertemu Raja Muara, kail tergantung di paku di bawah foto keluarga di
  atas sofa. Fotonya sekarang berkata "Foto keluarga, dan di bawahnya, di sebuah paku, kail kuningan Ayah. Akhirnya
  pulang."
- **Kail di layar judul.** Kalau simpanan ada di post-game dan Satria sudah bertemu dia, kail tergantung dengan tali
  pendek dari huruf E di ONCE. Kailnya berayun pelan dan sesekali berkilau. Ada 6 frame terekspor (3 posisi ayunan ×
  berkilau atau tidak).
- **Halaman Legenda di jurnal** (`Book`).
  - Tab pita keempat berwarna emas dengan mahkota kecil muncul di bawah Langka setelah Raja Muara ditemui. A/D, panah
    di sudut halaman, dan klik pada tab berputar di 4 bagian. Sebelum ditemui tetap 3 bagian.
  - Isi halaman 7 dan 8:
    - kedua halaman diberi lapisan emas tipis, bingkai emas ganda dengan hiasan di sudut, dan tepi halaman emas;
    - halaman kiri: mahkota, nama "Raja Muara", malam pensil dengan bulan sabit dan bintang yang berkedip, serta Raja
      Muara yang berenang pelan setengah di bawah garis air (4 frame, naik-turun);
    - tiga catatan pensil dengan garis penunjuk: "sirip mahkota", "kail nelayan Bellwood", dan "bintik bercahaya";
    - halaman kanan: cap emas "BERTEMU · Hari N" dengan dua ekor pita, foto Daniel dan Arlo yang ditempel miring, kail
      yang diselotip dan diikat benang ke label D, kata-kata Arlo, serta turus "Terlihat lagi" dengan angkanya;
    - kilau melintas di atas judul, lalu di atas cap, setiap 3,2 detik.
  - Bagian yang bergerak hanya diperbarui selama jurnal terbuka.

| Sisi depan | Sisi batang | Mata kail |
|---|---|---|
| ![Sisi depan kail](img/111/tas-depan.png) | ![Sisi batang dengan huruf D](img/111/tas-batang.png) | ![Mata kail yang dikikir](img/111/tas-mata.png) |

![Foto Daniel dan Arlo di dermaga](img/111/foto.png)

| Rumah | Layar judul |
|---|---|
| ![Kail di bawah foto keluarga](img/111/rumah.png) | ![Kail tergantung dari huruf E](img/111/judul.png) |

![Halaman Legenda di jurnal](img/111/legenda.png)

## Keputusan kecil

- **Gambar kail kecil diekspor per sisi** (`hook_sm_front`, dan seterusnya), seperti semua kenang-kenangan lain.
- **"I untuk melihat lebih dekat" punya baris sendiri** di bawah kalimat sisi. Kalau digabung ke petunjuk bawah,
  versi bahasa Indonesianya keluar dari panel.
- **Foto di jurnal adalah potongan tengah foto (64 × 40)**, bukan foto yang diperkecil, karena sprite piksel tidak bisa
  dibagi dua dengan rapi. Akibatnya Daniel dan Arlo tampak lebih dekat daripada di mock.
- **Kartu foto menunggu pemain**, bahkan dalam mode otomatis, karena hanya tombol I pemain yang membukanya.
- **Foto keluarga di post-game sebelum bertemu** memakai kalimat foto keluarga dari malam-malam cerita. Sebelumnya
  yang muncul hanya kalimat sementara.
- **Kail di judul adalah 6 frame terekspor**, bukan sprite yang diputar, supaya pikselnya tetap utuh seperti di mock.
- **Kilau hanya di judul dan cap**, seperti kode mock. Kilaunya ada di lapisan gambar, di bawah tulisan, jadi yang
  berkilau kertas dan emas di sekitar huruf, bukan hurufnya.
- **Nomor halaman Legenda di y 160**, di atas bingkai emas, seperti mock.
- **Turus paling banyak 30 garis.** Angka di sebelahnya tetap jumlah sebenarnya.
- **Kata-kata Arlo ditulis ulang setiap kali halaman disegarkan.** Capture bahasa Inggris menunjukkan kalimatnya masih
  bahasa Indonesia, karena sebelumnya hanya ditulis sekali saat jurnal dibuat. Test `ArlosLegendaLineFollowsLanguage`
  ditambahkan untuk bug ini.

## Cara dicek

- Test baru:
  - `RajaMuaraTest`:
    - `TheHookIsPutBackWhenThePostGameBegins`;
    - `TheHooksSidesAreDrawnAndSaid`;
    - `TheShankOpensThePhoto`;
    - `TheHookHangsAtHomeOnceMet`;
    - `TheTitleHookNeedsAPostGameSaveAndHim`;
    - `AFullMeterGivesFathersHookBack` diperluas (kail ada di tas).
  - `BookTest`:
    - `TheGoldTabWaitsForAMythic`;
    - `TheLegendaPageNamesTheDayAndTheSightings`;
    - `ArlosLegendaLineFollowsLanguage`;
    - `EveryLegendaWordHasItsIndonesian`.
- Setiap test gagal dulu sebelum fiturnya ada.
- Suite PlayMode lengkap: 203 dari 203 lulus (tanpa test capture sementara).
- Foto diambil dengan test capture sementara yang tidak di-commit. Tas, rumah, dan judul dibandingkan dengan mock B
  bagian 4, sedangkan halaman Legenda dengan mock jurnal (opsi C yang diperkaya).
