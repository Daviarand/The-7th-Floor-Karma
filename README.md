# The 7th Floor Karma

Game survival horror sudut pandang orang pertama yang dibuat dengan Unity. Seorang anak yang baru saja menyakiti ibunya masuk ke lift untuk pergi, tetapi lift itu berhenti di Lantai 7: tiruan rumahnya yang terdistorsi oleh rasa bersalah. Sesosok patung malaikat yang menangis memburunya setiap kali ia memalingkan muka.

## Cara bermain

1. Pilih kesulitan, lalu kamu mulai di lobi. Lift terkunci dengan tiga lubang kunci.
2. Cari 3 kunci. Letaknya selalu di dalam perabot yang bisa dibuka (laci, lemari, peti, kulkas), di tiga ruangan berbeda, dan berganti setiap permainan. Tiap laci dan tiap pintu dibuka sendiri-sendiri; laci terdengar lebih pelan daripada pintu lemari atau tutup peti.
3. Angel membeku selama kamu menatapnya, dan bergerak saat kamu berpaling. Jangan terlalu lama: lampu bisa padam sekejap.
4. Tepi layar memerah dari arah ia mendekat tanpa terlihat. Segera menoleh.
5. Ia melihat ke depan dan mendengar. Lari dan pintu memancingnya. Berjalan jauh lebih sunyi, dan jongkok hampir tidak terdengar; di balik meja atau sofa, yang jongkok juga tidak ia lihat. Koin yang mengenainya membuat langkahnya melambat 6 detik.
6. Bersembunyilah di loker atau lemari sebelum ia melihatmu. Setiap loker hanya aman dua kali.
7. Setiap kunci membuat Angel semakin cepat, dan rumahnya sedikit demi sedikit berubah menjadi batu.
8. Setelah kunci ketiga, HP-mu mati, semua loker rusak, dan lift terbuka. Lari!

Peta di HP mulai gelap. Hanya bagian di sekitarmu yang terang, dan peta tidak pernah menunjukkan letak kunci atau Angel. Di dalam perabot juga ada baterai, koin, dan tujuh catatan Ibu; catatan yang sudah ditemukan bisa dibaca lagi dari menu jeda.

Jika nyawamu habis, lantai yang sama diulang dengan letak kunci baru.

### Tiga putaran

Lolos lewat lift bukan berarti bebas. Lift selalu kembali ke lantai 7 sampai putaran ketiga selesai, lalu ceritanya berakhir di kamar Ibu.

| Putaran | Angel | Baterai | Lampu |
|---|---|---|---|
| 1 | Sesuai kesulitan | 5 | Semua hidup |
| 2 | 10% lebih cepat | 4 | Semua hidup |
| 3 | 20% lebih cepat | 3 | Seperempat mati sejak awal |

Permainan disimpan otomatis di awal tiap percobaan. Tombol LANJUTKAN di menu utama meneruskannya dari lift. Setelah ending tampil waktu bermain, jumlah mati, catatan yang ditemukan, dan rekor waktu untuk tiap kesulitan di komputer itu.

| Kesulitan | Nyawa | Angel | Peta | Petunjuk kunci |
|---|---|---|---|---|
| Mudah | 3 | Lebih lambat | Mengingat jalan yang dilewati | Diberi tahu jika ada kunci di ruangan |
| Sedang | 3 | Normal | Mengingat jalan yang dilewati | Tidak ada |
| Sulit | 2 | Lebih cepat | Melupakan jalan di belakangmu | Tidak ada |

## Kontrol

| Tombol | Fungsi |
|---|---|
| WASD / Mouse | Bergerak / melihat |
| Shift | Lari (memakai stamina) |
| Ctrl | Tahan untuk jongkok: lambat, hampir tanpa suara, dan tertutup meja atau sofa |
| E | Ambil benda, buka pintu dan perabot, baca catatan, sembunyi, masuk lift |
| F | Senter (baterainya terbatas) |
| G | Tahan untuk membidik, lepas untuk melempar koin; klik kanan untuk batal |
| M atau Tab | Angkat atau simpan HP |
| Spasi | Lewati cutscene (tahan saat ending) |
| Esc | Jeda dan pengaturan (volume, kepekaan mouse) |

## Menjalankan project

1. Pasang Unity **6000.2.7f2** dan Git LFS.
2. Clone repositori ini, lalu tambahkan foldernya di Unity Hub.
3. Buka `Assets/Scenes/MainMenuScene.unity`, lalu tekan Play.

