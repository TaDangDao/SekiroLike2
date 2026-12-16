# SekiroLike - Tài liệu hiểu game và kiến trúc

Tài liệu này giải thích game đang có trong project theo hai góc:

- **Người chơi thấy gì**: combat, campaign, chiến lược RTS và luồng chuyển scene.
- **Lập trình viên cần hiểu gì**: script nào điều khiển hệ thống, dữ liệu đi đâu, và các kiến thức Unity/C# được dùng.

Project đang dùng Unity `6000.0.51f1`, URP và Unity Input System. Hai scene chính là:

- `Assets/_Game/Scenes/SekiroLike_StrategyCampaign.unity`
- `Assets/_Game/Scenes/SekiroLike_CombatPrototype.unity`

---

## 1. Game này là gì

SekiroLike là một prototype kết hợp ba lớp gameplay:

1. **Combat hành động 1-vs-1**: di chuyển third-person, lock-on, combo, block/parry/deflect, posture break và deathblow.
2. **Campaign bản đồ thế giới**: chọn vùng, chiếm đất, tiếp viện khi bị tấn công, lưu tiến trình.
3. **Chiến lược RTS theo vùng**: xây công trình, tuyển quân, điều quân, phòng thủ, thu tài nguyên và công thành.

Hai scene không hoàn toàn tách rời:

- Scene campaign/strategy giữ bản đồ, tài nguyên, công trình và quân đội.
- Scene combat chỉ nhận một “nhiệm vụ đấu tướng” đang chờ, rồi trả kết quả về campaign bằng `PlayerPrefs`.

Điều này giúp combat scene không phụ thuộc vào wallet, RTS board hoặc campaign UI.

---

## 2. Hai vòng lặp gameplay

### 2.1 Vòng lặp combat

```text
Nhận input
  -> PlayerMovement / PlayerCombat quyết định hành động
  -> Hitbox bật trong active frame
  -> Hurtbox nhận collider
  -> Combatant.ReceiveHit() áp dụng team, guard, health, posture
  -> HealthComponent hoặc PostureComponent phát event
  -> UI / animation / VFX phản hồi
```

Các hành động quan trọng:

- **Combo**: `PlayerCombat.ComboRoutine()` chạy windup -> active -> recovery.
- **Parry**: cửa sổ rất ngắn, trả posture damage lớn cho kẻ tấn công.
- **Deflect**: cửa sổ dài hơn parry nhưng yếu hơn.
- **Block**: giảm damage nhưng vẫn cộng posture cho người phòng thủ.
- **Posture break**: enemy vào trạng thái deathblow-vulnerable; player bị stagger rồi hồi posture.
- **Deathblow**: player tiếp cận mục tiêu, khóa hai bên, chạy animation rồi kill.
- **Pierce counter**: phản đòn theo điều kiện input và cửa sổ cảnh báo.

### 2.2 Vòng lặp campaign/RTS

```text
Main menu
  -> World map
  -> Chọn vùng
      -> Vùng chưa sở hữu: đấu tướng
      -> Vùng đã sở hữu: mở Region Detail / RTS
  -> Xây, tuyển quân, thu tài nguyên
  -> Phòng thủ hoặc thao diễn
  -> Lưu campaign / battlefield
```

Một vùng có thể:

- được **chiếm bằng duel**;
- được **phòng thủ bằng RTS** khi bị campaign front tấn công;
- được **quản lý bằng RTS** nếu người chơi sở hữu;
- được **mất** nếu phòng thủ thất bại.

---

## 3. Luồng scene và trạng thái campaign

`CampaignGameFlowController` là controller trung tâm của scene chiến lược.

### 3.1 Các mode

Enum `CampaignMode` có:

- `MainMenu`
- `WorldMap`
- `RegionDetail`
- `Combat`

`CampaignGameFlowController` bật/tắt:

- world map root và map camera;
- region detail root và RTS camera;
- gameplay camera và combat behaviours;
- combat HUD;
- strategy command UI.

Nó không chỉ đổi UI; mode còn quyết định input và logic nào được hoạt động.

### 3.2 Chuyển sang combat scene

Khi người chơi chọn **Đấu tướng**:

1. `ChallengeSelectedRegion()` lưu campaign.
2. Region ID được ghi vào `PlayerPrefs`.
3. Tên scene chiến lược được ghi để có thể quay lại.
4. `SceneTransitionController` chạy fade và load scene combat.

Trong combat scene:

