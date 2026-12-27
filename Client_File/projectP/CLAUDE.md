# 프로젝트 개요

Unity 프로젝트입니다.

---

## 폴더 구조

```
Assets/
├── Scripts/                          # C# 스크립트
│   ├── ViewModel/                    # MVC Model + Controller 파일
│   └── UI/{도메인}/                   # UI 스크립트 컨텐츠별 (Common은 공용 부품만, 규칙은 UIConvention.md)
├── CSV/                              # 데이터 테이블 csv
├── CTable/                           # 데이터 테이블 스크립트
├── Scenes/                           # 씬 파일
├── Datas/Texture/                    # 텍스처 이미지
├── Datas/Characters/                 # 캐릭터 프리팹
├── Datas/Characters/Animations/      # 애니메이션 클립 및 컨트롤러
├── Datas/Graphic/Furniture/FurnitureArt/{테마}/  # 가구 아트 원본 — 테마별 폴더 (Forest, Japan, Modern, Witch … / Deco = 테마 없는 공용 장식)
│   │                                 #  그림 이름 규칙: {가구타입}_{테마}_v{번호}.png (예: counter_forest_v01.png, dessert_table_japan_v01.png)
│   │                                 #   가구타입 = eFurnitureType의 snake_case (dessert_table, dining_table, recipe_lab, stool, exit, light …)
│   │                                 #   상태·방향은 타입 뒤에 붙인다 (_empty, _notag, _on/_off, _open, _back/_front …). 버전 번호로 그림 교체
│   └── {테마}/Tiles/{Floor|Wall|WallOutline|Background}/  # 그 테마의 바닥·벽 타일 + 타일 팔레트
│                                     #  WallOutline/rt_wall_band_{테마} = 47칸 외곽선 RuleTile(wall_band_47_{테마}_v01.png에서 Tools/Lobby/47칸 외곽선 RuleTile 만들기)
├── Datas/Graphic/Furniture/FurniturePrefabs/{eFurnitureType}/ # 배치용 가구 프리팹만 — 가구 종류(enum 이름)별 폴더
│                                     #  Addressables 그룹 FurniturePrefabs, 주소 FurniturePrefabs/{프리팹명}
│                                     #  (FurnitureVisualData의 Prefab 참조로 연결)
├── Datas/Graphic/Furniture/FurnitureVisual/{eFurnitureType}/  # 가구 아트 설정 SO(FurnitureVisualData: 프리팹·방향별 그림·회전 방식)
│                                     #  주소 FurnitureVisual/{에셋명}(생성/이름 변경 시 자동 등록)
│                                     #  = Furniture.csv / SubFurniture.csv의 VisualPath
│                                     # ★ 가구 폴더 규칙: 프리팹·아트 설정 폴더 = Furniture.csv의 FurnitureType(enum 이름)
│                                     #   (예: FurniturePrefabs/Oven/, FurnitureVisual/DessertTable/). SubFurniture.csv 소품은 SubFurniture/.
│                                     #   여러 종류가 같이 쓰는 프리팹은 주 가구 종류 폴더에 둔다.
│                                     #   종류마다 베이스 프리팹 base_{type}(콜라이더·웨이포인트·상호작용) 1개 + 가구마다 그 Prefab Variant
│                                     #   fur_{가구타입}[_{번호}]_{테마}(그림·칸 크기 콜라이더·영업 상태 그림만 덮어씀), FV는 FV_{같은 이름}.
│                                     #   Furniture.csv Tid = 3{테마2}{타입2}{변형1} (테마 01 Forest 02 Japan 03 Modern 04 Nordic 05 Dessert
│                                     #   06 Diner 07 Greenhouse 08 Pirate 09 Sea 10 Space 11 Witch, 90 = 공용 Deco 폴더(뒤 4자리 순번)),
│                                     #   Atlas = Furniture{테마}Atlas, Icon = 그림 이름. 바닥타일·벽지 예전 5자리(30002~) 유지 + 테마별 wall_face_floor 조각으로 3TT300 바닥·3TT310 벽지(1×3 Tiled)·3TT205 창문(벽 장식 2×1)
│                                     #   폴더 이동은 주소(GUID 기준)에 영향 없음. 파일명 변경은 주소가 바뀌므로 CSV VisualPath도 함께 수정
├── Datas/Graphic/World/              # 로비 층 프리팹 World_{SP|B2|B1|1F|T1|T2|T3}(WaypointGroup.Order = Floor.csv Tid)
│                                     #  층 모양 = LobbyMapLayout.asset(웹시안 방 사각형·칸막이) → Tools/Lobby/로비 맵 생성이 타일맵을 다시 칠함(타일맵 손으로 고치지 말 것)
├── Datas/Graphic/UI/Prefabs/{도메인}/ # UI 프리팹 (스크립트와 같은 도메인 폴더명)
└── Localization/                     # 언어별 로컬라이징 파일 Localize_{ko,en,ja}.csv (Tools/Localization/로컬라이징 추출로 생성)
    └── Source/LocalizeCommon.csv     #  공용키 원문(Common_·Shop_ 등). 테이블 키는 CSV 타입 행 <string> 컬럼 → {파일명}/{컬럼}/{Tid}
```

