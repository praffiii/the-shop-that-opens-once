# 127. Playtest live semua mythic di Unity Editor

Tanggal: 2026-12-11

## Tujuan

Memainkan post-game memancing langsung di Unity Editor, dengan jendela, UI, kotak bicara, kartu dan jurnal, bukan
lewat batchmode. Game disetir lewat Unity MCP dengan keyboard virtual: menjawab gigitan, me-reel, membaca dialog, dan
menutup kartu. Setiap sesi direkam layar penuh.

## Yang dimainkan

Setiap sesi dimulai dari save memancing yang disusun ulang: joran Ayah, Raja Muara, kail kuningan, dan Si Gigi Batu
sudah ada, ditambah mythic sebelumnya yang sudah ditemui.

- **Naga Kabut**, pagi berkabut: Arlo mendongeng, Naga muncul, menggigit, di-reel, bangkit, matanya, lalu pergi dalam
  kabut. Kartu "Bertemu" muncul.
- **Si Mata Malam**, malam bulan mati: dongeng, tanda di bawah lentera, gigitan, lengan-lengannya naik, matanya, lalu
  kartu.
- **Lentera Laut**, malam purnama: dongeng, cahaya di bawah air, paus naik, ekornya menyelam, lalu kartu.
- **Penyu Pulau**, tengah hari: Arlo tidak ada (sesuai desain). Pulau jauh hilang dari cakrawala sejak dia bangkit.
- **Senandung Senja**, senja pertama setelah Si Gigi Batu:
  - Arlo menunda dongengnya (perbaikan devlog 126).
  - Musik berganti ke lagunya, lalu kembali ke musik memancing setelah petunjuk.
  - Di cast berikutnya Arlo mendongengkan Naga Kabut, lalu surat dalam botol terangkat.

## Yang ketahuan

- **Arlo masih mengobrol di tengah lagu Senandung.** Seekor belanak menggigit saat dia bernyanyi. Setelah ikan itu
  ditangkap, Arlo berkata "No more deadlines. Just tides." di atas lagunya. Ini bertentangan dengan keputusan bahwa
  Arlo mendengarkan.

## Keputusan

- **Arlo diam selama Senandung Senja ada.** Kalimat-kalimat santainya (saat menunggu lama, saat ikan lepas, saat ada
  tangkapan) tidak diucapkan selama dia di laut. Kalimat Senandung sendiri tetap terdengar.

## Yang dikerjakan

- `FishingView.Say` tidak berbicara saat `Singer != null`.

## Test

- `SenandungSenjaTest.ArloSaysNothingOverHerSong`: belanak ditangkap saat dia bernyanyi, dan kalimat pertama yang muncul
  adalah petunjuknya. Gagal sebelum perbaikan (`"No more deadlines. Just tides."`).
- `FishingTest` berjalan di editor (dengan jendela): kedua tes ukuran jendela yang gagal di batchmode lulus di sini.

Full suite: lihat PR.
