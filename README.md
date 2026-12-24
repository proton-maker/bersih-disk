# BersihDisk

Pembersih disk kecil untuk Windows 10/11, **terutama untuk programmer**. Yang dibersihkan kebanyakan cache alat developer yang bisa membengkak sampai puluhan GB: npm, pip, Yarn, uv, Gradle, emulator Android, dan Playwright. Pengguna biasa tetap bisa memakainya untuk file sementara dan file crash.

![Tampilan BersihDisk](docs/tampilan.png)

## Pakai

1. Unduh `BersihDisk.exe` dari halaman [Releases](../../releases/latest).
2. Jalankan. Aplikasi memindai dulu, belum menghapus apa pun.
3. Centang yang mau dibersihkan, klik **Bersihkan**, lalu setujui konfirmasinya.

Exe belum ditandatangani digital, jadi Windows SmartScreen bisa menampilkan peringatan (*More info* lalu *Run anyway*). Kalau ragu, build sendiri dari source.

## Yang dibersihkan

| Item | Dicentang dari awal | Akibat |
|---|---|---|
| Temp (yang tidak berubah 2 hari) | Ya | Aman |
| Temp Windows (yang tidak berubah 2 hari) | Ya | Aman, sebagian butuh Run as administrator |
| CrashDumps | Ya | Aman |
| Cache npm, pip, Yarn | Ya | Diunduh ulang saat dibutuhkan |
| Cache uv | Tidak | Tutup program Python dulu |
| Cache shader NVIDIA | Tidak | Game bisa patah-patah di awal |
| Cache Gradle | Tidak | Build pertama jadi lama |
| Browser Playwright | Tidak | Harus diinstal ulang |
| Model HuggingFace | Tidak | Harus diunduh ulang |
| Emulator Android (AVD) | Tidak | **Data di emulator hilang** |

Item yang foldernya tidak ada di PC tidak ditampilkan.

## Pengaman

- Penghapusan permanen, tidak lewat Recycle Bin, dan selalu minta konfirmasi.
- Hanya folder di daftar tetap di atas; tidak ada input path bebas.
- Junction dan symlink tidak ditelusuri.
- File yang sedang dipakai dilewati. Tidak ada proses yang dimatikan.
- Folder `claude*` di Temp dilewati.

## Build

Tidak perlu instal apa pun; memakai compiler bawaan .NET Framework.

```powershell
.\build.ps1
```

```powershell
.\test.ps1
```