---

## 코딩 컨벤션 (C#)

### 기본 원칙
- Unity 기본 스타일을 따름
- 한 클래스는 하나의 책임만 가짐
- MonoBehaviour를 상속하는 클래스는 파일명과 클래스명을 일치시킴

### 네이밍 규칙

| 대상 | 규칙 | 예시 |
|------|------|------|
| 클래스 | PascalCase | `PlayerController` |
| 메서드 | PascalCase | `TakeDamage()` |
| public 변수 | PascalCase | `MaxHealth` |
| private 변수 | camelCase | `mCurrentHealth` |
| 상수 | ALL_CAPS | `MAX_LEVEL` |
| 인터페이스 | I + PascalCase | `IDamageable` |
| 열거형(enum) | PascalCase | `eGameState` |
| 열거형 멤버 | PascalCase | `eGameState.Playing` |

### 직렬화 필드
```csharp
// SerializeField로 Inspector 노출, private 유지
[SerializeField] private float moveSpeed = 5f;
[SerializeField] private GameObject bulletPrefab;
```

### 접근 제한자
- 항상 명시적으로 작성 (`private`, `public`, `protected`)
- 기본값에 의존하지 않음

### Unity 이벤트 메서드 순서
```csharp
// 1. 필드 선언
// 2. 프로퍼티
// 3. Awake / OnEnable / Start
// 4. Update / FixedUpdate / LateUpdate
// 5. 이벤트 / 콜백 메서드
// 6. public 메서드
// 7. private 메서드
```

---

## MVC 패턴

### 구조 원칙
- **Model** — 데이터 및 상태만 보유, 비즈니스 로직 없음
- **Controller** — Model을 조작하고 View에 반응 전달, MonoBehaviour 없음
- **View** — MonoBehaviour 상속, UI/렌더링만 담당

### 파일 위치 및 네이밍
모든 Model과 Controller는 `Assets/Scripts/ViewModel/` 에 위치합니다.

```
Assets/Scripts/ViewModel/
├── ItemModel.cs          # 데이터 클래스
├── ItemModel+Ctrl.cs     # ItemModel 전용 컨트롤러
├── PlayerModel.cs
├── PlayerModel+Ctrl.cs
└── ...
```

- Model 파일명: `{Name}Model.cs`
- Controller 파일명: `{Name}Model+Ctrl.cs`

### 예시
```csharp
// ItemModel.cs
public partial class ItemModel
{
    public ReactiveProperty<int> Count { get; } = new ReactiveProperty<int>(0);
    public ReactiveProperty<string> Name { get; } = new ReactiveProperty<string>();
}

// ItemModel+Ctrl.cs
public partial class ItemModel
{
    public void AddItem(int amount) => Count.Value += amount;
}
```

---

## UniRx

코루틴 대신 UniRx를 사용합니다.

### 기본 원칙
- 시간 지연, 반복, 비동기 흐름은 모두 UniRx Observable로 처리
- `AddTo(this)` 로 반드시 라이프사이클에 바인딩하여 메모리 누수 방지
- 코루틴(`IEnumerator`, `StartCoroutine`)은 UniRx로 대체 불가한 경우에만 사용

### 자주 쓰는 패턴

```csharp
// 시간 지연 (코루틴 대체)
Observable.Timer(TimeSpan.FromSeconds(2f))
    .Subscribe(_ => DoSomething())
    .AddTo(this);

// 매 프레임 실행 (Update 대체)
Observable.EveryUpdate()
    .Subscribe(_ => Tick())
    .AddTo(this);

// 값 변화 감지 (ReactiveProperty)
mModel.Count
    .Subscribe(count => UpdateUI(count))
    .AddTo(this);

// 조건 충족 시 1회 실행
mModel.IsReady
    .Where(v => v)
    .First()
    .Subscribe(_ => OnReady())
    .AddTo(this);

// 일정 간격 반복
Observable.Interval(TimeSpan.FromSeconds(1f))
    .Subscribe(_ => OnTick())
    .AddTo(this);

// 버튼 및 UI onValueChange (UIButtonEx를 보통 사용, Extension)
mButton.OnSubscribeOnClick(OnClickButton).AddTo(this);

```

### 구독 해제
- MonoBehaviour에서는 `.AddTo(this)` 필수
- 수동 해제가 필요한 경우 `CompositeDisposable` 사용

```csharp
private CompositeDisposable mDisposables = new CompositeDisposable();

void OnDestroy() => mDisposables.Dispose();
```

---

