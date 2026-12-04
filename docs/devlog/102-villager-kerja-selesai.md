# 102. Villager yang kerjanya selesai: tumpukan yang habis, barang di tempatnya, langkah yang pas

Tanggal: 2026-12-04

## Tujuan

Praffi merasa animasi NPC "sangat aneh", dan menunjuk masalah utamanya: villager mondar-mandir tanpa henti. Mereka
mengambil barang di A, menaruhnya di B, lalu kembali ke A untuk barang berikutnya, selamanya. Barang yang ditaruh juga
jatuh di tanah tempat mereka kebetulan berhenti. Contohnya, peti sayur Mia tergeletak di rumput di bawah pohon sakura,
jauh dari lapaknya.

![Sebelum: peti Mia tergeletak di rumput, jauh dari lapaknya](img/102/sebelum-peti-di-rumput.png)

Praffi memilih pendekatan A (kerja yang ada akhirnya), ditambah dua perbaikan kecil:

1. villager yang diam tidak lagi berbalik-balik sendiri;
2. kaki villager melangkah secepat yang digambar di sheet-nya.

Desainnya ada di `docs/superpowers/specs/2026-12-04-villager-jobs-design.md`.

## Yang dikerjakan

- **Kerja yang ada akhirnya.**
  - Setiap villager yang membawa barang sekarang punya jumlah putaran (`Laps`).
  - Tumpukan di titik ambil berkurang satu barang setiap putaran.
  - Setiap barang ditaruh di titiknya sendiri di tujuan, atau dibawa masuk lewat pintu.
  - Setelah putaran terakhir, villager mengerjakan satu hal sampai fase berakhir (`Then`).
  - Progresnya diingat selama fase itu. Kalau Satria keluar lalu masuk lagi, tumpukan dan barang yang sudah ditaruh
    tetap sama.
- **Sebelas kerja di `Places.cs`.**

  | Siapa | Putaran | Ambil dari | Taruh di | Lalu |
  |---|---|---|---|---|
  | Mia | 3 | tumpukan peti di depan rumahnya | ujung lapak sayurnya | menjaga lapak |
  | Porter | 4 | karung di halaman stasiun | dekat peti Helen | berdiri di samping tumpukan |
  | Baker (malam) | 3 | nampan di samping gerobak | masuk pintu toko roti | di pintu, membelakangi |
  | Baker (toko roti) | 3 | nampan di samping meja adonan | rak roti | menguleni adonan |
  | Nelayan | 3 | peti di kaki dermaga | depan rak ikan | berdiri di samping rak |
  | Pekerja garam | 3 | karung dari tambak | dekat gudang garam | menyapu |
  | Penjual bunga (senja) | 3 | pot di lapaknya | masuk pintunya | di pintu, membelakangi |
  | Buruh kebun | 3 | apel jatuh di bawah pohon | masuk peti | duduk di bawah pohon |
  | Penggembala kutu daun | 1 | ember di kandang | dekat tangga Nora | kembali ke kandang |
  | Pip | 2 | surat | diselipkan di bawah pintu | duduk di depan kantor pos |
  | Pembeli | 1 | keranjang, sekali keliling lapak | (dibawa) | melihat-lihat bunga |

  Penyiraman pagi penjual bunga di lapaknya dulu memakai pose `lift` tanpa membawa apa-apa, sehingga ada pot nyasar.
  Sekarang pose itu menjadi `water`.
- **Barang yang ditumpuk benar-benar terlihat bertumpuk.**
  - Di dunia ini, menaikkan tinggi (`h`) di `Art.World` hanya mendekatkan benda ke kamera, tidak menggesernya di layar.
  - Karena itu, peti kedua yang "naik 7 piksel" sebenarnya tergambar di titik yang sama dengan peti pertama, tepat di
    belakangnya, dan tidak kelihatan.
  - `Ant.SetDown` sekarang menggambar barang `z` piksel lebih tinggi di layar, pada garis tanah yang sama.
  - Barang juga sekarang berpusat di titiknya. Sebelumnya, sprite barang tergambar 10 piksel di depan kaki.
- **Langkah dan diam yang tenang** (dua commit sebelumnya di branch ini):
  - villager berjalan dengan kecepatan sheet-nya (`stride × fps`: jalan 30 piksel art per detik, membawa barang 27,
    lari 60), sedangkan Satria tetap 56;
  - jeda "menengok" dan "menarik napas" tidak lagi membalik sprite. Villager hanya berbalik ke arah kurir, teman di
    dekatnya, atau pekerjaannya.

![Mia: tumpukan peti di depan rumahnya](img/102/mia-tumpukan-peti.png)
![Mia: peti tersusun di ujung lapaknya](img/102/mia-peti-di-lapak.png)
![Porter: empat karung di samping peti Helen](img/102/porter-karung-di-peti-helen.png)
![Nelayan: peti tangkapan di depan rak ikan](img/102/nelayan-peti-di-rak.png)
![Baker malam: nampan di samping gerobak](img/102/baker-nampan-di-gerobak.png)

## Keputusan kecil

- **Barang ditaruh di tanah, di samping tempatnya, bukan di atas lapak.**
  - Desain menyebut "di atas lapak sayurnya", tetapi tinggi permukaan lapak tidak tercatat di peta relief.
  - Barang di atas lapak bisa terlihat melayang atau tenggelam.
  - Kalau nanti ingin di atas lapak, cukup posisinya yang diganti.
- **Rak roti di toko roti sudah penuh di gambar,** jadi nampan Baker dihitung masuk ke rak (hilang), tidak ditumpuk di
  lantai.
- **Pip duduk di depan tangga kantor pos, bukan di atas tangganya,** karena tangganya tidak bisa diinjak di peta
  jalan.
- **Pembeli menyimpan keranjangnya** saat berhenti melihat-lihat bunga, sama seperti villager lain saat berhenti.

## Cara dicek

- Tes baru gagal dulu, lalu lulus:
  - `VillagersTest.EveryJobAddsUp` gagal dengan "station: porter carries without end". Tes ini mengecek setiap
    villager yang membawa barang:
    - punya `Laps` dan `Then`;
    - tumpukan dan titik taruhnya berjumlah sama dengan `Laps`;
    - semua titik ada di dalam gambar tempatnya;
    - `Then` bisa dicapai oleh villager dan oleh kurir.
  - `VillagerJobsTest.ThePileShrinksAndTheDropsFill` sekarang mengecek bahwa karung kedua tergambar 7 piksel lebih
    tinggi di layar. Tes ini gagal dengan "Expected: 559 But was: 566" sebelum `SetDown` diperbaiki.
- Setiap tempat difoto dua kali dengan tes capture sementara (tidak di-commit): sekali dengan tumpukan penuh dan
  sekali setelah kerja selesai, dengan grid piksel art.
  - Dari foto itu, setiap titik tumpukan dan titik taruh dibaca dan diperbaiki sampai barang duduk di tempatnya.
  - Dua titik ternyata tertutup badan villager sendiri, yaitu peti Mia dan karung porter. Keduanya digeser.
  - Titik porter juga tidak bisa didekati kurir, dan ini tertangkap oleh tes.
- Suite PlayMode penuh di editor lewat Unity MCP: 129 dari 129 lulus.
