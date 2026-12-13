# Platformer2D: Unity 2D platformer asosi

O'zingizning original 2D platformeringiz uchun tayyor skript to'plami: silliq harakat, dushmanlar, tangalar, checkpoint, levellar va saqlash.

## 📁 Tuzilma

```
Assets/_Project/Scripts/
├── Core/
│   ├── Health.cs                 # Jon tizimi + IDamageable (o'yinchi va dushman uchun)
│   ├── SaveSystem.cs             # JSON saqlash (tangalar, o'tilgan levellar)
│   └── Rigidbody2DExtensions.cs  # Unity 6 (linearVelocity) va eski versiyalar uchun
├── Player/
│   ├── Player.cs                 # Markaziy komponent: zarar, o'lim, respawn
│   ├── PlayerController.cs       # Harakat va sakrash fizikasi
│   ├── PlayerInputReader.cs      # Klaviatura / gamepad / mobil tugmalar
│   └── PlayerAnimator.cs         # Animator parametrlari va sprite aylantirish
├── Enemies/
│   └── PatrolEnemy.cs            # Patrul dushman, ustidan sakrab o'ldiriladi
├── Level/
│   ├── LevelManager.cs           # Tangalar, hayotlar, respawn, level tugashi
│   ├── Coin.cs  Checkpoint.cs  Hazard.cs  KillZone.cs  LevelExit.cs
│   └── MovingPlatform.cs
├── CameraSystem/
│   └── CameraFollow2D.cs         # Silliq kamera + look-ahead + chegaralar
└── UI/
    └── HUD.cs                    # Yuraklar, tangalar, hayotlar
```

## ✨ Harakat imkoniyatlari (PlayerController)

| Funksiya | Nima beradi |
|---|---|
| **Tezlanish va sekinlashish** | Personaj "muzda sirpanmaydi" va "robotdek" keskin to'xtamaydi |
| **Jump Height** | Sakrash kuchi emas, aniq **balandlik** bilan sozlanadi (level dizayni uchun qulay) |
| **Coyote time** | Platformadan chiqib ketgandan keyin 0.1 soniya ichida ham sakrash mumkin |
| **Jump buffer** | Yerga tegishidan biroz oldin bosilgan sakrash "yo'qolmaydi" |
| **O'zgaruvchan sakrash** | Tugmani qisqa bossangiz past, uzoq bossangiz baland sakraydi |
| **Tez tushish** | Pastga tushishda gravitatsiya kuchliroq, harakat "og'ir" va aniq seziladi |
| **Double jump** | `Extra Air Jumps = 1` qilsangiz yoqiladi |
| **Knockback** | Zarar olganda orqaga uloqtiriladi, qisqa vaqt boshqaruv olinadi |
| **Moving platform** | Harakatlanuvchi platformada sirpanmay turadi |

---

## 🚀 Boshlash

### 1. Unity o'rnatish
1. **Unity Hub**'ni yuklab oling: https://unity.com/download
2. Hub orqali **Unity 6 (LTS)** versiyasini o'rnating (*Android Build Support* modulini ham belgilang, keyin mobilga chiqarish uchun).
3. **New Project → Universal 2D** shablonini tanlang, nomi: `Platformer2D`.

### 2. Skriptlarni qo'shish
`Assets/_Project/` papkasini yangi loyihangizning `Assets/` ichiga ko'chiring. Unity avtomatik kompilyatsiya qiladi.

> **Input:** skriptlar yangi **Input System**'ni ham, eski Input Manager'ni ham qo'llab-quvvatlaydi, qo'shimcha sozlash shart emas.

### 3. Layer va Physics sozlamalari
1. **Edit → Project Settings → Tags and Layers**: `Ground`, `Player`, `Enemy` layerlarini qo'shing.
2. **Project Settings → Physics 2D → Layer Collision Matrix**: hozircha hammasi yoqiq qolsin.
3. **Physics Material 2D** yarating (`Create → 2D → Physics Material 2D`), nomi `NoFriction`, **Friction = 0**. Bu material o'yinchini devorga "yopishib qolishdan" saqlaydi.

---

## 🧱 Sahnani yig'ish

### Yer (Tilemap)
1. `GameObject → 2D Object → Tilemap → Rectangular`
2. Tilemap obyektiga: **Tilemap Collider 2D** + **Composite Collider 2D** qo'shing (Tilemap Collider'da *Composite Operation = Merge* qiling; Rigidbody2D avtomatik qo'shiladi, uni **Static** qiling).
3. Layer: **Ground**.
4. `Window → 2D → Tile Palette` orqali level chizing. Bepul tile'lar uchun: **Kenney.nl** yoki **itch.io** (CC0 assetlar).

