# TAHAP 1 — Spesifikasi fondasi grid 24 mobil dan identitas tim

Status: **DISETUJUI — implementasi Tahap 2 dimulai** (30 November 2026, WIB).
Tahap 0 dan cakupan perluasan sudah disetujui. Dokumen ini bukan implementasi. Ikuti [MASTER_PROMPT.md](MASTER_PROMPT.md). Tahap 2 hanya dimulai setelah persetujuan eksplisit. Spesifikasi awal telah disetujui; perubahan kode dan hasil verifikasi dicatat terpisah.

## 1. Tujuan tahap implementasi pertama
Mendukung mode karier 11 tim/22 mobil lama serta mode Create Your Team sebagai tim ke-12/24 mobil. Dua mode terpisah; karier lama tidak berubah diam-diam. Seluruh 11 tim dan venue lama dipertahankan. Pengguna dapat membuat identitas dasar dan dua pembalap tim tambahan, menjalankan practice, qualifying, race, hasil dan klasemen, serta menyimpan dan membuka kembali karier. Editor livery/logo lengkap, sistem kontrak, sponsor, atribut lengkap, dan power unit belum termasuk increment ini. Tidak ada tombol palsu untuk modul yang belum tersedia. T6 tetap PARTIAL sampai seluruh acceptance criteria fitur Create Your Team terpenuhi.

Engine tetap native/ (Java 17, LibGDX 1.13.1, gdx-gltf 2.2.1, OpenGL ES 3). Kode Godot di root tidak disentuh. Data awal adalah roster 2026 yang sekarang ada di repo; pembaruan musim dan kalender 2026 merupakan tahap tersendiri.

## 2. Bukti audit ulang
File di native/core/src/main/java/com/gridforge/race/:
- RaceSim.java: roster dan array 22/11, player slot 6–7, selectTeam menukar team slot 3, rank fallback 22, pit stall .30 + i/2 * .034, sort boxed Integer, event formatting dan array sementara di tick.
- Weekend.java: qualifying/grid berukuran 22, apply/update mengakses 6+i.
- Career.java: driverPoints/lastFinish 22, rivalLevel 11, record memvalidasi 22, save serialize versi 1 (17 field; indeks roster asli, bukan slot pemain).
- RaceControl.java: kandidat insiden rank 6–21 tetap, nama dan kontrol player dari global.
- RaceRenderer.java: scene/shadow 22, pit marks 11, grid marks 22; GaragePreview.java mengakses warna roster global.
- PitwallGame.java: lebih dari 66.000 karakter; pemilihan tim clamp 0–10, preference namespace gridforge-pitwall-v1, keys career-<teamChoice>, setup, kontrol, timing, standings, result map, kamera, dan daftar driver masih fixed.
- Track.java: geometri pitSpan = wrap(pitExit - pitEntry); backward braking envelope; rendering LibGDX bercampur dengan data geometri. Tidak ubah layout venue dalam increment ini.
- Test lama (12): RaceSimTest (3), WeekendTest (2), RaceControlTest (4), CareerTest (3). Tidak diperlemah atau dihapus.

