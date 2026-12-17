# Ballistic Duel

Game artileri 2D bergiliran yang memakai metode numerik sebagai mekanik inti. Pemain dan AI saling menembak di atas medan berbukit dengan angin yang berubah setiap giliran. Lintasan peluru dihitung dengan Euler atau Runge–Kutta orde 4, dan AI menentukan sudut tembaknya dengan metode bagi dua atau secant.

Tugas Besar Komputasi Numerik (25TI3101), D-4 Teknik Informatika, Politeknik Negeri Bandung.

![Tembakan RK4 h = 0,05 s yang mengenai AI](docs/screenshots/rk4-h0.05-hit.png)

## Metode numerik

| Modul | Metode | Lokasi kode | Dampak di game |
| --- | --- | --- | --- |
| 7 | Euler dan Runge–Kutta orde 4 untuk PDB gerak peluru dengan hambatan linear dan angin | `src/Numerik/Modul7/` | Titik jatuh peluru dan damage. Euler dengan langkah besar membuat tembakan bergeser dari lintasan analitik. |
| 3 | Bagi dua dan secant untuk mencari sudut yang membuat selisih titik jatuh terhadap target bernilai nol | `src/Numerik/Modul3/` | Akurasi tembakan AI. Batas iterasi dan toleransi menentukan seberapa dekat AI mengenai pemain. |

Model gerak peluru:

```text
dx/dt  = vx
dy/dt  = vy
dvx/dt = −k (vx − w)
dvy/dt = −g − k vy
```

dengan g = 9,81 m/s², k = 0,06 1/s, dan angin w antara −6 dan 6 m/s. Sistem ini punya solusi tertutup, dan game memakainya sebagai acuan galat. Jalur analitik tampil sebagai garis putih tipis dan titik jatuhnya ditandai silang.

| Euler, h = 0,2 s: meleset 9,49 m | Secant, batas 4 iterasi: AI kena dalam 2 iterasi |
| --- | --- |
| ![Euler h = 0,2 s](docs/screenshots/euler-h0.2-miss.png) | ![AI secant](docs/screenshots/ai-secant-budget4.png) |

## Kebutuhan

- .NET SDK 10
- Windows, Linux, atau macOS dengan dukungan OpenGL 3.3

Raylib-cs dipasang otomatis oleh NuGet saat build.

## Menjalankan

```powershell
dotnet run --project src/Game
```

### Kontrol

| Tombol | Fungsi |
| --- | --- |
| 1–6 | Mengganti konfigurasi di menu |
| Enter | Mulai pertandingan, atau kembali ke menu dari layar hasil |
| Kiri / Kanan | Menaikkan atau menurunkan sudut |
| Atas / Bawah | Menaikkan atau menurunkan daya |
| Shift | Mempercepat perubahan sudut dan daya |
| Spasi | Menembak |
| G | Menampilkan atau menyembunyikan jalur analitik |
| R | Kembali ke menu |
| Esc | Keluar |

### Konfigurasi

| Pilihan | Nilai |
| --- | --- |
| Integrator lintasan | Euler, RK4 |
| Ukuran langkah h | 0,5; 0,2; 0,1; 0,05; 0,01 s |
| Metode bidik AI | Bagi dua, secant |
| Toleransi AI | 0,5; 0,05 m |
| Batas iterasi AI | 2, 4, 8, 30 |
| Seed angin | 42, 7, 91 |

Seed yang sama menghasilkan urutan angin yang sama, jadi satu konfigurasi dapat diulang dengan hasil identik.

### Menyimpan tangkapan layar percobaan

Mode `--capture` menjalankan satu pertandingan dengan tembakan pemain yang tetap, lalu menyimpan setiap layar ke folder yang dipilih.

```powershell
dotnet run --project src/Game -- --capture out/rk4 --method rk4 --h 0.05 --aim bisection --tol 0.5 --budget 4 --seed 42 --angle 30.2 --power 65 --turns 1
```

## Pengujian

```powershell
dotnet test
```

Uji unit di `tests/Numerik.Tests` mencakup:

- Satu langkah Euler dan RK4 yang dibandingkan dengan hitungan tangan.
- Solusi tertutup tanpa hambatan dan dengan hambatan sangat kecil.
- Jangkauan tanpa hambatan terhadap rumus v² sin 2θ / g.
- Orde konvergensi Euler (rasio galat sekitar 2) dan RK4 (rasio galat sekitar 16) ketika h dibagi dua.
- Iterasi bagi dua dan secant pada f(x) = x² − 2 dibandingkan dengan hitungan tangan.
- Bracket sudut AI yang selalu memuat perubahan tanda untuk angin −6 sampai 6 m/s.
- Determinisme pertandingan untuk seed yang sama.

## Data percobaan

Program `tools/Experiments` mencetak tabel galat dan iterasi yang dipakai di laporan.

```powershell
dotnet run --project tools/Experiments -- modul7
dotnet run --project tools/Experiments -- modul3
```

## Struktur proyek

```text
src/Numerik/        metode numerik dan aturan pertandingan, tanpa ketergantungan grafis
  Modul7/           State, BallisticModel, Integrator, Trajectory, Analytic
  Modul3/           RootFinder, AimSolver
  Simulation/       Arena, Battle
src/Game/           antarmuka Raylib-cs: menu, input, renderer 2D
tests/Numerik.Tests uji unit xUnit
tools/Experiments   pencetak tabel percobaan
docs/screenshots    tangkapan layar
```

Semua perhitungan berada di `src/Numerik`, terpisah dari renderer. Renderer hanya membaca keadaan pertandingan melalui `IBattleRenderer`.
