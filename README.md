# The 7th Floor Karma

Game survival horror sudut pandang orang pertama yang dibuat dengan Unity. Seorang anak yang baru saja menyakiti ibunya masuk ke lift untuk pergi, tetapi lift itu berhenti di Lantai 7: tiruan rumahnya yang terdistorsi oleh rasa bersalah. Sesosok patung malaikat yang menangis memburunya setiap kali ia memalingkan muka.

## Cara bermain

1. Kamu mulai di lobi. Lift terkunci dengan tiga lubang kunci.
2. Cari 3 kunci di dalam ruangan. Letaknya berbeda setiap permainan.
3. Angel membeku selama kamu menatapnya, dan bergerak saat kamu berpaling. Jangan terlalu lama: lampu bisa padam sekejap.
4. Tepi layar memerah dari arah ia mendekat tanpa terlihat. Segera menoleh.
5. Ia melihat ke depan dan mendengar. Lari dan pintu memancingnya. Berjalan pelan jauh lebih sunyi. Koin yang mengenainya membuat langkahnya melambat 6 detik.
6. Bersembunyilah di loker atau lemari sebelum ia melihatmu. Setiap loker hanya aman dua kali.
7. Setiap kunci membuat Angel semakin cepat, dan rumahnya sedikit demi sedikit berubah menjadi batu.
8. Setelah kunci ketiga, tablet mati, semua loker rusak, dan lift terbuka. Lari!

Kamu punya 3 nyawa. Jika habis, lantai yang sama diulang dengan letak kunci baru.

## Kontrol

| Tombol | Fungsi |
|---|---|
| WASD / Mouse | Bergerak / melihat |
| Shift | Lari (memakai stamina) |
| E | Ambil benda, buka pintu, sembunyi, masuk lift |
| F | Senter (baterainya terbatas) |
| G | Tahan untuk membidik, lepas untuk melempar koin; klik kanan untuk batal |
| M atau Tab | Angkat atau simpan tablet peta |
| Spasi | Lewati cutscene |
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
| 5. Siapkan Menu dan Cutscene | Memasang menu utama dan huruf cutscene |

`Floor7Art.Import` membuat ulang prefab model dari `Assets/Art/Models`. Menu 1 dan 2 menimpa perubahan manual pada prefab dan UI yang dibuatnya.

## Struktur script

| Lokasi | Isi |
|---|---|
| `Assets/Scripts/Floor7/Layout` | Denah acak, pemeriksa jalur, dan pemilihan ruangan kunci |
| `Assets/Scripts/Floor7/Run` | Status putaran: kunci, nyawa, koin |
| `Assets/Scripts/Floor7/World` | Membangun lantai, lampu, dan tahap kutukan |
| `Assets/Scripts/Floor7/Angel` | Otak, indra, gerakan Angel, dan jumpscare |
| `Assets/Scripts/Floor7/Player` | Gerakan, senter, lemparan koin, bersembunyi |
| `Assets/Scripts/Floor7/Interaction` | Pintu, loker, kunci, koin, baterai, lift, tombol E |
| `Assets/Scripts/Floor7/UI` | HUD, pesan, pengaturan, dan tombol menu |
| `Assets/Scripts/GameManager.cs` | Alur permainan dan pemberitahuan ke pemain |
| `Assets/Editor/Floor7Setup*.cs` | Pembuat prefab, scene, dan pasca-proses |
| `Assets/Art` | Model, tekstur, material, dan shader `Floor7/Kutukan` |
| `Tools/Blender`, `Tools/Tekstur` | Skrip pembuat model dan tekstur di `Assets/Art` |
| `Assets/Tests` | Tes otomatis (Window > General > Test Runner) |

### Mengukur FPS

Jalankan hasil build dengan `The7thFloorKarma.exe -screen-width 1920 -screen-height 1080 -floor7fps hasil.txt`. Game berkeliling sendiri sekitar satu menit, menulis hasilnya, lalu keluar. Pada RTX 3050 Laptop 1080p rata-ratanya sekitar 100-120 FPS.

## Teknologi dan aset

Unity 6 (URP), AI Navigation, TextMeshPro, Blender 5. Daftar aset dan lisensinya ada di [CREDITS.md](CREDITS.md).