1. `CombatSceneController` đọc `pendingRegionId`.
2. `CampaignFront.Commander(regionId)` trả tên boss của vùng.
3. Boss tương ứng được kích hoạt trong arena.
4. Player được đặt vào vị trí duel.
5. `CampaignCombatSceneBridge` đăng ký event death của player/boss.

Khi boss chết:

- Region ID được ghi vào `captured`.
- Owner region được đổi thành `Team.Player`.
- Combat scene fade về strategy scene.

Khi player chết hoặc bấm F10:

- Kết quả được ghi vào `lastDuel` và `duelResult`.
- Pending region bị xóa.
- Scene quay về campaign.

`CampaignCombatSceneBridge.Returning` là một static flag để tránh gọi return hai lần.

### 3.3 Transition

`SceneTransitionController`:

- dùng `Time.unscaledDeltaTime`, nên fade không bị game speed 0 làm chặn;
- dùng `DontDestroyOnLoad` để tồn tại qua scene;
- dùng coroutine để fade out, hold, load async, fade in;
- dùng `OnGUI` để vẽ overlay.

Đây là một ví dụ về **cross-scene state**: dữ liệu không nằm trong scene mới, nhưng được truyền qua `PlayerPrefs` và static flag.

---

## 4. Combat architecture

### 4.1 Input

`PlayerInputHandler` là lớp “cửa” input:

- đọc keyboard/mouse;
- đọc gamepad;
- gom input thành property one-frame như `AttackPressed`, `BlockPressed`;
- giữ `Move`, `Look`, `SprintHeld`, `JumpHeld`.

Các script gameplay không nên đọc trực tiếp `Keyboard.current` hoặc `Mouse.current` nếu có thể dùng `PlayerInputHandler`. Điều này giúp sau này thay bằng Input Actions mà không sửa toàn bộ combat.

`DefaultExecutionOrder(-100)` giúp input được cập nhật trước các script dùng input.

### 4.2 Movement

`PlayerMovement` dùng `CharacterController`:

- camera-relative movement;
- sprint;
- jump và gravity;
- dodge;
- swimming;
- lock-on facing;
- external control cho grapple/deathblow.

Một điểm quan trọng: movement không dùng `Rigidbody`; nó gọi `CharacterController.Move(...)`. Điều này cho phép kiểm soát chính xác nhưng đòi hỏi tự xử lý gravity và va chạm.

`SetExternalControl(true)` tạm dừng input. Hệ thống khác có thể gọi `MoveExternal(...)` để dịch chuyển bằng CharacterController nhưng không để normal movement can thiệp.

### 4.3 Combat state

`Combatant` là “đại diện combat” chung cho player, enemy, boss và building.

Nó gom:

- team;
- `HealthComponent`;
- `PostureComponent`;
- block/parry/deflect;
- stagger;
- invulnerable;
- deathblow-vulnerable;
- action lock.

`Combatant.ReceiveHit()` là nơi quyết định kết quả cuối cùng:

```text
Self-hit / same team / dead / already deathblown
  -> None
Pierce counter
  -> Parried
Invulnerable
  -> None
Perfect parry
  -> Parried
Deflect
  -> Deflected
Block
  -> Blocked
Normal hit
  -> Hit hoặc Killed
```

Lý do đặt logic này trong `Combatant` là để mọi loại attacker/defender dùng cùng luật.

### 4.4 Hitbox và Hurtbox

`Hitbox` là trigger tạm thời:

- collider mặc định tắt;
- `EnableFor(seconds)` bật trong active frame;
- `HashSet<Hurtbox> touched` tránh hit một mục tiêu nhiều lần trong cùng swing;
- gửi `DamageData` sang `Hurtbox`.

`Hurtbox` chỉ tìm owner và gọi `owner.ReceiveHit(data)`.

`DamageData` chứa:

- health damage;
- posture damage;
- stagger duration;
- owner;
- direction;
- hit point;
- guard/pierce flags.

Đây là một dạng **command/event payload**: hitbox không tự trừ máu, nó gửi một bản mô tả cú đánh.

### 4.5 Health và posture

`HealthComponent`:

- giữ `CurrentHealth`;
- phát `OnHealthChanged`;
- phát `OnDeath`;
- có `TakeDamage`, `Heal`, `Kill`, `ResetHealth`.

`PostureComponent`:

- giữ `CurrentPosture`;
- sau `recoveryDelay` mới giảm posture;
- phát `OnPostureBroken` khi đạt max;
- `ResetPosture()` dùng khi recovery thật sự hoặc miss deathblow.

