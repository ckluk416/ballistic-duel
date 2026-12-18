# Ballistic Duel

Game artileri bergiliran yang memakai metode numerik sebagai mekanik inti. Pemain dan AI saling menembak di atas medan berbukit. Lintasan peluru dihitung dengan Euler atau Runge–Kutta orde 4, AI mencari sudut tembak dengan metode bagi dua atau secant, profil angin berlapis diestimasi dari stasiun sensor dengan interpolasi atau regresi, dan luas kawah ledakan diestimasi dengan Monte Carlo. Game dapat ditampilkan dalam 2D atau 3D.

Tugas Besar Komputasi Numerik (25TI3101), D-4 Teknik Informatika, Politeknik Negeri Bandung.

![Tembakan RK4 h = 0,05 s yang mengenai AI](docs/screenshots/rk4-h0.05-hit.png)

## Metode numerik

| Modul | Metode | Lokasi kode | Dampak di game |
| --- | --- | --- | --- |
| 7 | Euler dan Runge–Kutta orde 4 untuk PDB gerak peluru dengan hambatan linear dan angin | `src/Numerik/Modul7/` | Titik jatuh peluru dan damage. Euler dengan langkah besar membuat tembakan bergeser dari lintasan acuan. |
| 3 | Bagi dua dan secant untuk mencari sudut yang membuat selisih titik jatuh terhadap target bernilai nol | `src/Numerik/Modul3/` | Akurasi tembakan AI. Batas iterasi dan toleransi menentukan seberapa dekat AI mengenai pemain. |
| 8 | Interpolasi Lagrange, regresi linear, dan kuadrat terkecil orde 2 untuk profil angin dari stasiun sensor berderau | `src/Numerik/Modul8/` | AI dan pratinjau tembakan pemain memakai profil angin hasil estimasi, sedangkan peluru bergerak dalam angin sebenarnya. Estimasi yang buruk membuat AI meleset. |
| 9 | Monte Carlo hit-or-miss untuk luas bagian piringan ledakan yang tertanam di tanah | `src/Numerik/Modul9/` | Fraksi terkubur mengubah damage, dan setiap ledakan meninggalkan kawah yang mengubah medan untuk giliran berikutnya. |

### Model gerak peluru

```text
dx/dt  = vx
dy/dt  = vy
dvx/dt = −k (vx − w(y))
dvy/dt = −g − k vy
```

dengan g = 9,81 m/s² dan k = 0,06 1/s. Pada profil angin seragam, w konstan antara −6 dan 6 m/s dan sistem ini punya solusi tertutup yang dipakai sebagai acuan galat. Pada profil angin berlapis, w(y) = W + S·tanh((y − 60)/20) dengan geser S antara −6 dan 6 m/s, dan acuannya adalah RK4 dengan h = 0,001 s. Jalur acuan tampil sebagai garis putih tipis dan titik jatuhnya ditandai silang.

Deteksi tumbukan memeriksa delapan titik interpolasi Hermite di setiap langkah, jadi langkah yang besar tidak dapat menembus bukit atau tepi kawah.

### Profil angin

Stasiun sensor diletakkan merata pada ketinggian 20 sampai 120 m. Setiap stasiun membaca angin sebenarnya ditambah derau seragam. Ketinggian dinormalisasi ke [−1, 1] sebelum dicocokkan supaya sistem persamaan normal tetap terkondisi baik, dan estimasi di luar rentang stasiun memakai nilai tepi.

| Lagrange, 5 stasiun, derau 3 m/s: AI meleset 0,91 m | Kuadrat terkecil orde 2, kondisi sama: AI meleset 0,16 m |
| --- | --- |
| ![Lagrange](docs/screenshots/wind-lagrange-5-noise3.png) | ![Kuadrat terkecil](docs/screenshots/wind-quadratic-5-noise3.png) |

### Kawah Monte Carlo

Setiap ledakan diwakili piringan berjari-jari 4 m di titik jatuh. Sampel diambil seragam di kotak 8 × 8 m (x lebih dulu, lalu y), dan luas terkubur adalah luas kotak dikali proporsi sampel yang berada di dalam piringan dan di bawah permukaan. Damage dikali 1,5 − fraksi terkubur, dibatasi antara 0,5 dan 1,5. Acuan luas dihitung dengan kuadratur titik tengah 20.000 irisan. Kawah sedalam 2 m kemudian diukir ke medan.

| Euler, h = 0,2 s: meleset 9,49 m | Kawah N = 100 dan sampelnya |
| --- | --- |
| ![Euler h = 0,2 s](docs/screenshots/euler-h0.2-miss.png) | ![Kawah Monte Carlo](docs/screenshots/crater-mc-n100.png) |

### Tampilan 3D

Renderer 3D menggambar keadaan pertandingan yang sama: medan diekstrusi, kawah tampil sebagai parit, dan tiang stasiun angin menunjukkan bacaan sensor. Tombol V berpindah antara 2D dan 3D kapan saja.

![Tampilan 3D](docs/screenshots/view-3d.png)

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
| 1–9, 0, M | Mengganti konfigurasi di menu |
| Enter | Mulai pertandingan, atau kembali ke menu dari layar hasil |
| Kiri / Kanan | Menaikkan atau menurunkan sudut |
| Atas / Bawah | Menaikkan atau menurunkan daya |
| Shift | Mempercepat perubahan sudut dan daya |
| Spasi | Menembak |
| G | Menampilkan atau menyembunyikan jalur acuan |
| V | Berpindah antara tampilan 2D dan 3D |
| R | Kembali ke menu |
| Esc | Keluar |