## 3. Data dan pemetaan
SeasonRoster immutable (pure Java): schemaVersion=1, seasonYear=2026, mode STANDARD/CUSTOM, ordered team list, ordered driver list, stable teamId/driverId, driver number, display name, team code, color, seat association; stable driverId independen dari tim untuk transfer masa depan. data/season-2026.json berisi data 11 tim, 22 pembalap dan strength saat ini; data/grid-tuning.json menyimpan parameter numerik. ID custom unik dibuat sekali di form (UUID) dan dipersistensikan, tidak dibuat saat tick. Roster hasil validasi dibekukan selama weekend. ID tidak diturunkan dari nama, urutan klasemen, atau indeks array.
- N = 2 * T; T hanya 11 atau 12; N hanya 22 atau 24.
- Dense index untuk array, stable ID untuk save/result. Sim slot -> source driver index -> driverId; inverse map dibuat sekali saat setup. Tidak ada perubahan identitas saat pit, overtake, atau kamera berganti.
- Pertahankan permutasi legacy untuk mode 22: swap team index pilihan pengguna dan index 3; player slot diperoleh dari pemetaan, bukan literal 6/7. Mode 24 menambahkan source index 11; player custom dapat dipetakan ke pair slot legacy untuk konsistensi kompatibilitas. Semua modul produksi membaca snapshot roster yang sama; facade constructor/selectTeam lama hanya untuk kompatibilitas tes/default, tidak digunakan oleh sesi produksi yang sudah dibuat. Simulasi dua sesi berbeda tidak saling menimpa.
- Custom team form: nama 3–32 karakter, kode 2–4 huruf/angka unik, warna utama hex valid, 2 nama driver fiktif masing-masing 3–32 karakter dan nomor 1–99 unik dalam grid. Tolak duplikat kode/nomor, identitas kosong, dan nama di luar batas dengan pesan nyata. Dua driver diberi ID berbeda. Tidak mengganti pembalap faktual untuk mode standard. Profil custom dipersistenkan ke karier sendiri. Nama, warna, dan nomor tampil di pemilih tim, garage, track map/timing, race, hasil, klasemen. Gunakan model GLB independen yang sudah ada dengan pewarnaan sah (bukan asset final 12 mobil).
- Parameter awal simulasi custom team strength = 0.985; balance awal 38 juta credits, facilities [1,1,1], staff level 1, morale [75,75] sesuai struktur existing, bukan data tim nyata. Driver quality/skill memakai rumus lama sampai spesifikasi T1/R1 disetujui. Nilai awal semua di JSON untuk tuning; jangan mengubah kekuatan 11 tim lama dalam tahap ini.

## 4. Rumus dan invariant
1. Grid start: d(p) = -4 - 5.1*p meter (p indeks 0..N-1); lateral = -2.1 m untuk p genap, +2.1 m untuk p ganjil. P22=-111.1 m; P24=-121.3 m. Grid marker renderer dan sim memakai GridGeometry yang sama. Untuk semua 25 venue cek rentang posisi dan pit offset valid (finite).
2. Pit box: jarak dari pit entry = pitSpan * (0.30 + 0.034 * teamSlot). T11 terakhir 64.0%; T12 terakhir 67.4%; pitExit tidak berubah. Renderer memakai fungsi sama. Ukur jarak antarpit >= panjang marker; bila venue tertentu gagal, jangan menggeser atau memotong layout diam-diam: laporkan sebelum implementasi lanjutan. Pit queue/double-stack penuh berada di R6, tidak dinyatakan selesai.
3. Qualifying sementara (W2 existing, bukan Q1–Q3): baseline = sum(ds / max(18, trackSpeed)) + 2 detik. Rumus lawan existing dipertahankan untuk 22; gunakan (i - (N-2)/2)*0.086 + nextFloat()*0.85 detik pada mode baru, i=sim slot. Rumus pembalap pemain yang sudah ada = baseline + (0.94-confidence)*2.8 + offset 0.28/0.36 + random*0.2 - baseline*performanceBonus. Seed lama 2026 + hash(trackKey). Urut naik waktu; tie determinant stable order. Jangan menambahkan Q1/Q2/Q3 palsu.
4. Race classification: finish > 0 mendahului mobil belum finish, urut waktu finish naik; mobil belum finish urut distance turun; tie pertahankan urutan deterministik. Complete = finished == N dalam mekanisme sekarang. Posisi 1..N; invalid ID ditolak. Perhitungan poin race existing: P1–10 = [25,18,15,12,10,8,6,4,2,1]; lainnya 0; bila tidak classified, 0. ConstructorPoints = jumlah poin dua driver berdasarkan stable ID. Hasil wajib permutation N identitas unik, classified length N, expectedRound == currentRound. Duplicate car/driver, hasil out-of-bounds, wrong round atau replay record ditolak sebelum mutasi. Tie klasemen mempertahankan kebijakan ordering existing (index sumber stabil), countback resmi dibahas A2.
5. Seed: pertahankan seed race existing = 27 + course + (careerRace ? year*31 + round*11 : 0); race fixed step 0.1 s; input per tick dan roster identik menghasilkan checksum final identik pada lingkungan Java yang sama, independen FPS dan render. Gunakan random stream existing; jangan random dari UI/render. Kandidat insiden RaceControl = rank index 5 + nextInt(N-6), mempertahankan 16 kandidat untuk 22, 18 untuk 24 (bukan mobil pemimpin maupun paling akhir). Aturan skip existing tetap.
6. Pagination: page size 11 agar tampilan lama utuh; pageCount = ceil(N/11) => 2 (22) atau 3 (24). Range [page*11, min(N,(page+1)*11)); label dibuat dari rentang aktual. Panel timing, standings, grid qualifying, hasil dan pilihan kamera wajib menampilkan semua N tanpa clipped/akses indeks invalid. Touch area minimal 48dp dan safe area diuji POCO F3. Jangan ubah seluruh skin UI di increment ini.

