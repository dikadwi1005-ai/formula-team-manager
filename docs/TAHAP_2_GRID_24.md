# Tahap 2 — grid 24 mobil / 0.5.3

Implementasi sesuai spesifikasi yang disetujui, pada Java/LibGDX native saja.

- Roster JSON 11 tim, simulasi per sesi immutable, custom team dengan identitas dan dua pembalap fiktif. 22/24 mode berbeda dan tidak menggusur tim sebelumnya.
- Grid/pit geometry dipakai bersama renderer dan simulation. Standings, qualifying, results, timing page terakhir P23–24 dan kamera dinamis.
- Save v2 berdasarkan stable IDs, v1 asli tetap tersimpan, backup/recovery dan mode standard/custom terpisah; save rusak tidak otomatis ditimpa. Konfigurasi perangkat dipertahankan.
- Panel tim, klasemen, karier, settings, profiler diekstraksi dari PitwallGame. Model mobil dan venue existing dipertahankan.
- Profiler dibuka dengan menekan angka FPS di race/HQ. Settings: PROFILER ON. P95, FPS, p50, Java heap, CPU sim/render dan GL draw calls; GPU/allocations tidak diklaim terukur. Target 60 FPS Balanced pada POCO F3 tetap harus diuji langsung.
- Pengurangan allocation dilakukan untuk tyre-factor lookup, sort race dan quaternion roda. Event/radio/UI legacy masih mempunyai allocation. Seluruh loop belum memenuhi zero allocation.
- Standings dan results menampilkan dua kolom 11/12 rows supaya tidak menyembunyikan peserta; timing memakai 11 rows per page.
- Test baru: Stage2GridTest (12), CareerSaveStoreTest (3). Legacy 12 tests tidak dimodifikasi. Desktop preview mencakup standard dan custom termasuk screenshot creator, standings, qualifying, timing page ketiga, kamera dan results.
- Build: gradle -p native --no-daemon :core:test :android:assembleDebug. GitHub Actions menjalankan test, desktop smoke dan APK signing verification. Status jangan disimpulkan dari commit ini; lihat run terkait.

## Pengujian perangkat
Pasang APK 0.5.3 sebagai update bila signing cocok; sebelum uninstall atau clear data, backup save. Buka HQ > Change Team > Create Your Team, isi nama kode warna enam digit, dua driver dan nomor unik, Create 24-Car Career. Jalankan quick race dan career race; cek P23–24 di Timing, kamera, hasil. Tutup dan buka aplikasi; pilih kembali tim ke-12; pastikan save. Pindah ke salah satu 11 tim lama; cek roster 22 dan save lama. Buka FPS profiler pada Balanced; catat frame-time p95, FPS, heap, draw calls, scale, preset, thermal selama 20 menit; ulangi 22/24 dan High/Ultra bila diperlukan.

T6 PARTIAL: editor livery/logo lengkap, kontrak engine, staf, sponsor dan R&D sendiri merupakan tahap lanjutan, bukan tombol palsu. Tidak ada claim 60 FPS aktual pada HP. Tidak ada pengubahan Godot, aset proprietary atau layout venue.

## Koreksi geometri dari CI pertama
Montreal (pitSpan 103 m) dan Monaco (136 m) sebelumnya menghasilkan spacing 3,502 m dan 4,624 m. Mode 24 mobil kini menggunakan jarak minimum 5,1 m dari grid-tuning.json, identik untuk sim dan renderer, dengan validasi bahwa box terakhir tetap di dalam pitSpan. Mode 22 tidak berubah; bentuk track/pit tidak berubah. Test 25 venue dipertahankan, ditambah regresi dua pit pendek.
