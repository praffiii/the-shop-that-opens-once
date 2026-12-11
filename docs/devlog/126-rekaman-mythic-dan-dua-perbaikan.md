# 126. Rekaman semua mythic, dan dua bug yang ketahuan

Tanggal: 2026-12-11

## Tujuan

Merekam satu sesi memancing untuk tiap mythic setelah filmnya masuk ke game (devlog 125): Naga Kabut, Si Mata Malam,
Lentera Laut, Penyu Pulau, dan kunjungan Senandung Senja. Rekaman diambil dari tekstur adegan memancing di Unity
batchmode, 30 frame per detik. Dari rekaman itu ketahuan dua bug.

## Yang ketahuan

- **Senandung Senja membeku saat Arlo bercerita.** Lagu pertamanya jatuh di senja pertama setelah Si Gigi Batu ditemui.
  Di cast yang sama dongeng mythic pertama Arlo (Naga Kabut) juga sedang jatuh tempo. Selama kotak bicara Arlo terbuka,
  jam adegan tidak jalan, jadi Senandung diam setengah muncul sepanjang dongeng sementara lagunya tetap diputar. Tes
  lamanya tidak menangkap ini karena sengaja menandai dongeng sudah diceritakan.
- **Si Mata Malam melempar error di detik terakhir kepergiannya.** Kepergiannya 5,5 detik, atau 82,5 frame. Saat di-bake
  jumlah frame dibulatkan ke 82, tapi game masih meminta frame ke-83 di sepertiga frame terakhir. Akibatnya
  `MythShake` membaca indeks di luar data guncangan.

## Keputusan

- **Arlo mendengarkan lagu Senandung Senja.** Selama Senandung ada di laut, kenangan Daniel dan dongeng-dongeng Arlo
  ditunda ke cast berikutnya setelah dia pergi. Arlo tidak lagi bercerita di atas lagunya.
- **Kepergian yang setengah frame lebih panjang dari filmnya menahan frame terakhir.** `MotionFrame` dibatasi ke frame
  terakhir film kepergian, sama seperti bagian naik yang sudah dibatasi ke frame terakhirnya.

## Yang dikerjakan

- `FishingView.Cast`: `Tell`, `TellTale` dan `TellMythTale` hanya dipanggil saat `Singer == null`.
- `FishingScene.MotionFrame`: indeks kepergian dibatasi `RoundToInt(Leave * 15) - 1`.

## Test

- `SenandungSenjaTest.ArloKeepsHisTaleTillHerSongIsOver`: di senja pertamanya, dongeng mythic yang jatuh tempo tidak
  diceritakan, pelampung langsung ditunggu, dan kunjungannya terus berjalan. Gagal sebelum perbaikan (pelampung tidak
  pernah ditunggu karena Arlo bercerita).
- `MythsTest.EveryMythsArtIsExported`: momen terakhir kepergian tiap mythic masih punya frame di filmnya. Gagal
  sebelum perbaikan untuk `si_mata_malam`.

Full suite: lihat PR.
