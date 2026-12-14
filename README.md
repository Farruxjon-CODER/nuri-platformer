# Nuri: Sarguzasht

[![Netlify Status](https://api.netlify.com/api/v1/badges/bbbfdc6d-4f0e-413a-8f7a-df0149e873d5/deploy-status)](https://app.netlify.com/projects/nuri-sarguzasht/deploys)

Unity 6.7 (URP 2D) da yozilgan original 2D pixel-art platformer: Windows, Android va brauzer uchun, 6 ta level. O'yinning grafikasi, ovoz effektlari va musiqasi to'liq kod orqali yaratilgan: tashqaridan yuklab olingan asset yo'q.

<p align="center">
  <img src="docs/lava.webp" width="49%" alt="5-level: Olovli g'or"/>
  <img src="docs/snow.webp" width="49%" alt="4-level: qor"/>
  <img src="docs/castle.webp" width="49%" alt="6-level: qal'a"/>
  <img src="docs/touch.webp" width="49%" alt="Android ekran tugmalari"/>
</p>

## ⬇ Yuklab olish

| Platforma | Fayl |
|---|---|
| Brauzer (iPhone, Android, kompyuter) | [nuri-sarguzasht.netlify.app](https://nuri-sarguzasht.netlify.app) |
| Android (8.0+) | [Nuri_Android.apk](https://github.com/Farruxjon-CODER/nuri-platformer/releases/latest/download/Nuri_Android.apk) |
| Windows | [Nuri_Windows.zip](https://github.com/Farruxjon-CODER/nuri-platformer/releases/latest/download/Nuri_Windows.zip) |

Barcha versiyalar: [Releases](https://github.com/Farruxjon-CODER/nuri-platformer/releases).

## Google Play uchun build

Play `.aab` (Android App Bundle) va upload kalit bilan imzolashni talab qiladi. Unity yopiq holatda:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\build_play.ps1 -VersionCode 1 -VersionName 1.0
```

- Birinchi marta `Documents\NuriKeys\nuri-upload.keystore` yaratiladi. Uni va parolini zaxiralang, keyingi versiyalar shu kalit bilan imzolanadi.
- Natija: `Build/Play/Nuri-<versiya>-<kod>.aab` va native symbols zip.
- Har yangi yuklashda `-VersionCode` ni 1 taga oshiring.
- Store matnlari, grafika va anketa javoblari: [`play-store/`](play-store/listing.md).

## ▶ Qanday o'ynash

**Tayyor o'yin:** Windows uchun zipni oching va `Nuri.exe` ni ishga tushiring. O'zingiz build qilsangiz, natija `Build/Windows/Nuri.exe` da bo'ladi.

**Unity ichida:** `Assets/Scenes/MainMenu` sahnasini oching va ▶ Play tugmasini bosing.

**Android:** pastdagi "📱 Android" bo'limiga qarang.

## 🎮 Boshqaruv

| Harakat | Klaviatura | Gamepad |
|---|---|---|
| Yurish | A / D yoki ← / → | Chap stik / D-pad |
| Sakrash (havoda yana 1 marta) | Space / W / ↑ | A (pastki tugma) |
| Devordan sakrash | Devorga bosib turib sakrash | Xuddi shunday |
| Dash (tez otilish) | Shift yoki X | X (chap tugma) / RB |
| Pauza | Esc yoki P | Start |

**Telefonda (ekran tugmalari):** chap pastda ◀ ▶ (yurish; barmoqni bir tugmadan ikkinchisiga surish mumkin), o'ng pastda katta ⬆ (sakrash) va kichik ⏩ (dash), yuqori o'ngda ⏸ (pauza). Tugmalar telefonda avtomatik chiqadi. Kompyuterda sensorli ekranga birinchi tegishda ham paydo bo'ladi. Interfeys telefon kesigi (notch) ostida qolmaydi.

## ✨ O'yinda nimalar bor

**Levellar**

| # | Nomi | Asosiy sinov |
|---|---|---|
| 1 | Yashil vodiy (kunduz) | Asosiy harakat, tikanlar, qo'ziqorin dushman |
| 2 | Shom qoyalari (kechqurun) | Devordan sakrash shaxtasi, katta jarlik (dash va qo'sh sakrash), ko'rshapalak |
| 3 | Tungi sayr (tun, yorug'lik effektlari) | Prujinalar, qulab tushadigan platformalar, 2 ta ko'rshapalak, yashirin bonus joy |
| 4 | Qor cho'qqilari (qor, muz) | Tushuvchi muz sumalaklar, tikanli tipratikanlar, sakrovchi qurbaqalar |
| 5 | Olovli g'or (qorong'i, lava nuri) | Lava ko'llari, navbatma-navbat yonib-o'chuvchi platformalar, aylanuvchi arralar, o't otuvchi gullar |
| 6 | Osmon qal'asi (final) | Devordan sakrash minorasi, osmondagi yonib-o'chuvchi ko'prik, hamma dushman va to'siqlar birga |

**Mexanikalar**
- Silliq harakat: coyote time, jump buffer, o'zgaruvchan balandlikdagi sakrash.
- Havoda qo'sh sakrash, devorda sirpanish, devordan sakrash va dash.
- 3 ta jon (yuraklar) va 3 ta hayot. Hayotlar tugasa "O'yin tugadi" ekrani chiqadi.
- Checkpoint bayroqlari, jonni tiklaydigan yurak, prujina, qulaydigan platforma va harakatlanuvchi platforma.
- Dushmanlar:
  - qo'ziqorin (yerda yuradi) va ko'rshapalak (to'lqinsimon uchadi): ustidan sakrab yengiladi;
  - **tipratikan**: tikanli, ustidan sakrab bo'lmaydi, faqat chetlab yoki ustidan oshib o'tish kerak;
  - **qurbaqa**: yaqinlashsangiz siz tomonga sakraydi;
  - **o'q otuvchi gul**: otishdan oldin og'zini ochib ogohlantiradi, urug' yoki olov sharini otadi.
- To'siqlar: tikanlar, **lava** (darhol o'ldiradi), **aylanuvchi arra** (yo'l bo'ylab yuradi), **muz sumalak** (tagidan o'tsangiz tushadi va keyin qayta paydo bo'ladi), **yonib-o'chuvchi platforma** (yo'qolishdan oldin miltillaydi).

**Ko'rinish va ovoz**
- Pixel-art: Nuri, 5 xil dushman, tangalar, 5 xil tile to'plami (o't, tosh, muz, vulqon toshi, qal'a g'ishti), 6 xil osmon va 3 qatlamli parallaks fon.
- Animatsiyalar: yugurish, sakrash, sirpanish, dash izlari, chang zarralari, squash & stretch (ezilish va cho'zilish), kamera silkinishi.
- 16 ta ovoz effekti va original fon musiqasi. Musiqani menyudan yoki pauzadan o'chirish mumkin.

**Progress**
- Har bir level uchun eng yaxshi vaqt va to'plangan tangalar saqlanadi.
- Level oxirida natija chiqadi: vaqt, tangalar (x / y), yiqilishlar soni va "YANGI REKORD!" belgisi.
- Levellar ketma-ket ochiladi. Progressni bosh menyudan tozalash mumkin.

## 🛠 Qayta qurish (Unity: Tools → Platformer)

| Menyu | Vazifasi |
|---|---|
| 1. Loyihani tayyorlash | Layer, material va Tilemap'ni sozlaydi (bir marta) |
| 2. Joriy levelni qayta qurish | Ochiq levelni koddagi layout bo'yicha qaytadan yig'adi |
| 3. Butun o'yinni qurish | Grafika, ovoz, MainMenu va Level_01..06 ni noldan yaratadi |
| 4. Avtomatik test (Play) | Muharrir ichidagi tezkor tekshiruv (Unity oynasi faol bo'lishi kerak) |
| 5. Windows build (.exe) | `Build/Windows/Nuri.exe` ni yaratadi |
| 6. Android build (.apk) | `Build/Android/Nuri.apk` ni yaratadi (Android moduli kerak) |

Levellarni o'zgartirish uchun `Assets/_Project/Editor/LevelBuilder.cs` faylidagi `Level1()` … `Level6()` metodlarini tahrirlang, keyin 3-menyuni ishga tushiring.

## 📱 Android

Android sozlamalari tayyor: paket nomi `com.indieuz.nuri`, IL2CPP, ARM64 + ARMv7, faqat gorizontal ekran, ikonka. APK yaratish uchun:

1. **Unity Hub → Installs → Unity 6.7 → ⚙ → Add modules → Android Build Support** (OpenJDK va Android SDK & NDK bilan birga) ni o'rnating. Bu bir necha GB yuklab oladi.
2. Unity'da **Tools → Platformer → 6. Android build (.apk)** ni bosing.
3. `Build/Android/Nuri.apk` faylini telefonga o'tkazib o'rnating (telefonda "noma'lum manbalardan o'rnatish" ruxsati kerak bo'ladi).

Telefon rejimini kompyuterda ham sinash mumkin: `Nuri.exe -mobile`.

## ✅ Avtomatik test

Tayyor build'ni o'zini-o'zi tekshirish rejimida ishga tushirish mumkin:

```
Nuri.exe -smoketest -smokedir C:\test_natija
```

Test menyuni va 6 ta levelning hammasini o'tadi. Har bir levelda quyidagilarni tekshiradi:
- yerda turish, pauza, o'lim va respawn;
- tanga, dushmanni ezish, yurak;
- prujina, qulaydigan platforma, ko'rshapalak;
- tipratikan, qurbaqa, o'q otuvchi gul;
- arra, muz sumalak, yonib-o'chuvchi platforma, lava;
- ekran tugmalari (◀ ▶ ⬆ ⏩ ⏸);
- chiqish eshigi va rekord saqlanishi.

Telefon rejimida sinash uchun `-mobile` qo'shing.

Oxirida Game Over holatini ham sinaydi. Natija `smoke_test.log` fayliga va skrinshotlarga yoziladi. Test tugagach, saqlangan progress tozalanadi.

## 📁 Tuzilma

```
Assets/_Project/
├── Scripts/   Core (Audio, Save, Fx, SceneLoader), Player, Enemies, Level, CameraSystem, UI
├── Editor/    GameArt, SoundBuilder, LevelBuilder, GameFlowBuilder, SmokeTest, WindowsBuild
└── Art/Generated, Audio, Tiles, Resources/AudioManager.prefab
Assets/Scenes/  MainMenu, Level_01 … Level_06
```

Skriptlarning batafsil tavsifi: `README_skriptlar.md`.