Posture break không đồng nghĩa death:

- enemy có `deathOnPostureBreak = true` -> vào deathblow-vulnerable;
- player -> stagger và sau đó reset posture.

### 4.6 Enemy AI

`BaseEnemyAI` là state machine đơn giản:

```text
Dead
Stagger
Idle
Chase
Attack
```

Nó:

- tìm player team;
- dùng distance để detect;
- quay về target;
- bật hitbox trong attack active time;
- có thể đánh pierce.

`BossEnemyAI` mở rộng cùng mô hình nhưng thêm:

- phase;
- combo;
- ranged attack;
- lightning reversal;
- boss-specific timing.

### 4.7 Animation

`CharacterAnimatorBridge` là adapter giữa gameplay và Animator:

- gameplay gọi `PlayAttack`, `PlayParry`, `PlayDeathblowAttack`, ...
- bridge biết state name cụ thể;
- fallback sang state an toàn nếu Animator không có state mong muốn.

Lợi ích: nếu đổi Animator Controller, không phải sửa mọi script combat.

---

## 5. Campaign và world map

### 5.1 World map

`CampaignWorldMapController`:

- load atlas `Resources/CampaignAtlas`;
- xử lý zoom, pan, drag;
- dùng `CampaignAtlasGrid` để map điểm chuột về region;
- phát `OnRegionClicked`.

UI được vẽ bằng `OnGUI`, chủ yếu trong `CampaignMapPanel`.

`WorldMapRegion` lưu:

- `regionId`;
- display name;
- owner;
- province cells;
- linked territory;
- boss siege encounter;
- detail entry point.

`CampaignAtlasGrid` chịu trách nhiệm tra cứu hex region. `CampaignMapPanel` vẽ panel, danh sách, tài nguyên và inventory.

### 5.2 CampaignFront

`CampaignFront` là state máy của invasion:

- `target`;
- `faction`;
- `remaining`;
- `nextAttack`;
- `victories`;
- `report`.

`CampaignFront.Tick()`:

- nếu đang có invasion: đếm thời gian phản ứng;
- nếu không: đếm đến lần tấn công kế;
- chọn vùng player sở hữu;
- không chọn capital.

`CampaignDefense` là partial của `CampaignGameFlowController`:

- gọi `front.Tick(Time.deltaTime)` khi ở world map hoặc region detail;
- phản ứng invasion;
- xử lý thắng/thua defense;
- lưu/restore front;
- tự lưu checkpoint.

`CampaignFront` dùng `Random`, nên kết quả invasion có tính ngẫu nhiên.

### 5.3 Ownership

`TerritoryController`:

- đổi owner;
- bật/tắt enemy/player visual root;
- bật expansion root;
- cộng capture reward;
- phát `OnCaptured`.

`WorldMapRegion.SetOwner()` đồng bộ ownership về linked territory.

---

## 6. Strategy/RTS architecture

`StrategyCommandUI` là facade của nhiều partial:

- `StrategyHud`: vẽ HUD và board;
- `StrategyOrders`: selection, command, open/close;
- `StrategySave`: lưu/restore battlefield;
- `StrategyCommandUI.cs`: đăng ký building/barracks.

### 6.1 Resource

`ResourceWallet` quản lý 4 tài nguyên:

- Gold
- Wood
- Food
- Stone

`TrySpend()` kiểm tra affordability toàn bộ transaction rồi mới trừ. Điều này tránh trường hợp trừ một phần rồi phát hiện thiếu tài nguyên.

`ResourceProducer`:

- đọc `productionPerMinute` của building level;
- dùng fractional income để không mất phần lẻ;
- cộng vào wallet theo tick.

### 6.2 Building

`BuildingDefinition` là ScriptableObject chứa level:

- upgrade cost;
- upgrade duration;
- max health;
- production;
- training speed;
- tower damage/range/cooldown;
- population bonus.

`BuildingController`:

- active visual theo level;
- upgrade progress;
- health / repair / demolish;
- ownership;
- occupied hex slots;
- event `OnLevelChanged`, `OnDestroyed`.

Building không dựng model mới khi upgrade; nó bật một visual đã có trong prefab.

### 6.3 Placement

`HexBuildingPlacementController`:

- chọn building;
- xem trước footprint;
- kiểm tra slot;
- trả lại building prefab;
- đăng ký building mới với strategy UI.

`RegionDetailMapController`:

