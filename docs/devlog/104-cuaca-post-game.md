# 104. Almanak dan cuaca post-game

Tanggal: 2026-12-05

## Tujuan

Potongan kedua bagian A dari post-game yang hidup. Setiap hari di post-game sekarang punya cuacanya sendiri, dan cuaca
itu terlihat di tempat-tempat Bellwood. Bulan dan pasang ikut berjalan, dan radio Daniel memberi tahu cuaca besok.
Desainnya ada di `docs/superpowers/specs/2026-12-04-living-postgame-design.md` dan mock-nya di
`docs/superpowers/specs/2026-12-04-living-postgame-mock.html`.

## Yang dikerjakan

- **Almanak** (`Core/Almanac.cs`).
  - Cuaca setiap hari dihitung dari sebuah seed dan nomor hari. Cuaca tidak pernah dipilih acak saat itu juga, jadi
    hari yang sama selalu mendapat cuaca yang sama.
  - Peluangnya: cerah 45, berawan 20, gerimis 15, badai 8, kabut 12. Pada hari pasang tinggi, cerah turun ke 33 dan
    badai naik ke 20.
  - Bulan berputar dalam 8 hari. Hari 9 bulan baru dan hari 13 purnama. Pada bulan baru dan purnama air pasang
    tinggi.
  - Seed dibuat saat post-game pertama kali dimulai, lalu disimpan sebagai `"seed"`. Save lama tanpa seed tetap bisa
    dimuat dan mendapat seed baru.
- **Cuaca berganti di akhir malam.** Dalam 60 detik terakhir malam, cuaca berbaur ke cuaca besok, sama seperti cahaya
  berbaur antarfase. Kabut datang dalam 2 menit terakhir malam sebelumnya dan hilang dalam 2 menit terakhir pagi.
- **Cuaca di dunia** (`Core/Sky.cs`, `Pixel.shader`).
  - Berawan: warna lebih kelabu, bayangan awan menutupi lebih banyak tanah, dan bayangan matahari memudar. Malam
    berawan tetap tanpa bayangan awan.
  - Gerimis: hujan seperti Night 4.
  - Badai:
    - garis hujan baru yang lebih panjang dan lebih miring (`rain_streak_storm`, digambar di `export-cast.js`);
    - cahaya lebih gelap tetapi tetap terbaca;
    - kilat setiap 8 sampai 20 detik, berupa kilasan pucat di seluruh layar seperti di mock, dengan guntur 0,3 sampai
      1,5 detik kemudian (`UI/Lightning.cs`);
    - ambience baru `amb_storm`, berisi hujan deras dan embusan angin laut, disintesis di `audio.js`;
    - guntur yang terdengar di atas hujan: suara "kraak" dan gemuruhnya diperkuat di frekuensi tengah, dan ambience
      turun 3 dB selama 2,5 detik pertama gemuruh.
  - Kabut: selubung pucat di seluruh tempat, lebih tipis di sekitar Satria, dengan gumpalan tebal yang hanyut
    pelan-pelan.
  - Lantai ruangan tetap memakai cahayanya sendiri di bawah atap, jadi badai dan kabut tidak masuk ke dalam rumah.
    Kilat terlihat lebih redup dari dalam.
  - Warna latar di balik tempat ikut cuaca, supaya tepinya tidak terlihat cerah.
- **Radio Daniel.** Di post-game, radio berbunyi kresek, lalu kotak dialog bernama "Radio" membacakan cuaca besok. Kalau
  besok malam air pasang tinggi, ada baris kedua. Ramalannya selalu benar karena dibaca dari almanak yang sama.
- **Cerita tetap punya cuacanya sendiri.** Setiap chapter cerita dimulai cerah (`Sky.Clear`). Gerimis Night 4 tetap
  diatur oleh chapter itu sendiri.

| Cerah | Berawan | Gerimis |
|---|---|---|
| ![Cerah](img/104/cerah.png) | ![Berawan](img/104/berawan.png) | ![Gerimis](img/104/gerimis.png) |

| Badai | Kilat | Kabut |
|---|---|---|
| ![Badai](img/104/badai.png) | ![Kilat](img/104/kilat.png) | ![Kabut](img/104/kabut.png) |

| Pantai saat badai, senja | Pantai berkabut, pagi | Rumah saat badai |
|---|---|---|
| ![Pantai badai](img/104/pantai-badai.png) | ![Pantai kabut](img/104/pantai-kabut.png) | ![Rumah badai](img/104/rumah-badai.png) |