### Konfigurasi

| Tombol | Pilihan | Nilai |
| --- | --- | --- |
| 1 | Integrator lintasan | Euler, RK4 |
| 2 | Ukuran langkah h | 0,5; 0,2; 0,1; 0,05; 0,01 s |
| 3 | Metode bidik AI | Bagi dua, secant |
| 4 | Toleransi AI | 0,5; 0,05 m |
| 5 | Batas iterasi AI | 2, 4, 8, 30 |
| 6 | Seed | 42, 7, 91 |
| 7 | Profil angin | Seragam, berlapis |
| 8 | Estimasi angin | Lagrange, regresi linear, kuadrat terkecil orde 2 |
| 9 | Jumlah stasiun | 3, 5, 9 |
| 0 | Derau sensor | 0; 1; 3 m/s |
| M | Kawah Monte Carlo | Mati, N = 100, 1.000, 10.000 |
| V | Tampilan | 2D, 3D |

Seed yang sama menghasilkan urutan angin, bacaan sensor, dan sampel Monte Carlo yang sama, jadi satu konfigurasi dapat diulang dengan hasil identik. Dengan profil angin seragam dan kawah mati, hasil pertandingan sama dengan versi yang hanya memakai Modul 7 dan 3.

### Menyimpan tangkapan layar percobaan

Mode `--capture` menjalankan pertandingan dengan tembakan pemain yang tetap, lalu menyimpan setiap layar ke folder yang dipilih. Semua pilihan menu tersedia sebagai argumen.

```powershell
dotnet run --project src/Game -- --capture out/lagrange --method rk4 --h 0.05 --aim secant --tol 0.05 --budget 30 --seed 42 --wind layered --fit lagrange --stations 5 --noise 3 --mc 1000 --view 3d --angle 30.2 --power 65 --turns 1
```

| Argumen | Nilai |
| --- | --- |
| `--method` | `euler`, `rk4` |
| `--h`, `--tol`, `--budget`, `--seed` | nilai dari tabel konfigurasi |
| `--aim` | `bisection`, `secant` |
| `--wind` | `uniform`, `layered` |
| `--fit` | `lagrange`, `linear`, `quadratic` |
| `--stations`, `--noise`, `--mc` | nilai dari tabel konfigurasi, `--mc 0` untuk mati |
| `--view` | `2d`, `3d` |
| `--angle`, `--power`, `--turns` | sudut, daya, dan jumlah giliran tembakan pemain |

## Pengujian

```powershell
dotnet test
```

Uji unit di `tests/Numerik.Tests` mencakup:

- Satu langkah Euler dan RK4 yang dibandingkan dengan hitungan tangan, solusi tertutup, jangkauan tanpa hambatan, dan orde konvergensi.
- Langkah besar yang tidak menembus punggung bukit tipis.
- Iterasi bagi dua dan secant pada f(x) = x² − 2 dan bracket sudut AI untuk semua angin.
- Interpolasi Lagrange, regresi linear, kuadrat terkecil orde 2, dan eliminasi Gauss yang dibandingkan dengan hitungan tangan.
- Estimasi angin yang melewati setiap stasiun, perbaikan galat saat stasiun bertambah, dan overfitting Lagrange saat sensor berderau.
- Monte Carlo yang dibandingkan dengan sampel yang dihitung tangan, luas acuan untuk piringan setengah, penuh, dan kosong, serta batas empat galat baku.
- Determinisme pertandingan dan angka konfigurasi bawaan yang tidak berubah.

## Data percobaan

Program `tools/Experiments` mencetak tabel galat, iterasi, dan estimasi yang dipakai di laporan.

```powershell
dotnet run --project tools/Experiments -- modul7
dotnet run --project tools/Experiments -- modul3
dotnet run --project tools/Experiments -- modul8
dotnet run --project tools/Experiments -- modul9
```

## Struktur proyek

```text
src/Numerik/        metode numerik dan aturan pertandingan, tanpa ketergantungan grafis
  Modul7/           State, BallisticModel, Integrator, Trajectory, Analytic
  Modul3/           RootFinder, AimSolver
  Modul8/           Interpolation, LeastSquares, GaussianElimination, WindFit
  Modul9/           BlastArea
  Simulation/       Arena, Battle, Terrain, Weather, Reference
src/Game/           antarmuka Raylib-cs: menu, input, HUD, renderer 2D dan 3D
  assets/fonts/     font Atkinson Hyperlegible dan lisensinya
tests/Numerik.Tests uji unit xUnit
tools/Experiments   pencetak tabel percobaan
docs/screenshots    tangkapan layar
```

Semua perhitungan berada di `src/Numerik`, terpisah dari tampilan. Kedua renderer hanya membaca keadaan pertandingan melalui `IBattleRenderer`.

## Aset

Teks antarmuka memakai font [Atkinson Hyperlegible](https://github.com/google/fonts/tree/main/ofl/atkinsonhyperlegible) karya Braille Institute of America, dirilis dengan SIL Open Font License 1.1. Salinan lisensinya ada di `src/Game/assets/fonts/OFL.txt`.