- chọn terrain cells theo region;
- ẩn/hiện build slots;
- cập nhật camera bounds;
- tạo outer boundary mesh;
- cập nhật placement slots.

`HexBuildSlot` giữ:

- coordinate;
- placed building;
- occupancy;
- outline/preview.

### 6.4 Training và army

`BarracksTrainer`:

- trả tiền khi queue unit;
- giữ queue;
- đếm training progress;
- rent unit từ `PrefabPool`;
- đăng ký unit với `ArmyDeploymentController`.

`ArmyDeploymentController`:

- theo dõi active units;
- tính population;
- quản lý rally;
- dispatch toàn bộ.

`ArmyUnitAI`:

- nhận order;
- dùng `HexRoute` để navigation;
- tìm hostile;
- fight/attack structures;
- hỗ trợ stance;
- hỗ trợ ranged projectile;
- return về pool khi chết.

### 6.5 Defense

`DefenseTower` scan target bằng `ColliderQuery`, ưu tiên mobile unit trước building.

`DefenseProjectile` launch từ pool và apply damage.

`BattlefieldObjectives` theo dõi:

- outpost capture;
- resource income;
- enemy camp;
- garrison.

`BossSiegeEncounter` dùng army arrival để mở duel hoặc siege.

### 6.6 Save strategy

`StrategySave.SaveBattlefield()` lưu:

- building kind và original index;
- anchor/level/upgrade;
- health ratio;
- paid training queue;
- troop position/vitality/unit index;
- outpost progress;
- research/tech levels.

`RestoreBattlefield()` tạo lại building/unit từ prefab pool và restore state.

Đây là một dạng **snapshot save**: game không serialize toàn bộ scene, chỉ serialize state cần thiết.

---

## 7. Persistence

Project dùng `PlayerPrefs` thay vì file JSON riêng.

Campaign lưu:

- `hasSave`;
- resources;
- region owners;
- building levels;
- `CampaignFront` JSON;
- pending region;
- captured region;
- last duel result;
- strategy scene name.

Battlefield lưu:

- building and troop snapshots;
- paid queues;
- research;
- post capture.

Ưu điểm:

- dễ prototype;
- không cần hệ thống file I/O.

Hạn chế:

- không phù hợp save lớn;
- không có version migration mạnh;
- không có encryption;
- không có cloud save;
- không có checksum.

`CampaignGameFlowController.LoadCampaign()` có logic backward compatibility cho save cũ:

- save cũ tự động cho 6 vùng;
- chỉ Iron Gate là capturable;
- save mới dùng `front`.

---

## 8. Object pooling

Project dùng `PrefabPool` cho:

- army units;
- projectiles;
- combat VFX.

Pooling giúp:

- giảm Instantiate/Destroy;
- tái dùng object;
- giữ combat/RTS chạy ổn định hơn.

`PooledObject` đánh dấu instance thuộc pool nào.

Lưu ý:

- pool object phải reset state khi rent;
- event subscription phải được unhook khi return;
- health/posture/combat state cần reset;
- `OnDisable` không được để stale callback.

`ArmyUnitAI.PrepareForSpawn()` là ví dụ reset state trước khi unit được dùng lại.

---

## 9. UI

Project dùng hai loại UI:

1. **IMGUI (`OnGUI`)**:
   - world map;
   - campaign menu;
   - strategy command UI;
   - debug combat UI.
2. **Runtime GameObject/UI components**:
   - HUD;
   - tutorial;
   - dialogue;
   - inventory progression.

IMGUI rất nhanh để prototype, nhưng:

- khó responsive;
- khó style;
- khó accessibility;
- khó test;
- không phù hợp UI final.

Tài liệu hiện có đã ghi nhận đây là technical debt. Nếu đưa game lên production, nên chuyển UI sang UI Toolkit hoặc uGUI nhưng giữ gameplay logic độc lập khỏi rendering.

---

## 10. Các kiến thức Unity/C# đang dùng

### MonoBehaviour lifecycle

- `Awake`: cache component, initialize data.
- `OnEnable`: subscribe events.
- `OnDisable`: unsubscribe events.
- `Start`: tìm object sau scene setup.
- `Update`: input/state machine mỗi frame.
- `OnDestroy`: cleanup.

### Component-based design

Một actor được tạo bằng nhiều component:

```text
Combatant
HealthComponent
PostureComponent
PlayerInputHandler
PlayerMovement
PlayerCombat
CharacterAnimatorBridge
CharacterController
```