### O'yinchi (Player)
```
Player            (Layer: Player)
├─ Rigidbody2D         Gravity Scale = 3, Collision Detection = Continuous,
│                      Interpolate = Interpolate, Freeze Rotation Z ✔
├─ CapsuleCollider2D   Material = NoFriction
├─ Health              Max Health = 3, Invincibility = 1
├─ PlayerInputReader
├─ PlayerController    Ground Layer = Ground, Ground Check = (pastdagi bola obyekt)
├─ Player
├─ SpriteRenderer + Animator + PlayerAnimator
└─ GroundCheck         (bo'sh obyekt, personajning oyoq ostida, masalan Y = -0.5)
```
**Maslahat:** Play rejimida Player'ni tanlab, Scene oynasida GroundCheck to'rtburchagini ko'ring. Yerda tursa **yashil**, havoda **qizil** bo'ladi.

### Animator
Animator Controller yarating, quyidagi parametrlarni qo'shing:

| Parametr | Turi | Ishlatilishi |
|---|---|---|
| `Speed` | Float | Idle ↔ Run (Speed > 0.1) |
| `VelocityY` | Float | Jump (> 0) / Fall (< 0) |
| `IsGrounded` | Bool | Havo ↔ yer animatsiyalari |
| `Hurt` | Trigger | Zarar animatsiyasi |
| `Dead` | Bool | O'lim animatsiyasi |

### Dushman
```
Slime            (Layer: Enemy)
├─ Rigidbody2D        Gravity Scale = 3, Freeze Rotation Z ✔, Mass = 5
├─ BoxCollider2D
├─ SpriteRenderer
└─ PatrolEnemy        Ground Layer = Ground
```
Sariq chiziq (chet tekshiruvi) platformadan pastga, binafsha chiziq (devor tekshiruvi) oldinga qarab turishi kerak.

### Level obyektlari
| Obyekt | Komponentlar |
|---|---|
| **Tanga** | SpriteRenderer + CircleCollider2D + `Coin` (trigger avtomatik yoqiladi) |
| **Tikanlar** | SpriteRenderer + BoxCollider2D + `Hazard` |
| **Lava** | ... + `Hazard` (Kill Instantly ✔) |
| **Jarlik** | Xarita ostida keng BoxCollider2D + `KillZone` |
| **Checkpoint** | Bayroq sprite + BoxCollider2D + `Checkpoint` |
| **Chiqish** | Eshik sprite + BoxCollider2D + `LevelExit` |
| **Harakatlanuvchi platforma** | Sprite + BoxCollider2D + Rigidbody2D + `MovingPlatform`. Layer = **Ground**; 2+ ta bo'sh obyektni Waypoints'ga qo'ying |

**Maslahat:** har birini **Prefab** qilib saqlang (`Assets/_Project/Prefabs/`) va levelga sudrab qo'ying.

### Menejerlar, kamera va UI
1. Bo'sh obyekt `LevelManager` → `LevelManager` skripti, Player maydoniga o'yinchini qo'ying.
2. **Main Camera** → `CameraFollow2D` (Target bo'sh qolsa, o'yinchini o'zi topadi). Projection = Orthographic, Size ≈ 6.
3. **Canvas** (Scale With Screen Size, 1920×1080) → `HUD`:
   - 3 ta **Image** (yuraklar) → Hearts massiviga
   - **TextMeshPro** matnlar → Coins Text, Lives Text
   - "Level tugadi!" paneli → Level Complete Panel

### Bir nechta level
`File → Build Profiles` (eski versiyalarda Build Settings) ga sahnalarni tartib bilan qo'shing: `Level_01`, `Level_02` ... `LevelExit` avtomatik keyingisini yuklaydi.

---

## 🎚️ Boshlang'ich sozlamalar ("his" uchun)

| Parametr | Qiymat | Effekt |
|---|---|---|
| Move Speed | 8 | Tezroq: 10–12 |
| Jump Height | 3.2 | ~3 ta tile balandlik |
| Rigidbody2D Gravity Scale | 3 | Kattaroq bo'lsa sakrash "qisqa va keskin" bo'ladi |
| Fall Gravity Multiplier | 1.8 | 2–2.5: tezroq yiqilish |
| Coyote Time | 0.1 | 0.15 gacha: o'yin "kechirimliroq" bo'ladi |
| Air Control | 0.65 | 1 = havoda to'liq boshqaruv |

Play rejimida qiymatlarni Inspector'da o'zgartirib, darhol sinab ko'ring. Yoqqan qiymatlarni Play'dan chiqqach qayta kiriting (Play'dagi o'zgarishlar saqlanmaydi).

---

## 🗺️ Keyingi bosqichlar (yo'l xaritasi)

- [ ] **1-bosqich: core** (shu to'plam). Birinchi test leveli
- [ ] **2-bosqich:** Bosh menyu, pauza, level tanlash ekrani (SaveSystem bilan)
- [ ] **3-bosqich:** Wall slide + wall jump, dash
- [ ] **4-bosqich:** Yangi dushmanlar: uchuvchi, o'q otuvchi, boss (State Machine)
- [ ] **5-bosqich:** Ovoz (AudioManager), particle effektlar, ekran silkinishi (Cinemachine Impulse)
- [ ] **6-bosqich:** Mobil boshqaruv (ekran tugmalari `PlayerInputReader`'ga allaqachon ulanadi), Android build
- [ ] **7-bosqich:** Polishing va itch.io / Google Play'ga chiqarish