## 5. Migrasi save
- Baca v1 dari key legacy per team. Interpretasi semicolon version 1 tepat 17 field menurut Career.decode sekarang. Mapping nilai year, round, balance, spent, lastIncome, job/due, staff, sponsor, parts[4], facilities[3], morale[2], training[2], driverPoints[22], lastFinish[22], rivalLevel[11] ke v2 tanpa hilang. Pertahankan course, total savedPoints/savedRaces, quality, frameCap, renderScale, adaptive, showFPS, autoPause. Legacy roster tetap 11 tim. Save rusak tidak boleh disimpan ulang otomatis sebagai karier kosong.
- V2 JSON: schemaVersion=2, mode, stable roster IDs, selectedTeamId, year, round, rounds, seed/version rules, seluruh state ekonomi/parts/facilities/coach, driverStats keyed driverId, teamStats keyed teamId, custom identity dan angka tuning version. JSON writer/reader divalidasi sebelum aktif, versi unsupported ditolak dan data backup dipertahankan. Local offline.
- Simpan key baru terpisah (career-v2-standard-<teamId>, career-v2-custom-<teamId>); baca/validasi ulang sebelum tandai migrasi berhasil. Simpan v1 asli sebagai recovery; idempotent migration. Jangan delete atau menimpa v1. Bila v2 gagal, tampilkan recovery, jangan reset silent. New custom career mulai fresh 24 mobil dengan 11 tim lama; jangan inject ke musim legacy yang berjalan. Multi-slot general U3 dan mid-race restoration merupakan tahap terpisah.

## 6. Pecah monolit bertahap dan batas file
Path Java package com.gridforge.race (di bawah native/core/src/main/java):
- data/: SeasonRoster, TeamIdentity, DriverIdentity, RosterLoader, GridTuning (pure Java domain; loader adapter libgdx hanya di boundary).
- sim/: GridLayout / GridGeometry dan mapping/classification pure Java, no Gdx dependency. Domain baru diuji tanpa context graphics; RaceSim existing masih menggunakan Track legacy. Pemisahan RaceTrackProfile dari Track dan penghilangan alokasi legacy dijadwalkan tahap berikutnya, bukan klaim selesai.
- save/: CareerSaveV2, CareerSaveMigrator dan preference adapter; domain/codec testable, adapter platform di boundary.
- ui/: TeamSelectionPanel, TimingPagination, result/standings presenter, FrameProfilerOverlay. Ekstrak panel dari PitwallGame; shared font/draw API melalui interface, tidak menyalin logika. PitwallGame menjadi orchestrator dan harus berkurang LOC. Jangan pindah semua class besar sekaligus.
- render/: roster-driven scene configuration, shared geometry; reuse 2 assets native tanpa geometry/texture duplication. Renderer rebuild hanya saat roster/circuit berubah, dispose scene instance dengan benar.
- Existing RaceSim, Weekend, RaceControl, Career, RaceRenderer, GaragePreview, PitwallGame: adaptasi minimum untuk memakai snapshot, dynamic sizes dan accessor. Audit semua 22/11 dan fixed-player literal; angka sah seperti 22.22 m/s tidak dipaksa diubah.
- Android assets config di native build harus mengemas JSON baru. Jangan edit Godot.