Mỗi component giữ một trách nhiệm. `Combatant` chỉ điều phối combat state, không tự xử lý movement.

### Events

Ví dụ:

- `HealthComponent.OnDeath`;
- `PostureComponent.OnPostureBroken`;
- `TerritoryController.OnCaptured`;
- `BuildingController.OnDestroyed`.

Event giúp object khác phản ứng mà không cần biết class nội bộ. Tuy nhiên phải unsubscribe trong `OnDisable`/`OnDestroy`.

### Coroutine

Coroutine dùng cho hành động theo thời gian:

- attack windup/active/recovery;
- parry window;
- deathblow approach;
- scene fade;
- building upgrade.

Coroutine không phải thread. Nó chạy trên main thread và tiếp tục tại các yield point.

### Trigger và Collider

`Hitbox` và `Hurtbox` dùng trigger:

- `OnTriggerEnter` nhận collider;
- `GetComponentInParent` tìm owner;
- `Collider.ClosestPoint` lấy impact point.

### Input System

Code dùng `#if ENABLE_INPUT_SYSTEM` để compile theo availability. `Keyboard.current`, `Mouse.current`, `Gamepad.current` được đọc mỗi frame.

### ScriptableObject

`BuildingDefinition`, `ItemDefinition`, `SkillDefinition`, `WeaponProfile` là data-driven. ScriptableObject phù hợp để chỉnh giá trị trong Inspector mà không phải sửa C#.

### Partial class

`CampaignGameFlowController` được chia nhiều file:

- main controller;
- map panel;
- campaign defense.

`StrategyCommandUI` được chia:

- command UI;
- HUD;
- orders;
- save.

Partial giúp tách file lớn nhưng cùng một class, có chung field và method.

### Static state

`CampaignCombatSceneBridge.Returning` và `BuildingController.ActiveBuildings` là static.

- static dùng để chia sẻ giữa scene/object;
- nhưng phải quản lý lifecycle cẩn thận;
- static state có thể tạo stale value giữa test/run.

### Interface

`IPierceCounterResponder` cho phép `Combatant` gọi counter responder mà không phụ thuộc vào class cụ thể.

Đây là một ví dụ về **Dependency Inversion**: combatant chỉ biết interface, không biết `PlayerPierceCounter` cụ thể.

### Generic/collection

Project dùng:

- `List<T>`;
- `HashSet<T>`;
- `Queue<T>`;
- `Stack<T>`;
- `Dictionary<TKey,TValue>`.

Mỗi collection được chọn theo nhu cầu:

- `HashSet` để tránh hit trùng;
- `Queue` cho training/order queue;
- `Stack` cho path;
- `Dictionary` cho cache và lookup.

---

## 11. Sơ đồ phụ thuộc chính

```text
CampaignGameFlowController
├── CampaignWorldMapController
├── CampaignFront
├── WorldMapRegion
├── StrategyCommandUI
├── ResourceWallet
├── BuildingController[]
├── BarracksTrainer[]
├── ArmyDeploymentController
├── PlayerInventory
└── SceneTransitionController

PlayerCombat
├── PlayerInputHandler
├── PlayerMovement
├── Combatant
├── Hitbox
├── PlayerSkillTree
├── PlayerWeaponController
└── CharacterAnimatorBridge

Hitbox -> DamageData -> Hurtbox -> Combatant.ReceiveHit
                                      ├── HealthComponent
                                      └── PostureComponent

StrategyCommandUI
├── StrategyHud
├── StrategyOrders
├── StrategySave
├── ResourceWallet
├── BuildingController
├── BarracksTrainer
├── ArmyDeploymentController
└── BattlefieldObjectives
```

---

## 12. Các file nên đọc theo thứ tự

### Nếu muốn hiểu campaign

1. `Assets/_Game/Scripts/Campaign/CampaignGameFlowController.cs`
2. `Assets/_Game/Scripts/Campaign/CampaignDefense.cs`
3. `Assets/_Game/Scripts/Campaign/CampaignFront.cs`
4. `Assets/_Game/Scripts/Campaign/CampaignWorldMapController.cs`
5. `Assets/_Game/Scripts/Campaign/WorldMapRegion.cs`

### Nếu muốn hiểu combat

