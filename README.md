# Image Adjuster (C# / .NET for Android)

## Cara dapat APK lewat GitHub (tanpa install apa pun)
1. Buat repository baru di github.com.
2. Upload SEMUA isi folder ini, termasuk folder `.github` (folder tersembunyi).
3. Buka tab Actions, tunggu "Build APK" selesai.
4. Unduh artifact `ImageAdjuster-apk`, ekstrak, pindahkan file .apk ke HP, lalu install
   (izinkan "install dari sumber tidak dikenal").

Kalau folder `.github` tidak ikut terupload: Add file > Create new file, ketik nama
`.github/workflows/build-apk.yml`, lalu tempel isi file tersebut.

## Lewat laptop
Visual Studio 2022/2026 dengan workload ".NET Multi-platform App UI development"
(butuh .NET 10), buka FotoEditor.Mobile.csproj, lalu Run.

Minimal Android 10. APK ditandatangani dengan kunci debug: cukup untuk demo tugas.