## GameInstance 의존 초기화 규칙

`GameInstance.Model`, `GameInstance.Table`, `GameInstance.Config`, `GameInstance.DayNight` 등 `GameInstance.Init()`이 끝나야 유효해지는 매니저/모델은 **`Awake()`나 `Start()`에서 직접 호출하지 않습니다.**

- Unity는 서로 다른 GameObject 간의 `Awake`/`Start` 실행 순서를 보장하지 않으므로, `GameInstance.Init()`이 아직 끝나지 않은 시점에 접근하면 null 참조가 발생할 수 있습니다.
- 대신 `public void Init()` 메서드를 만들어 해당 로직을 옮기고, `GameInstance.Init()` 체인(또는 그 이후에 실행되는 GameMode/UI 초기화 단계)에서 명시적으로 호출합니다.
- 예: `UITopbarInfo.Init()` → `UIHudController.Init()` → 로비 스텝(`GameModeLobby+FSM.OnEnterOpenLobbyUI`)에서 호출. `Intaraction_BreadStand.Init()`, `UIDayNightBg.Init()`도 각각 `GameModeLobby+FSM.OnEnterInit()`, `UIRootLobby.Init()`에서 호출.

```csharp
// 금지
private void Start()
{
    GameInstance.Model.Item.Add(1001, 1); // GameInstance.Init() 완료 여부 불확실
}

// 권장
public void Init()
{
    GameInstance.Model.Item.Add(1001, 1);
}
// -> GameInstance.Init() 완료가 보장되는 지점(GameMode 상태 진입, 상위 Init 체인 등)에서 호출
```

---

## 주의사항

- `Find()`, `GetComponent()`는 Awake/Start에서만 호출, Update에서 사용 금지
- 코루틴은 UniRx로 대체 불가한 경우에만 사용
- 씬 이름과 파일명은 PascalCase (예: `MainMenu`, `GamePlay`)
- Controller는 MonoBehaviour를 상속하지 않음

---

## 절대 수정 금지 파일
다음 파일/폴더는 어떤 경우에도 수정하지 마세요:
- Assets/CTable/ (테이블 데이터들)
- Assets/CSV/ (테이블 csv 파일)
- Assets/Plugins/ (서드파티 에셋, 건드리면 깨짐)
- Assets/StreamingAssets/config.json (런타임 설정)
- ProjectSettings/ (프로젝트 세팅)
- Packages/manifest.json (패키지 의존성)

위 파일 수정이 필요해 보이는 상황이면, 수정 대신 반드시 먼저 나에게 물어보세요.

---

## 게임 기획

**최신 기획은 [기획서 v5](Docs/GDD_v5/README.md)입니다. 기능을 구현하기 전에 이 README를 먼저 읽습니다.** 아래 문서와 내용이 다르면 v5가 우선입니다.

기준이 되는 세 문서는 모두 `Docs/GDD_v5/`에 있습니다.

- 숲속 카페 통합 기획서 v5: [GDD_v5.md](Docs/GDD_v5/GDD_v5.md)
- 숲속 카페 터치 가이드: [ScreenSpec.md](Docs/GDD_v5/ScreenSpec.md), [CommonRules.md](Docs/GDD_v5/CommonRules.md), 화면 그림은 `Docs/GDD_v5/Screens/`
- 숲속 카페 도트 UX: [DotUX.md](Docs/GDD_v5/DotUX.md), 눌러 보는 시안은 `Docs/GDD_v5/DotUXPrototype/index.html`

아래 `Docs/GameDesign/` 문서는 항목별로 분리되어 있고, 대부분 지금 구현된 상태를 설명합니다. 각 문서 맨 위의 표시(계속 씀, 현재 구현, 작업 기록)를 보고 씁니다.

- [장르 및 레퍼런스](Docs/GameDesign/GenreReference.md)
- [개발 목표](Docs/GameDesign/DevGoals.md)
- [게임 환경](Docs/GameDesign/GameEnvironment.md)
- [게임 로비](Docs/GameDesign/Lobby.md)
- [카운터](Docs/GameDesign/Counter.md)
- [특별 음료 제작](Docs/GameDesign/SpecialDrinkProduction.md)
- [오븐 제작(빵)](Docs/GameDesign/OvenProduction.md)
- [도감](Docs/GameDesign/Collection.md)
- [가공섬](Docs/GameDesign/IngredientIsland.md)
- [기획 구현 순서](Docs/GameDesign/ImplementationOrder.md) — 현재 프로젝트 코드 분석 기준 구현 우선순위
- [웹 프로토타입 갭 리스트](Docs/GameDesign/WebPrototypeGap.md) — ForestCafe UI Lab 사이트 대비 추가 구현 항목·진행 기록
- [UI 컨벤션](Docs/GameDesign/UIConvention.md) — UI 프리팹/스크립트 작업 전 반드시 읽을 것