## 7. Acceptance test (belum dibuat, nama rencana)
- RosterTest.standard22AndCustom24: cardinality, 11 tim lama utuh, unique IDs/numbers, mapping roundtrip, reject invalid inputs.
- RosterTest.concurrentSessionsIsolated: dua sesi pemain berbeda tidak mengubah identitas satu sama lain.
- GridGeometryTest.allExistingTracks: 25 venue, start grid dan pit markers cocok, posisi valid, sim/render shared geometry, pit order 11/12.
- RaceGrid24Test.dryWetRaceAndPitFinish: seed tetap, 24 mobil finish pada race 12 lap, pit player, active aero/boost, dry dan wet, classification unik, finite values; 22 tes lama tetap lolos.
- RaceGrid24Test.seedRepeatability: checksum per tick/final dari dua sesi dengan seed + command schedule sama. Jangan bandingkan 22 dengan 24 (grid berbeda).
- RaceControlGridTest.incidentBounds: candidate range untuk 22/24; VSC dan yellow lama lolos.
- WeekendGridTest.qualificationAndPlan24: permutation rank 24, planned stop dan 2 driver yang benar.
- CareerGridTest.pointsMappingAndDuplicateGuard: hasil round atomic, constructor totals, race ulang tidak menambah poin; season reset array sesuai mode; custom 24 finish.
- CareerSaveMigrationTest.v1RoundTripAndRecovery: fixture nyata dari Career.encode, 22 poin dan 11 rival levels, saldo/job progress/sponsor; idempotency, malformed/unsupported save dipertahankan; metadata prefs terjaga.
- CareerSaveV2Test.customRoundTrip: stable IDs, 24 drivers, custom identity, all state exact setelah save/load.
- TimingPaginationTest.allRowsReachable: 22=11+11, 24=11+11+2; last page, no out of bounds, actual ranges. Desktop smoke + screenshot setiap panel, buka 24 car camera.
- PerformanceProfilerTest.ringBufferAndPercentiles: fixed window percentile, no allocation after init untuk modul profiler/roster; measurement transparan.
- Build regression: gradle -p native :core:test :android:assembleDebug (JDK17/Gradle8.9/SDK35). Jalankan existing GitHub Actions; jangan klaim PASS sebelum hasil aktual. Android APK diuji di POCO F3; manual acceptance create team, race, result, force close/reopen karier, pindah mode, 22 lama utuh. Menu tidak perlu internet.

