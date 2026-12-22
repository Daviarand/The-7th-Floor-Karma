# The 7th Floor Karma

Game survival horror sudut pandang orang pertama yang dibuat dengan Unity. Seorang anak yang baru saja menyakiti ibunya masuk ke lift untuk pergi, tetapi lift itu berhenti di Lantai 7: tiruan rumahnya yang terdistorsi oleh rasa bersalah. Sesosok patung malaikat yang menangis memburunya setiap kali ia memalingkan muka.

## Cara bermain

1. Kamu mulai di lobi. Lift terkunci dengan tiga lubang kunci.
2. Cari 3 kunci di dalam ruangan. Letaknya berbeda setiap permainan.
3. Angel membeku selama kamu menatapnya, dan bergerak saat kamu berpaling.
4. Setiap kunci membuat Angel semakin cepat.
5. Setelah kunci ketiga, HP mati dan lift terbuka. Lari!

Kamu punya 3 nyawa. Jika habis, lantai yang sama diulang dengan letak kunci baru.

## Kontrol

| Tombol | Fungsi |
|---|---|
| WASD / Mouse | Bergerak / melihat |
| Shift | Lari (memakai stamina) |
| E | Ambil kunci, buka pintu, masuk lift |
| M | Buka atau tutup peta HP |
| Esc | Pause |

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

Menu 1 dan 2 menimpa perubahan manual pada prefab dan UI yang dibuatnya.

## Struktur script

| Lokasi | Isi |
|---|---|
| `Assets/Scripts/Floor7/Layout` | Denah acak, pemeriksa jalur, dan pemilihan ruangan kunci |
| `Assets/Scripts/Floor7/Run` | Status putaran: kunci, nyawa, koin |
| `Assets/Scripts/Floor7/World` | Membangun lantai, lampu, dan efek |
| `Assets/Scripts/Floor7/Interaction` | Pintu, kunci, koin, lift, tombol E |
| `Assets/Scripts/GameManager.cs` | Alur permainan dan pemberitahuan ke pemain |
| `Assets/Editor/Floor7Setup*.cs` | Pembuat prefab dan scene |
| `Assets/Tests` | Tes otomatis (Window > General > Test Runner) |

## Teknologi dan aset

Unity 6 (URP), AI Navigation, TextMeshPro. Model: Weeping Angel, Mobile Phone, Stylized Hand Painted Dungeon.