## Keputusan kecil

- **Semua ruangan di game ini adalah ruangan terbuka.** Area di sekitarnya terlihat seperti di luar, jadi cuaca tidak
  dimatikan per tempat. Shader menjaga lantai ruangan saja, seperti yang sudah dilakukan untuk awan dan grade.
- **Bentuk kabut mengikuti mock.** Versi pertama membuat kabut makin tebal sesuai jarak dari Satria. Hasilnya
  seperti lampu sorot: lingkaran jernih di tengah kabut. Versi akhir memakai selubung merata (sekitar 0,25) dan gumpalan
  tebal (sekitar 0,75), dan hanya sedikit lebih tipis di dekat Satria.
- **Hujan memudar, tidak muncul tiba-tiba.** Jumlah garis dan percikan mengikuti kekuatan hujan. Ambience berganti saat
  hujan melewati setengahnya.
- **Guntur dibuat ulang untuk badai.** `thunder.ogg` lama hampir seluruhnya berada di bawah 200 Hz. Speaker laptop dan
  HP hampir tidak memutar frekuensi itu, dan di frekuensi tengah "kraak"-nya lebih pelan dari suara badai. Sekarang
  "kraak" dan gemuruhnya juga mengisi 200 Hz sampai 2 kHz. Kekerasannya dijaga: versi pertama 10 dB lebih keras dari
  efek besar lain (pintu brankas, kereta), jadi diturunkan lagi sekitar 5 dB. Guntur hanya dipakai oleh kilat, jadi
  chapter cerita tidak berubah.
- **Ekspor suara hanya menyimpan file baru.** Ekspor ulang mengubah byte beberapa file `.ogg` lama tanpa perubahan
  suara, jadi file lama dikembalikan dan hanya `amb_storm.ogg` yang ditambahkan.

## Cara dicek

- `AlmanacTest` (6 tes) gagal dulu karena `Weather` belum ada, lalu lulus:
  - hari yang sama mendapat cuaca yang sama, dan seed lain mendapat urutan lain;
  - peluang setiap cuaca berada dalam 1,5 poin dari targetnya, pada 10.000 hari biasa dan 10.000 hari pasang tinggi
    dengan empat seed;
  - bulan baru di hari 9 dan 17, purnama di hari 13, dan pasang tinggi di hari-hari itu;
  - ramalan radio untuk hari 9 sampai 40 selalu sama dengan cuaca besoknya;
  - badai memudar di menit terakhir malam, dan kabut hilang pada pagi hari;
  - seed dibuat sekali dan tersimpan, dan save lama tanpa seed mendapat seed.
- `PostGameWeatherTest` (7 tes):
  - `TheRadioGivesTomorrowsForecast` gagal dulu dengan "Nothing written here yet (radio)."
  - `ACloudyDayGreysTheSquare`, `AStormDayRainsHard`, `FogLiesOverTheSquareAndLiftsByMidday`, dan
    `LightningStrikesInAStorm` dicek dengan mutasi. Keempatnya gagal kalau `Main` tidak memanggil `Sky.Show`.
  - `TheStoryKeepsItsOwnWeather` gagal kalau `Sky.Clear` dihapus dari `Main.Begin`. Badai lalu terbawa ke chapter
    cerita.
  - `NoLightningOnADrizzle` menjaga agar kilat hanya muncul saat badai.
  - `TheStormDropsUnderItsThunder` gagal dulu (suara badai tetap 1,0 saat guntur), lalu lulus. Test ini juga gagal kalau
    pengecilannya dimatikan (`ThunderDuck = 1`).
- Suara diukur dengan ffmpeg, tidak didengar langsung. Dalam jendela 400 ms, guntur sekarang naik 10,8 dB di atas
  suara badai (sebelumnya 5,2 dB). Tanpa frekuensi di bawah 200 Hz, seperti di speaker laptop, guntur naik 10,4 dB.
  Di frekuensi 200 Hz sampai 1 kHz, guntur 6 dB di atas suara badai yang sedang dikecilkan, padahal sebelumnya 3 dB di
  bawahnya.
- Foto di atas diambil dengan tes capture sementara yang tidak di-commit, lalu dibandingkan dengan mock.
- Suite PlayMode penuh di editor lewat Unity MCP: 157 dari 157 lulus.