## 8. Performance budget (target, bukan pengukuran)
22->24: +9.09% jumlah mobil; loop pasangan N*(N-1) berubah 462 -> 552 (+19.48%), bukan otomatis penurunan 19% FPS. Risiko bottleneck sim dan renderer.
- Frame 60 FPS = 16.667 ms. Balanced 22 dan 24: target p95 <= 16.67 ms selama 20 menit pada resolusi/preset tercatat, termasuk hujan+pit stop; High/Ultra 60 FPS target tambahan, catat bila gagal, jangan diam-diam menurunkan preset. Uji thermal dan frame pacing; Android ROM bisa memengaruhi hasil.
- Tambahan CPU roster/grid lookup <= 0.10 ms/frame, timing/presenter <= 0.20 ms/frame, profiler <= 0.15 ms/frame rata-rata; race simulation budget <= 2 ms/frame normal dan laporkan p95 pada 1x dan 4x (catch-up harus diukur, bukan dihilangkan), rendering CPU submit target <= 5 ms/frame. CPU/GPU bisa overlap; tidak menjumlahkan sebagai pengukuran FPS.
- 0 B/frame alokasi tambahan pada tick dari modul baru (preallocate maps/arrays/ring buffer). Existing tick memang allocate array rate/tyreFactor, boxed sort, event strings; belum 0 B/frame total. Ukur dan hilangkan di tahap Race Core sebelum menyatakan persyaratan zero alloc DONE.
- Target tambahan heap <= 2 MiB untuk dua cars dan data/overlay; GPU/shared scene additional <= 8 MiB (estimasi budget, tidak menganggap scene nodes bebas biaya); draw calls tambahan <= 16/frame dari 2 mobil pada Balanced, tampilkan baseline/actual; bila melebihi budget, diagnosis dan optimasi, bukan memotong mobil.
- Profiler in-game toggle: FPS, frame-time median/p95 dari ring buffer 600 frames; elapsed sim CPU ms, render submit ms, heap used/total, Java allocation via Android tooling jika tersedia, GL draw call counter, car count, preset dan render scale aktual. Preallocated scratch untuk p95 per 1 detik. Gpu time/VRAM tampil unknown bila tidak dapat diukur. User boleh uji manual, snapshot hasil. Tidak menganggap fps interpolated sebagai p95.
- Uji 20 menit Balanced per mode 22 & 24, race 1x/4x, rain, pit, HQ; catat fps, p95, heap, draw calls, device thermal bila tersedia; bandingkan versi sebelum/sesudah dengan setting yang sama. Tidak ada data POCO F3 nyata saat dokumen ini ditulis.

## 9. Roadmap setelah persetujuan (tiap tahap buildable, spesifikasi dan tes tersendiri)
- Tahap 2: increment ini — grid 24, identitas dasar, migrasi save, panel dinamis dan instrumentasi.
- Tahap 3: ekstraksi Race Core pure Java dan zero-allocation; model deterministic lap, pembalap, ban dan fuel (R1/R2).
- Tahap berikut: pemisahan per kelompok kecil, urutan awal: U1/U2 race HUD dan strategy UI; R4 2026 power/active aero; R3/R5 racecraft/incident/steward; R6/R7/R8 strategi, radio, cuaca; W1/W2; W3/W4; T1/T2; T3/T4; T5/C1/C2/C3/F1; C4 supplier contracts; C5 independent PU development (multi-season); A1/A2; U3; T6 full creator identity/livery; V1 model/rig chassis per tim; V2 venue geometry; V3 driver/crew animations; V4 camera/replay; V5 branding berizin. Kelompok besar dipecah lagi sebelum implementasi. Visual tidak butuh persamaan identik dengan game proprietary: gunakan aset independen, data faktual, dan visual UI orisinal. Tidak ada pengurangan scope yang sudah disepakati; acceptance tiap ID harus diuji. Angka supplier, R&D, ban, driver, AI, dll ditentukan pada spesifikasi tahap masing-masing, tidak diklaim telah selesai di sini.

## 10. Risiko & gate
Legacy save points dipetakan salah bila memakai slot sim; pit geometry mismatch; 24 car overflow panel; global mutable roster mencemari sesi; thermal/frame time; scene disposal. Mitigate dengan stable IDs, shared geometry, testing, migration non-destructive dan profiling. Tidak ada perubahan fitur atau kode pada Tahap 1. Tidak ada klaim DONE baru. Setelah spesifikasi disetujui, lanjut Tahap 2 saja; jika performa/lisensi menuntut pengurangan kualitas, laporkan dulu dan tunggu keputusan.

Koreksi Tahap 2 dari test geometri: mode 24 memakai spacing max(pitSpan × 0,034; 5,1 m), pit box terakhir wajib di dalam pitSpan. Spacing 22 mode tetap. Koreksi diperlukan pada Montreal dan Monaco.