1. `Assets/_Game/Scripts/Player/PlayerInputHandler.cs`
2. `Assets/_Game/Scripts/Player/PlayerMovement.cs`
3. `Assets/_Game/Scripts/Player/PlayerCombat.cs`
4. `Assets/_Game/Scripts/Core/Combatant.cs`
5. `Assets/_Game/Scripts/Core/HealthComponent.cs`
6. `Assets/_Game/Scripts/Core/PostureComponent.cs`
7. `Assets/_Game/Scripts/Combat/Hitbox.cs`
8. `Assets/_Game/Scripts/Combat/Hurtbox.cs`

### Nếu muốn hiểu RTS

1. `Assets/_Game/Scripts/Strategy/StrategyCommandUI.cs`
2. `Assets/_Game/Scripts/Strategy/StrategyOrders.cs`
3. `Assets/_Game/Scripts/Strategy/StrategyHud.cs`
4. `Assets/_Game/Scripts/Strategy/StrategySave.cs`
5. `Assets/_Game/Scripts/Strategy/ResourceWallet.cs`
6. `Assets/_Game/Scripts/Strategy/BuildingController.cs`
7. `Assets/_Game/Scripts/Strategy/BarracksTrainer.cs`
8. `Assets/_Game/Scripts/Strategy/ArmyUnitAI.cs`

### Nếu muốn hiểu scene transition

1. `Assets/_Game/Scripts/Campaign/SceneTransitionController.cs`
2. `Assets/_Game/Scripts/Campaign/CombatSceneController.cs`
3. `Assets/_Game/Scripts/Campaign/CampaignCombatSceneBridge.cs`

---

## 13. Cách mở rộng an toàn

### Thêm một loại enemy

- tạo prefab;
- thêm `Combatant`, `HealthComponent`, `PostureComponent`;
- thêm `BaseEnemyAI` hoặc `BossEnemyAI`;
- gắn `Hitbox` và `Hurtbox`;
- thêm animation state vào `CharacterAnimatorBridge`;
- cập nhật scene builder nếu prefab được generate.

### Thêm một combat art

- tạo `SkillDefinition`;
- thêm animation state;
- cập nhật `PlayerSkillTree`;
- kiểm tra weapon category;
- tune cooldown, windup, active time, hit count.

### Thêm một building

- thêm `BuildingKind`;
- tạo `BuildingDefinition`;
- tạo prefab có `BuildingController`;
- thêm feature component nếu cần;
- cập nhật placement palette;
- cập nhật strategy HUD/save nếu building có state riêng.

### Thêm một region

- thêm `WorldMapRegion`;
- thêm province cells;
- thêm `CampaignFront.Commander` mapping;
- tạo boss trong combat scene;
- cập nhật landmark preview nếu dùng atlas;
- cập nhật save migration nếu cần.

### Thêm save field

1. xác định field thuộc campaign hay battlefield;
2. thêm key hoặc JSON field;
3. thêm load fallback;
4. cập nhật `StartNewGame`, `LoadCampaign`, `SaveCampaign`;
5. kiểm tra save cũ.

---

## 14. Hạn chế hiện tại

- UI prototype chủ yếu dùng IMGUI.
- `PlayerPrefs` là save cơ bản, chưa có versioning mạnh.
- `CampaignGameFlowController` và `StrategyCommandUI` là controller lớn, dù đã dùng partial.
- Scene generation/editor builder chứa nhiều logic tạo content.
- Combat/RTS dùng nhiều inspector reference, dễ thiếu wiring khi tạo prefab thủ công.
- Static state cần reset cẩn thận khi test hoặc reload scene.
- Pool object phải luôn reset đầy đủ.
- `CampaignFront` dùng random và time-based state, nên test deterministic cần inject RNG hoặc seed.

Những hạn chế này không làm game không hoạt động, nhưng là các điểm cần refactor trước khi scale thành game hoàn chỉnh.

---

## 15. Checklist khi đọc hoặc sửa code

Trước khi sửa:

- xác định hệ thống thuộc combat, campaign, strategy hay shared core;
- tìm script và prefab/scene thực sự được dùng;
- kiểm tra Inspector references;
- kiểm tra event subscription;
- kiểm tra pool reset;
- kiểm tra save/load tương thích.

Sau khi sửa:

- compile C#;
- kiểm tra Console;
- chạy scene liên quan;
- test happy path;
- test edge case;
- test save/continue;
- test scene transition;
- test pool rent/return.

Tài liệu liên quan:

- `Docs/CODEBASE_GUIDE.md`: quy tắc codebase và technical debt.
- `Docs/STRATEGY_EXPANSION.md`: hướng dẫn chơi và mở rộng strategy.
- `Docs/PROJECT_SETUP.md`: setup Unity và controls combat.