Menu **Floor7** di editor:

| Menu | Fungsi |
|---|---|
| 1. Buat Prefab | Membuat ulang ruangan, dinding, pintu, dan benda di `Assets/Prefabs/Floor7` |
| 2. Siapkan MainScene | Memasang lantai, UI, dan referensi di `MainScene` |
| 3. Foto Lantai | Memotret denah dan ruangan ke `Library/Floor7Preview` |
| 4. Build Windows | Membuat file `.exe` |
| 4b. Build untuk Expo | Sama, tetapi tanpa tombol DEVELOPER, di folder terpisah |
| 5. Siapkan Menu | Memasang menu utama |
| 6. Siapkan Cutscene dan Ending | Membuat ulang `IntroCutscene`, `OutroCutscene`, dan `EndingScene` |
| 7. Foto Adegan | Memotret tiap gerakan kamera cutscene ke `Library/Floor7Preview` |

`Floor7Art.Import` membuat ulang prefab model dari `Assets/Art/Models`. Menu 1, 2, 5, dan 6 menimpa perubahan manual pada prefab, UI, dan scene yang dibuatnya.

Nama tim untuk kredit ditulis di `Assets/Resources/Floor7/Tim.txt`, satu nama per baris, lalu jalankan menu 6. Selama masih kosong, bagian itu tidak tampil.

### Mode developer

Tombol DEVELOPER di pojok kanan bawah menu utama memulai permainan tanpa cutscene. Tekan F1 untuk membuka panel: kebal, koin dan baterai tidak habis, lari cepat, buka seluruh peta, hentikan Angel, pindah ke kunci, lift, atau ruangan mana pun, lompat ke putaran, cutscene, atau ending, dan mulai ulang dengan kesulitan lain. Mode ini tidak pernah menyentuh simpanan dan rekor.

## Struktur script

| Lokasi | Isi |
|---|---|
| `Assets/Scripts/Floor7/Layout` | Denah acak, pemeriksa jalur, dan pemilihan ruangan kunci |
| `Assets/Scripts/Floor7/Run` | Status putaran: kunci, nyawa, koin, aturan tiap kesulitan dan putaran cerita, simpanan, rekor |
| `Assets/Scripts/Floor7/Cutscene` | Sutradara intro, adegan lift, dan ending yang bisa dimainkan |
| `Assets/Scripts/Floor7/World` | Membangun lantai, isi perabot, lampu, peta gelap, dan tahap kutukan |
| `Assets/Scripts/Floor7/Angel` | Otak, indra, gerakan Angel, dan jumpscare |
| `Assets/Scripts/Floor7/Player` | Gerakan, senter, lemparan koin, bersembunyi |
| `Assets/Scripts/Floor7/Interaction` | Pintu, perabot yang bisa dibuka, loker, kunci, koin, baterai, lift, tombol E |
| `Assets/Scripts/Floor7/Notes` | Catatan Ibu: isi, pembaca, dan daftarnya |
| `Assets/Scripts/Floor7/Dev` | Mode developer |
| `Assets/Scripts/Floor7/UI` | HUD, HP, pesan, pengaturan, tombol menu, layar hasil, dan kredit |
| `Assets/Scripts/GameManager.cs` | Alur permainan dan pemberitahuan ke pemain |
| `Assets/Editor/Floor7Setup*.cs` | Pembuat prefab, scene, dan pasca-proses |
| `Assets/Art` | Model, tekstur, material, dan shader `Floor7/Kutukan` |
| `Tools/Blender`, `Tools/Tekstur` | Skrip pembuat model dan tekstur di `Assets/Art` |
| `Assets/Tests` | Tes otomatis (Window > General > Test Runner) |

### Mengukur FPS

Jalankan hasil build dengan `The7thFloorKarma.exe -screen-width 1920 -screen-height 1080 -floor7fps hasil.txt`. Game berkeliling sendiri sekitar dua menit, memutar ending dan pembuka, menulis hasilnya, lalu keluar. Pada RTX 3050 Laptop 1080p rata-ratanya sekitar 80-125 FPS di labirin dan 140-170 FPS di cutscene.

Build Windows sengaja memakai Direct3D 11. Dengan Direct3D 12 di Unity 6000.2.7f2, memori game naik terus selama di labirin.

## Teknologi dan aset

Unity 6 (URP), AI Navigation, TextMeshPro, Blender 5. Daftar aset dan lisensinya ada di [CREDITS.md](CREDITS.md).
