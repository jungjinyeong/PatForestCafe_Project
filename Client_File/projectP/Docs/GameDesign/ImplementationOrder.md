# 기획 구현 순서 (현재 프로젝트 분석 기준)

> **[작업 기록]** 과거에 무엇을 왜 바꿨는지 찾을 때만 봅니다. 할 일과 순서는 이 문서가 아니라 [기획서 v5](../GDD_v5/README.md)를 따릅니다.

이 문서는 `Docs/GameDesign/` 하위 기획 문서(장르/개발목표/게임환경/게임로비/카운터/특별음료제작/가공섬)를
현재 코드베이스 상태에 맞춰 어떤 순서로 구현하면 좋을지 정리한 문서입니다.
새로운 데이터 테이블(Assets/CTable, Assets/CSV)이 필요한 항목은 해당 파일이 수정 금지 대상이므로
착수 전 반드시 먼저 논의가 필요합니다.

## 현재 구현 상태 요약

| 영역 | 상태 | 관련 코드 |
|---|---|---|
| NPC 이동/웨이포인트 | 구현됨 (2026-08 자유 배회+행동 큐로 갱신) | `CharNpc`, `WaypointGroup`, `WaypointPathfinder`, `SpawnManager`, `NpcBehaviorRuleSet` |
| 빵 진열/선택/픽업 | 구현됨 (2026-08-18: 진열 재고 세이브/로드 추가, 선택 팝업 행 프리팹 `UIScrollBread.prefab` 분리 + 리스타일) | `Intaraction_BreadStand`, `Intaraction_Bread`, `UIPopupBreadSelect`, `BreadModel` |
| 기본 음료 자동 결제 | 구현됨 (단순 형태) | `CharNpc.ProcessArrivalCategoryLogic` (`Trigger_Order`) |
| 레시피 개발(재료 조합) | 구현됨 (2026-08 스페셜 주문 삭제 후 손님과 무관한 개발 UI로 전환, 2026-08-20 `UIPopupDrinkRecipeProduction`으로 개명 — 아래 3단계 본문의 `UIPopupSpecialDrinkProduction` 표기는 개명 전 이력 서술이라 남겨둠) | `UIPopupDrinkRecipeProduction`, `RecipeBookModel`, `UIPopupRecipeBook` |
| 그리드 배치 시스템 | 구현됨 (2026-08-17: 가구 배치 위치 세이브/로드, 미확정 가구 취소 시 골드 환불 추가) | `PlacementGridArea`, `PlaceableObject`, `PlacementModel(+Ctrl)` |
| 로비 층 확장 (온천탑형, 1~5층+공용 테라스 6층) | 코드 구현됨. **씬 배치도 1~6층 전부 완료(2026-08-23 기준): `WaypointGroup`(Order 1~6) 전 층 배치, `LobbyFloorCameraController` 부착, `PlacementGridArea` 전 층 배치, 5개 층 전부 `Intaraction_BreadStand`+`Trigger_Bread` 웨이포인트 배치, `UIFloorUnlock` 프리팹+등록+진입 버튼까지 완료.** 남은 건 `CharStaff`(비주얼 전용, 위 표 참고)뿐 | `FloorModel`, `LobbyFloorCameraController`, `UIFloorUnlock`, `WayPointManager`, `CharNpc`, `UIFurnitureList` |
| Day/Night 사이클 | 구현됨 | `DayNightManager`, `UIDayNightBg`, `TimeManager` |
| 재화/저장 시스템 | 구현됨 | `ItemModel`, `SaveManager`, `SaveData` |
| 가공섬 | 기본 수급(클릭 채집) + 빵 재료 미니게임(자리표시자) + 빵 공장(재료 조합) + **상점(재료/아이템 구매) + 재배형 공방(고용/방치형 생산)까지 전부 코드+세이브로드+프리팹+`UIManager` 등록+진입 버튼 완료(2026-08-23 재확인, 문서에 반영 안 돼 있었음)** | `IngredientModel`, `UIRootIngredientIsland`, `UIPopupBreadMinigame`, `UIPopupBreadProduction`, `UIPopupIngredientShop`, `WorkshopModel`, `UIPopupWorkshop` |
| 카운터 결제(기본 음료 자동 지급), 결제 연출(동전/만족 아이콘) | 코드 구현됨. **결제 연출 자체는 동작하지만 `LobbyCharUI.prefab`의 `mCoinIconObj`/`mSatisfactionIconObj`가 아직 `{fileID: 0}`(미할당)이라 화면에 아이콘이 안 뜸(2026-08-23 재확인)** | `CharNpc`, `LobbyCharUI`, `WaypointGroup.IsTerraceZone` |
| 주문받는 NPC(카운터 고정 캐릭터) | 스크립트만 구현됨(`CharStaff`/`StaffRow`/`StaffTable`), 캐릭터 프리팹/씬 배치 아직 없음. **단, `CharNpc.cs`가 `GetComponentInParent<CharStaff>() == null`이면 즉시 `ProcessOrderPayment()`로 폴백하므로 CharStaff 없이도 카운터 결제 자체는 정상 동작함 — 순수 비주얼(픽업 게이지) 요소, 기능 블로커 아님(2026-08-23 확인)** | `CharStaff` |
| 오프라인 수익 정산 | 코드+러프 프리팹+**`UIManager` 등록까지 완료(2026-08-23 재확인)** | `SaveManager`, `SaveData`, `UIPopupOfflineIncome` |
| 레시피 도감(수집) | 코드+러프 프리팹+**`UIManager` 등록은 완료. 다만 로비 어디에도 `UIPopupRecipeBook`을 여는 `Open()` 호출이 없어 진입 버튼이 여전히 없음(2026-08-23 재확인)** | `RecipeBookModel`, `UIPopupRecipeBook` |
| 업그레이드 시스템(생산성/수익) | 골드 수익 배율 코드+러프 프리팹+**`UIManager` 등록은 완료. 다만 `UIPopupUpgrade`도 로비 어디서도 열리지 않음(진입 버튼 없음, 2026-08-23 재확인)**. 조리/계산 속도는 미구현 | `UpgradeModel`, `UIPopupUpgrade` |
| 가공섬 콘텐츠(미니게임/상점/재배형 공방/고용) | **전부 구현됨** — 위 "가공섬" 행 참고 | - |

## 구현 순서

### 1단계 — 카운터 시스템 정식화 (진행 중)
현재는 `Trigger_Order` 웨이포인트 도착 시 즉시 골드가 지급되는 단순 로직뿐이며,
기획서의 "특별 주문 구역/일반 구역 분리", "결제 연출(동전/만족 아이콘)", "퇴장 후 테라스 이동"은 없다.
로비 NPC 흐름의 마지막 단계이자 이후 오프라인 수익 정산의 기반이 되므로 가장 먼저 정리한다.

- [x] ~~카운터 구역 분리~~ — **삭제됨(2026-08, 스페셜 주문 기획 삭제)**. `CharNpc.IsSpecialOrderCounterZone()`/`WaypointGroup.IsSpecialOrderZone`는 삭제되었고, `Trigger_Order` 도착은 이제 항상 무조건 기본 음료 금액을 청구한다(`ProcessOrderPayment()` 단순화). 특별 주문/일반 구역 구분 자체가 없어짐. (`Assets/Scripts/Character/Npc/CharNpc.cs`, `Assets/Scripts/WayPoint/WaypointGroup.cs`)
- [x] **결제 연출** — `LobbyCharUI.PlayPaymentEffect(Action onComplete)` 추가: 동전 아이콘 표시 → (딜레이) → 만족 아이콘 표시 → (딜레이) → 완료 콜백 순서로 UniRx 타이머 기반 연출. `CharNpc.ProcessOrderPayment()`에서 결제 후 이 연출을 재생하고, 연출이 끝나면 `ResumeFromPause()`로 이동을 재개하도록 연결함. (`Assets/Scripts/UI/Lobby/LobbyCharUI.cs`)
  - **후속 작업(에디터)**: `mCoinIconObj` / `mSatisfactionIconObj` 필드에 실제 동전·만족 아이콘 오브젝트를 인스펙터에서 연결해야 화면에 표시됨. 현재는 필드가 비어 있어도 null 체크로 안전하게 스킵됨.
- [x] **퇴장 후 테라스 이동 (기반 작업)** — `WaypointGroup.IsTerraceZone` 플래그 추가. NPC 이동은 `Exit` 웨이포인트 도착 시 `WayPointManager.GetNextGroup(Order)`로 다음 그룹을 자동으로 찾아가는 범용 체인 구조(`CharNpc.TryMoveToNextGroup`)로 되어 있어, 별도 이동 로직 없이도 카운터보다 큰 Order 값을 가진 테라스 그룹을 씬에 배치하면 자동으로 연결됨. `IsTerraceZone`은 여전히 코드에서 읽는 곳 없는 씬 저작용 플래그(테라스 = 그냥 다음 체인 존의 Exit) — 실제로 머무는 연출은 미구현.
  - **후속 작업(에디터)**: 씬에 테라스용 `WaypointGroup`을 새로 만들고 `IsTerraceZone`을 체크, 카운터 그룹보다 큰 `Order` 값을 부여 + 마지막에 `Exit` 타입 웨이포인트 배치 필요. (코드 작업 아님, Unity 에디터에서 진행)
- [x] **NPC 이동 모델을 고정 경로 → 자유 배회 + 행동 큐로 교체 (2026-08)** — 컨셉 지시(waypoint는 가구 프리팹에 배치, NPC는 정해진 구역을 자유롭게 배회, 스폰 시 행동 규칙을 큐에 넣고 하나씩 실행)에 맞춰 `CharNpc`의 고정 배열 순회(`mCurrentIndex`/`AdvanceToNextWaypoint` 등, 전부 삭제)를 행동 큐 기반 자유 배회로 교체. `Trigger_Bread`/`Trigger_Order` 웨이포인트는 가구 프리팹 자식으로 옮기고 `WaypointGroup.mZoneAreas`(`PlacementGridArea[]`) 범위 내에서 런타임 동적 스캔으로 수집, `WaypointGroup.TryGetRandomWaypoint()`로 매번 무작위 목표를 골라 기존 A*(`WaypointPathfinder`)로 이동. 스폰 시 `NpcBehaviorRuleSet.GetRandomQueue()`가 고정 규칙 세트(예: 빵 구입→음료 주문→테라스 퇴장)를 FIFO 큐로 부여, `CharNpc.AdvanceBehaviorQueue()`가 하나씩 실행. 존 간 이동(`Order` 체인)은 변경 없이 그대로 재사용. 옛 `WaypointGroup.mIsBreadFreeRoamZone`/`GetPathWaypoints()`/`GetBreadFreeRoamPath()`, `CharNpc.mBreadStopChance`는 새 모델에서 무의미해져 삭제됨. 자세한 매핑은 `.claude/context/cafe/npc-waypoint.md`의 "행동 큐 + 자유 배회 모델" 참고.
  - **후속 작업(에디터, 필수)**: `Trigger_Bread`/`Trigger_Order` 웨이포인트를 가구 프리팹 자식으로 재배치하고 `mNeighbors` 재배선, 각 `WaypointGroup.mZoneAreas`를 담당 `PlacementGridArea`로 연결, `mStaticWaypoints`를 남은 고정 지점만 남도록 `FindWaypoint` 버튼으로 재수집. `Waypoint.Neighbors`는 씬 참조라 가구 이동/복제 시 자동 갱신되지 않으므로 수동 재연결 필요(가장 리스크 큰 부분).
- [x] **웨이포인트 소유자 명확화 — 가구 + 주문받는 NPC (2026-08)** — 컨셉 지시("웨이포인트는 가구들과 주문받는 NPC들에만 붙어있을거야")에 맞춰, 카운터에서 손님을 응대하는 지점을 "카운터 가구"가 아니라 고정 배치된 "주문받는 NPC"가 소유하도록 명확화. 새 `CharStaff`(`Assets/Scripts/Character/Staff/CharStaff.cs`) 클래스 추가: `CharBase` 상속, 이동/AI 없음, `CharNpc`와 달리 `SpawnManager` 풀링 대상이 아니고 씬에 직접 배치되는 정적 캐릭터. `RescanDynamicWaypoints()`가 웨이포인트의 부모 오브젝트 종류(가구/NPC)를 구분하지 않고 위치+카테고리만으로 스캔하고, `CharNpc`의 상호작용 로직(`TriggerPause`/`ProcessOrderPayment`)도 `Waypoint.WaypointType`만 보고 동작하므로 **코드 변경 없이** 웨이포인트 소유자만 바꾸면 되는 구조였음이 이번에 확인됨. 부수 정리: `Waypoint.eWaypointType`의 죽은 세부 타입(`SpawnPoint_Order`/`SpawnPoint_Bread`/`Exit_Order`/`Exit_Bread`, 아무 로직도 참조하지 않던 값) 삭제, `WaypointGroup.cs`의 스페셜 주문 삭제 당시 갱신 누락된 주석("Wait" 잔존 언급) 정리.
  - **후속 작업(에디터/아트, 필수)**: `CharStaff`를 붙인 실제 캐릭터 프리팹이 아직 없음 — 스프라이트/애니메이터 등 아트 리소스 필요(임시로 기존 캐릭터 리소스를 재사용해도 됨). 프리팹 완성 후 `Trigger_Order` 웨이포인트를 카운터 가구가 아니라 이 프리팹의 자식으로 옮기고, `WaypointGroup.mZoneAreas` 범위 안에 위치시켜야 자동 스캔에 잡힘. 씬에 직접 배치(스폰/풀링 대상 아님).

### 2단계 — 오프라인 수익 정산 (진행 중)
카운터 캐릭터 능력치(조리 속도/계산 속도) 시스템이 아직 존재하지 않아, 사용자 확인 후
**능력치 기반 계산 대신 고정 config 값으로 초당 수익을 계산하는 임시 방식**으로 진행함.
추후 능력치 시스템이 생기면 `SaveManager.mOfflineCoinPerSecond`를 능력치 기반 계산으로 교체하면 된다.

- [x] **마지막 접속 시각 저장** — `SaveData.LastSaveUnixSeconds` 추가, `SaveManager.Save()`에서 `DateTimeOffset.UtcNow.ToUnixTimeSeconds()`로 기록. (`Assets/Scripts/Manager/SaveData.cs`, `SaveManager.cs`)
- [x] **경과 시간 기반 코인 계산** — `SaveManager.Load()` → `ApplyOfflineIncome()`: 마지막 저장 시각과 현재 시각의 차를 `mOfflineMaxSeconds`(기본 8시간)로 clamp한 뒤, `mOfflineCoinPerSecond`(기본 1)를 곱해 골드 지급. 계산 결과는 `TryConsumePendingOfflineIncome()`으로 1회 소비 가능하게 캐싱함. (`Assets/Scripts/Manager/SaveManager.cs`)
- [x] **오프라인 수익 정산 알림 UI** — `UIPopupOfflineIncome` 신규 추가, `eUIType.UIPopupOfflineIncome` 등록. `GameModeLobby+FSM.OnEnterOpenLobbyUI()`에서 로비 UI를 연 뒤 `ShowPendingOfflineIncomeIfAny()`로 대기 중인 정산 결과가 있으면 팝업 오픈. (`Assets/Scripts/UI/Business/UIPopupOfflineIncome.cs`, `Assets/Scripts/GameMode/GameModeLobby+FSM.cs`)
- [x] **팝업 프리팹(러프)** — `Assets/Datas/UI/Lobby/Popup/UI_Popup_OfflineIncome.prefab` 신규 추가. 기존 `UI_Popup_OrderDetail.prefab` 구조를 참고해 동일한 버튼/폰트 에셋을 재사용한 최소 구성(배경 딤 처리 + 패널 + 안내 텍스트 + 확인/닫기 버튼)으로 손으로 작성함. 스크립트 메타파일(`UIPopupOfflineIncome.cs.meta`)도 함께 생성해 GUID를 고정함.
  - [x] **`UIManager` 등록 완료(2026-08-23 재확인)** — `eUIType.UIPopupOfflineIncome → UI_Popup_OfflineIncome`이 `Assets/Resources/UIManager.prefab`의 `mCachedUIDic`에 등록되어 있음. 실제로 팝업이 뜸.
  - **후속 작업(비주얼)**: 러프 프리팹이므로 배치/사이즈/색상은 가안임. 실제 아트 리소스로 교체 필요.
  - **후속 작업(밸런스)**: `SaveManager` 인스펙터의 `mOfflineCoinPerSecond`(기본 1), `mOfflineMaxSeconds`(기본 8시간) 값은 임시 기본값이므로 기획 확정 후 조정 필요.

### 3단계 — 레시피 도감 (수집 요소)
레시피 개발(`UIPopupSpecialDrinkProduction`, 옛 특별 음료 제작 UI를 재사용)에서 이미 레시피 매칭 로직이 동작하고 있으므로,
성공 시점에 "발견 여부"를 기록하기만 하면 되어 비교적 적은 비용으로 추가 가능하다.
- [x] **발견 기록 모델** — `RecipeBookModel` 신규 추가: 발견한 `DrinkRow` Tid를 `HashSet<int>`로 관리 (`Discover`/`IsDiscovered`/`GetDiscoveredTids`/`SetDiscovered`). `CommonModelManager.RecipeBook`으로 등록하고, `UIPopupSpecialDrinkProduction.OnRecipeSuccess()`에서 발견된 `drinkTid`를 `Discover()` 하도록 연결함. `SaveData.DiscoveredRecipeTids`를 추가해 `SaveManager.Save()/Load()`에서 발견 목록을 영속화함. (`Assets/Scripts/ViewModel/Recipe/RecipeBookModel.cs`, `Assets/Scripts/Manager/CommonModelManager.cs`, `Assets/Scripts/UI/Drink/UIPopupSpecialDrinkProduction.cs`, `Assets/Scripts/Manager/SaveData.cs`, `Assets/Scripts/Manager/SaveManager.cs`)
  - **업데이트(2026-08, 스페셜 주문 삭제)**: `UIPopupSpecialDrinkProduction`은 더 이상 특정 NPC의 `DesiredDrinkTid`를 목표로 받지 않는다. 대신 선택한 재료 조합과 일치하는 **미발견** `DrinkRow`를 전체 테이블에서 자동으로 찾아 발견 처리한다(`UIPopupBreadProduction`과 동일한 "전체 테이블 매칭" 패턴). 골드 보상은 제거(손님에게 파는 개념이 아니므로), 대신 "레시피 개발북" 아이템(신규 CTable `ItemRow` Tid=1002, `eItemType.Normal`)을 1개 소비해야 시도 가능 — 성공 시에만 소비. `UIPopupRecipeBook`에 "개발하기" 버튼을 추가해 도감에서 바로 진입 가능. 레시피 개발북 획득 경로는 아직 미구현(추후 논의).
  - **에디터 작업**: 없음. `UIPopupRecipeBook`의 "개발하기" 버튼(`mBtnDevelopRecipe`)은 `UI_Popup_RecipeBook.prefab`에 `UI_Btn_Common` 프리팹(기존 "만들기"/"초기화" 버튼과 동일 소스)을 손으로 추가해 연결까지 완료함 — 스크롤뷰 영역을 살짝 줄이고(anchor y 0.05→0.18) 하단 중앙에 배치.
- [x] **도감 열람 UI (코드만)** — `UIPopupRecipeBook` 신규 추가: `UIScrollEx`로 전체 `DrinkRow` 목록을 뿌리고, 각 행(`UIScrollRecipeBook`)은 `RecipeBookModel.IsDiscovered()` 결과에 따라 발견한 음료는 이름을, 미발견 음료는 `"???"`를 표시함. `eUIType.UIPopupRecipeBook` 등록함. (`Assets/Scripts/UI/Drink/UIPopupRecipeBook.cs`, `Assets/Scripts/UI/Drink/UIScrollRecipeBook.cs`, `Assets/Scripts/Manager/UIManager.cs`)
  - [x] **팝업 프리팹(러프)** — `UI_Popup_RecipeBook.prefab` + 행 프리팹 `UIScrollRecipeBook.prefab` 신규 추가(현재는 도감 `UI_Popup_Collection`으로 대체, 구 프리팹 삭제됨 — 아래 2026-09-26 항목 참고). `UI_Popup_OfflineIncome.prefab`/`UI_Popup_SpecialDrinkProduction.prefab` 구조를 참고해 손으로 작성(스크롤뷰 + 닫기 버튼, 목록 전용이라 확인/초기화 버튼은 없음). `UIScrollRecipeBook.cs`/`UIPopupRecipeBook.cs`에 GUID 고정용 `.meta` 추가.
  - [x] **`UIManager` 등록 완료(2026-08-23 재확인)** — `eUIType.UIPopupRecipeBook → UI_Popup_RecipeBook`이 `mCachedUIDic`에 등록되어 있음.
  - [x] **진입 버튼 연결 완료 (2026-08-23)** — `UIRootLobby.mBtnRecipeBook` 필드 추가 + `OnClickOpenRecipeBook()`이 `Open<UIPopupRecipeBook, ...>` 호출, `UI_Root_Lobby.prefab`에 "레시피 도감" 버튼 배치·연결까지 완료(`UIFloorUnlock` 버튼과 동일 패턴).
  - **(2026-09-26) 도감으로 개편·이름 변경** — `UIPopupRecipeBook`/`UIScrollRecipeBook`/`UI_Popup_RecipeBook` → `UIPopupCollection`/`UIScrollCollection`/`UI_Popup_Collection`(`Assets/Scripts/UI/Collection/`), `eUIType.PopupRecipeBook` → `PopupCollection`, `UIRootLobby.mBtnRecipeBook` → `mBtnCollection`. 구 행 프리팹 `UIScrollRecipeBook.prefab` 삭제. 규칙은 [도감](Collection.md) 참고. ("레시피 개발북" 아이템과 헷갈리지 않도록 UI는 "도감"으로 부른다. 발견 데이터 모델 `RecipeBookModel`은 이름 유지)
  - **후속 작업(비주얼)**: 러프 프리팹이므로 배치/사이즈/색상은 가안임. 발견/미발견 음료 아이콘, 잠금 표시 등 실제 아트 리소스로 교체 필요.

### 4단계 — 업그레이드 시스템 (진행 중)
조리 속도/계산 속도 같은 카운터 능력치 시스템이 아직 없어(2단계 참고), 사용자 확인 후
**우선 골드 결제 수익 배율 업그레이드만** 구현. 조리/계산 속도 업그레이드는 해당 능력치 시스템이 생긴 뒤 별도 진행.
- [x] **골드 수익 배율 업그레이드 모델** — `UpgradeModel` 신규 추가: `Level`, `GoldIncomeMultiplier`(`1 + Level * 0.1`), `GetNextUpgradeCost()`(`100 * 1.5^Level`), `ApplyGoldIncomeMultiplier(int)`, `TryUpgrade()`(골드 소모 후 레벨업). 레벨/비용/배율 수치는 CTable/CSV 대신 코드 내 상수로 임시 관리(기획 확정 후 정식 테이블로 교체 예정, 사전 협의됨). `CommonModelManager.Upgrade`로 등록. (`Assets/Scripts/ViewModel/Upgrade/UpgradeModel.cs`, `Assets/Scripts/Manager/CommonModelManager.cs`)
- [x] **결제 골드에 배율 적용** — 빵 결제(`CharNpc.TryReceiveBreadGold`), 기본 음료 결제(`CharNpc.ReceiveDefaultDrinkGold`) 두 지점에 `GameInstance.Model.Upgrade.ApplyGoldIncomeMultiplier()`로 감싸 지급하도록 수정함. 오프라인 수익(`SaveManager.ApplyOfflineIncome`)은 이번 범위에서 제외(별도 `mOfflineCoinPerSecond` 값으로 관리 중). (`Assets/Scripts/Character/Npc/CharNpc.cs`)
  - **업데이트(2026-08)**: `UIPopupSpecialDrinkProduction.OnRecipeSuccess`(레시피 개발 성공)는 손님에게 파는 거래가 아니게 되어 골드 지급을 제거함 — 이제 순수 도감 발견 요소.
- [x] **업그레이드 레벨 세이브/로드** — `SaveData.GoldIncomeUpgradeLevel` 추가, `SaveManager.Save()/Load()`에서 저장·복원. (`Assets/Scripts/Manager/SaveData.cs`, `Assets/Scripts/Manager/SaveManager.cs`)
  - **에디터 작업**: 없음. 순수 코드 변경이라 지금 상태로도 배율 적용/저장까지 정상 동작함.
- [x] **업그레이드 UI (코드만)** — `UIPopupUpgrade` 신규 추가: 현재 레벨/골드 수익 배율/다음 업그레이드 비용을 텍스트로 표시하고, 버튼 클릭 시 `UpgradeModel.TryUpgrade()` 호출 후 텍스트를 갱신함. 골드 부족 시 로그만 남기고 무시. `eUIType.UIPopupUpgrade` 등록함. (`Assets/Scripts/UI/Common/UIPopupUpgrade.cs`, `Assets/Scripts/Manager/UIManager.cs`)
  - [x] **팝업 프리팹(러프)** — `Assets/Datas/UI/Lobby/Popup/UI_Popup_Upgrade.prefab` 신규 추가. `UI_Popup_OfflineIncome.prefab` 구조를 참고해 손으로 작성(레벨/배율/다음 비용 텍스트 3개 + 업그레이드 버튼 + 닫기 버튼). `UIPopupUpgrade.cs`에 GUID 고정용 `.meta` 추가.
  - [x] **`UIManager` 등록 완료(2026-08-23 재확인)** — `eUIType.UIPopupUpgrade → UI_Popup_Upgrade`가 `mCachedUIDic`에 등록되어 있음.
  - [x] **진입 버튼 연결 완료 (2026-08-23)** — `UIRootLobby.mBtnUpgrade` 필드 추가 + `OnClickOpenUpgrade()`가 `Open<UIPopupUpgrade, ...>` 호출, `UI_Root_Lobby.prefab`에 "업그레이드" 버튼 배치·연결까지 완료(`UIFloorUnlock` 버튼과 동일 패턴).
  - **후속 작업(비주얼)**: 러프 프리팹이므로 배치/사이즈/색상은 가안임.
- [ ] **조리 속도 / 계산 속도 업그레이드** — 카운터 능력치 시스템 자체가 없어 보류. 능력치 시스템 설계 후 재논의.

### 5단계 — 가공섬 콘텐츠 확장 (진행 중)
`UIRootIngredientIsland`는 빈 껍데기였지만 진입 버튼(`UIHudController`의 로비 ↔ 가공섬 토글)은 이미 연결되어 있었음.
기획서 순서(기본 수급 → 미니게임 → 상점 → 재배형 공방)를 그대로 따른다.

1. **기본 수급 (자동/클릭 채집)** — [x] 클릭 채집 + 제작 소모 연동까지 완료
   - **재료 인벤토리** — `IngredientModel`/`IngredientData` 신규 추가: 기존 `CTable.DrinkIngredientRow`(재료 이름 테이블, CSV 변경 없음)의 Tid를 그대로 사용해 보유 수량을 `ReactiveProperty<int>`로 추적. `Get`/`GetAll`/`Gather`/`HasEnough`/`Consume`/`SetByTid` 제공. `CommonModelManager.Ingredient`로 등록. (`Assets/Scripts/ViewModel/Ingredient/IngredientData.cs`, `IngredientModel.cs`, `Assets/Scripts/Manager/CommonModelManager.cs`)
   - **가공섬 클릭 채집 UI (코드만)** — `UIRootIngredientIsland`에 `UIScrollEx` 목록을 채워 재료별 이름/보유수량/채집 버튼(`UIScrollIngredientGather`)을 표시. 버튼 클릭 시 `IngredientModel.Gather()` 호출 후 목록 갱신. (`Assets/Scripts/UI/IngredientIsland/UIRootIngredientIsland.cs`, `Assets/Scripts/UI/IngredientIsland/UIScrollIngredientGather.cs`)
   - **레시피 개발 소모 연동** — `UIPopupSpecialDrinkProduction`(레시피 개발 UI)의 재료 선택 목록에 보유 수량을 함께 표시(`{이름} ({수량})`)하고, 보유량을 초과해 선택할 수 없도록 막음. 레시피 성공 시 선택한 재료를 `IngredientModel.Consume()`으로 실제 차감. 이전까지는 재료가 무제한으로 선택 가능했던 동작이 바뀜. (`Assets/Scripts/UI/Drink/UIPopupSpecialDrinkProduction.cs`, `Assets/Scripts/UI/Drink/UIScrollDrinkIngredient.cs`)
   - **재료 인벤토리 세이브/로드** — `SaveData.Ingredients` 추가, `SaveManager.Save()/Load()`에서 저장·복원. (`Assets/Scripts/Manager/SaveData.cs`, `Assets/Scripts/Manager/SaveManager.cs`)
   - [x] **채집 행 프리팹(러프)** — `Assets/Datas/UI/IngredientIsland/UIScrollIngredientGather.prefab` 신규 추가(재료명+보유수량+채집버튼, `UIScrollItemDrinkIngredient.prefab` 패턴 참고). `UI_Root_IngredientIsland.prefab`(기존에 있던 빈 껍데기)에 이 행을 쓰는 스크롤뷰를 직접 추가하고 `mScrollEx`/`mIngredientGatherRowPrefab` 필드까지 연결 완료. `UIScrollIngredientGather.cs`에 GUID 고정용 `.meta` 추가.
   - **에디터 작업**: 없음 — `UIRootIngredientIsland`(`UI_Root_IngredientIsland.prefab`)는 `UIManager.prefab`의 `mCachedUIDic`에 등록되어 있음(2026-08-23 재확인). 재료 초기 보유량은 전부 0이지만, 아래 3번 상점에서 골드로 즉시 구매도 가능해져 "채집 전까지 항상 재료 부족" 문제는 완화됨 — 자동 채집 속도/시작 보유량 밸런스는 여전히 기획 확정 필요.
2. **미니게임 (빵 재료 획득) + 빵 공장 (재료 조합 제작)** — [x] 자리표시자 수준으로 완료 (컨셉 지시: "가공섬 빵 공장에서 재료를 조합해 빵을 만들고, 빵 재료는 미니게임에서 획득")
   - **CTable/CSV 스키마 추가 (사용자 승인 완료)** — `Assets/CSV/BreadIngredient.csv`+`Assets/CTable/BreadIngredientRow.cs`/`BreadIngredientTable.cs` 신규(밀가루/버터/소금, `DrinkIngredientRow`와 동일 패턴). `Assets/CTable/BreadRow.cs`에 `BreadIngredient1~5` 슬롯 추가(`DrinkRow` 패턴), `BreadTable.cs` 파싱 갱신, `Assets/CSV/Bread.csv`에 컬럼 + 소금빵 레시피(밀가루+버터+소금) 데이터 추가.
   - **재료 인벤토리 통합** — 새 Model을 만들지 않고 `IngredientModel`을 확장: `IngredientData.Create(int tid, string name)`로 팩토리를 일반화하고, `IngredientModel.Init()`에서 `DrinkIngredientRow`와 `BreadIngredientRow`를 모두 같은 딕셔너리에 로드. 음료 재료와 빵 재료가 같은 인벤토리에 저장되지만 획득 경로는 분리됨(음료 재료=가공섬 클릭 채집 목록, 빵 재료=미니게임 전용). 이를 위해 `UIRootIngredientIsland.RefreshIngredientList()`가 `IngredientModel.GetAll()` 대신 `DrinkIngredientRow` 테이블만 순회하도록 수정(빵 재료가 클릭 채집 목록에 잘못 노출되지 않도록). (`Assets/Scripts/ViewModel/Ingredient/IngredientData.cs`, `IngredientModel.cs`, `Assets/Scripts/UI/IngredientIsland/UIRootIngredientIsland.cs`)
   - **미니게임 자리표시자** — `UIPopupBreadMinigame` 신규: 실제 규칙(타이밍/퍼즐 등)은 미정이라 버튼 1회 클릭 시 즉시 완료 처리, `BreadIngredientRow` 중 랜덤 하나를 `IngredientModel.Gather()`로 지급. 규칙이 정해지면 `OnClickPlay()` 내부만 교체하면 됨. (`Assets/Scripts/UI/IngredientIsland/UIPopupBreadMinigame.cs`)
   - **빵 공장(재료 조합)** — `UIPopupBreadProduction` 신규: `UIPopupSpecialDrinkProduction`과 동일한 재료 선택→매칭 패턴이지만 특정 NPC 주문에 묶이지 않고 전체 `BreadRow` 레시피를 대상으로 매칭(기존 `UIScrollDrinkIngredient` 행 재사용, 새 행 타입 안 만듦). 성공 시 재료 소모 + `BreadModel.Register()`(안전을 위해 항상 호출, 이미 등록돼 있으면 무동작) + `BreadModel.Add()`로 생산된 빵 수량 증가. 이 수량은 기존 `Intaraction_BreadStand`가 진열대 재고로 읽던 것과 같은 모델이지만, 현재 `Intaraction_BreadStand.AddBread()`는 이 생산 수량을 소비하지 않고 독자적으로 빵을 즉시 스폰하는 별도 동작이라 아직 서로 연결되어 있지 않음(진짜 갭, 아래 참고). (`Assets/Scripts/UI/IngredientIsland/UIPopupBreadProduction.cs`)
   - `UIRootIngredientIsland`에 두 팝업을 여는 버튼(`mBtnOpenBreadMinigame`, `mBtnOpenBreadProduction`) 추가.
   - **eUIType 등록**: `UIPopupBreadMinigame`, `UIPopupBreadProduction`. (`Assets/Scripts/Manager/UIManager.cs`)
   - [x] **팝업 프리팹(러프)** — `Assets/Datas/UI/IngredientIsland/UI_Popup_BreadMinigame.prefab`(텍스트+플레이 버튼, `UI_Popup_OfflineIncome.prefab` 패턴), `Assets/Datas/UI/IngredientIsland/UI_Popup_BreadProduction.prefab`(재료 스크롤+선택 텍스트+만들기/초기화 버튼, `UI_Popup_SpecialDrinkProduction.prefab` 패턴 — 행 프리팹은 기존 `UIScrollItemDrinkIngredient.prefab` 재사용) 신규 추가. `UI_Root_IngredientIsland.prefab`에 두 팝업을 여는 버튼도 배치하고 `mBtnOpenBreadMinigame`/`mBtnOpenBreadProduction` 필드까지 연결 완료. 새 스크립트 4개(`UIPopupBreadMinigame`, `UIPopupBreadProduction`, `UIScrollIngredientGather`, `UIScrollRecipeBook`)에 GUID 고정용 `.meta` 추가.
   - [x] **`UIManager` 등록 완료(2026-08-23 재확인)** — `eUIType.UIPopupBreadMinigame`/`UIPopupBreadProduction` 둘 다 `mCachedUIDic`에 등록되어 있음.
   - **에디터 작업(비주얼)**: 러프 프리팹이므로 배치/사이즈/색상은 가안임.
   - [x] **진열대-생산량 연결(해결됨)** — `BreadData`/`BreadModel`에 `ProducedCount`(생산 재고)를 `Count`(진열 수량)와 분리 추가. `UIPopupBreadProduction` 성공 시 `AddProduced()`만 호출(자동으로 진열되지 않음). `Intaraction_BreadStand.AddBread()`는 `TryConsumeProduced()`로 생산 재고를 소비해야만 `SpawnBread()`+진열(`Add()`)을 진행 — 재고 없으면 무동작. 이전엔 `AddBread()`(`mBtnAddBread` 버튼/`UIPopupBreadSelect` 확정 양쪽)가 재료 소비 없이 무제한 진열 가능했는데, 이제 빵 공장에서 만든 만큼만 진열 가능하도록 동작이 바뀜. (`Assets/Scripts/ViewModel/Bread/BreadData.cs`, `BreadModel.cs`, `Assets/Scripts/Interaction/Intaraction_BreadStand.cs`, `Assets/Scripts/UI/IngredientIsland/UIPopupBreadProduction.cs`)
3. **상점 (재료/아이템 구매)** — [x] 완료 (2026-08-23 재확인 — `ImplementationOrder.md`에 반영 안 돼 있었을 뿐 실제로는 이미 구현되어 있었음. 정확히 언제 구현됐는지는 git log상 08-09~08-18 사이 커밋으로 보이나 문서화가 누락됨)
   - `UIPopupIngredientShop` — `DrinkIngredientRow`/`BreadIngredientRow`(둘 다 기존 `Price` 컬럼 데이터 있음)와 `ItemRow`(Money 타입 제외) 전체를 목록으로 뿌려 골드로 구매. 구매 시 `ItemModel.Add()`(아이템) 또는 `IngredientModel.Gather()`(재료)로 지급. (`Assets/Scripts/UI/Lobby/UIPopupIngredientShop.cs`, `UIScrollIngredientShop.cs`)
   - (구) `eUIType.UIPopupIngredientShop` 별도 팝업 → 상점가 서브 패널(`UIShopStreetIngredientPanel`)로 통합되며 `UI_Popup_IngredientShop.prefab` 삭제됨(`733a679`). enum 값 `PopupIngredientShop`은 `UIManager.prefab` 등록 번호 유지를 위해 남겨 둠.
   - (2026-09-26) 가공섬 진입 버튼 제거 → 상점가 찍찍이 서비스 [재료 구입](`UIPopupShopStreet.mBtnIngredientShop`)으로 통합. 행에 보유 수량·구매 알림 표시.
4. **재배형 공방 + 고용탭** — [x] 완료 (2026-08-23 재확인, 위와 동일한 사유로 문서 미반영 상태였음)
   - `WorkshopModel`(`Assets/Scripts/ViewModel/Workshop/WorkshopModel.cs`) — 골드로 일꾼 고용(`TryHireWorker`, 비용은 `100 * 1.5^고용수`, 코드 내 상수로 임시 관리), 슬롯 3개(`SlotCount`)에 재료를 지정해 배치하면 5초 주기(`ProductionIntervalSeconds`)로 해당 재료를 `IngredientModel.Gather()`로 자동 생산.
   - `UIPopupWorkshop`/`UIWorkshopSlotView` — 고용 인원/다음 고용 비용 표시, 슬롯별로 생산할 재료를 순환 선택(`OnClickCycleIngredient`) 후 배치/해제 토글.
   - 세이브/로드 — `SaveData.HiredWorkerCount`/`WorkshopSlotIngredientTids` 추가, `SaveManager.Save()/Load()`에서 저장·복원 완료.
   - `eUIType.UIPopupWorkshop` 등록 완료, `UIRootIngredientIsland.mBtnOpenWorkshop` 진입 버튼 연결 완료, `Assets/Datas/UI/IngredientIsland/UI_Popup_Workshop.prefab` 존재.
   - 남은 것: 밸런스(고용 비용/생산 주기/슬롯 수) 확정, 비주얼(러프 프리팹) 교체뿐 — 기능적으로는 막힌 곳 없음.

### 6단계 — 로비 층 확장 (온천탑형, 진행 중)
컨셉 지시("복슬복슬 온천탕"처럼 로비를 1~5층 + 공용 테라스(6층)로 확장)에 맞춰 스크롤형 다층 로비 구조를 구현.
내비게이션은 스크롤형(한 씬에 6개 층, 카메라가 세로로 이동), 손님 동선은 1~5층 중 무작위 한 층만 방문한 뒤
항상 테라스로 퇴장(순차 1→2→...→6 아님), 층별로 독립된 카운터/빵 진열대를 가지며, 2~6층은 골드로 순차 언락되는
구조로 사전 확정함.

- [x] **층 언락 진행도 모델** — `FloorModel` 신규: `HighestUnlockedFloor`(1층 무료 시작), `IsUnlocked(floor)`, `TryUnlockNextFloor()`(골드 소모 후 다음 층 언락). 언락 비용은 기획 확정 전이라 코드 내 고정 배열(`500/1000/2000/4000/8000`)로 관리(`UpgradeModel`/재배형 공방과 동일한 "기획 확정 전 임시" 패턴). `CommonModelManager.Floor`로 등록, `SaveData.HighestUnlockedFloor`로 영속화. (`Assets/Scripts/ViewModel/Floor/FloorModel.cs`, `CommonModelManager.cs`, `SaveManager.cs`)
- [x] **층별 웨이포인트 라우팅** — `WaypointGroup.Order`를 층 번호로 재사용(1~5=일반 층, 6=테라스, 별도 필드 추가 없음). `WayPointManager`의 옛 순차 체인(`GetNextGroup`/`GetFirstGroup`)을 `GetRandomUnlockedFloorGroup()`(스폰 시 언락된 층 중 무작위 선택)과 `GetTerraceGroup()`(방문 후 목적지)으로 교체하고 둘 다 `FloorModel.IsUnlocked`로 필터링. `CharNpc.TryMoveToNextGroup()`은 "다음 Order"가 아니라 항상 테라스로 이동하도록 변경, `SpawnManager`의 두 스폰 경로 모두 `GetRandomUnlockedFloorGroup()`을 사용하도록 수정. (`WayPointManager.cs`, `CharNpc.cs`, `SpawnManager.cs`, `WaypointGroup.cs`)
- [x] **스크롤 카메라 + 층별 가구 배치 연결** — `LobbyFloorCameraController` 신규: 층 간 세로 스크롤 카메라 + 현재 보고 있는 층의 `PlacementGridArea`를 `CurrentFloorArea`로 노출. `UIFurnitureList`가 기존 `FindFirstObjectByType<PlacementGridArea>()`(층이 여러 개면 임의의 층이 걸림) 대신 이 값을 쓰도록 수정. `UIRootLobby.Init()`에서 `mFurnitureList`보다 먼저 초기화됨(가구 구매 시 "지금 보고 있는 층"이 필요하므로). (`Assets/Scripts/UI/Lobby/LobbyFloorCameraController.cs`, `UIFurnitureList.cs`, `UIRootLobby.cs`)
- [x] **가구 배치 영속화 + 취소 버그 수정** — `PlacementModel`에 배치 확정된 가구 레지스트리(`RegisterPlacement`/`UpdatePlacementPosition`/`RestorePlacement`) 추가, `SaveData.PlacedFurniture`로 저장/복원. `UIFurnitureList.RespawnSavedFurniture()`가 로드 시 저장된 좌표를 실제로 포함하는 `PlacementGridArea`를 찾아 각 가구를 해당 층에 재연결(층마다 영역이 달라 좌표 포함 여부로 판별해야 함). 겸사겸사 발견된 버그도 수정: 구매 직후(한 번도 배치 확정 안 된) 가구를 취소하면 씬에서 조용히 사라지며 골드만 날아가던 문제 → `PlacementModel.Cancel()`이 이 경우 골드를 환불하고 오브젝트도 정리하도록 수정. (`PlacementModel.cs`, `PlacementModel+Ctrl.cs`, `PlaceableObject.cs`, `UIFurnitureList.cs`, `SaveData.cs`, `SaveManager.cs`)
- [x] **빵 진열 재고 세이브/로드** — `SaveData.Breads`(Count/ProducedCount) 추가. `BreadModel` 항목은 씬의 `Intaraction_BreadStand.Register()` 이후에야 존재해 로드 시점에 바로 적용할 수 없으므로 캐싱(`SaveManager`의 대기 목록) 후 `GameModeLobby+FSM.InitBreadStands()`에서 `ApplyPendingBreadData()` → 각 진열대 `SyncDisplayToSavedCount()`로 실제 빵 오브젝트 개수까지 복원. (`SaveManager.cs`, `BreadModel.cs`, `BreadData.cs`, `Intaraction_BreadStand.cs`, `GameModeLobby+FSM.cs`)
- [x] **층 언락 UI (코드만)** — `UIFloorUnlock` 신규: 현재 언락 층 수/다음 언락 비용 표시 + 언락 버튼(`UIPopupUpgrade`와 동일한 "현재 상태 + 다음 비용 + 버튼" 패턴). `eUIType.UIFloorUnlock` 등록. 프리팹은 아직 없고 스크립트 GUID만 고정해둠(`.cs.meta`). (`Assets/Scripts/UI/Lobby/UIFloorUnlock.cs`)
- [x] **1~6층 씬 배치 완료 (2026-08-23)** — `Assets/Scenes/MainLobby.unity`에 `World_1~5`(층 1~5, 각각 `WaypointGroup.mOrder` 1~5) + `Terrace`(`mOrder` 6, `mIsTerraceZone: 1`)가 전부 배치되어 있고, 각 층은 세로로 10유닛씩 떨어진 별도 로컬 좌표 공간을 가짐(World_1 y=0 … World_5 y=40). `LobbyFloorCameraController`도 씬에 부착됨. `PlacementGridArea`는 6층 전부(1개씩) 배치되어 있고 전 층이 동일한 로컬 지오메트리(로컬 pos `(0,-0.78)`, 스케일 `(2.6,2.4)`, 콜라이더 크기 `(6.8166,3.2347)` 오프셋 `(0.0041,-0.1354)`) — 언제/어느 커밋에서 채워졌는지는 불명확하나 문서(구 버전)의 "2~5층 미배치" 서술은 더 이상 사실이 아님.
- [x] **빵 진열대 5개 층 배치 + 발견된 진짜 갭 수정 (2026-08-23)** — 5개 층(`World_1~5`) 전부에 `Intaraction_BreadStand` 인스턴스(`BreadStand_Floor1~5`, `mTableId` 1~5)를 배치. 배치 과정에서 `BreadStand.prefab`/`Bread.prefab`이 **RectTransform/CanvasRenderer(UI) 기반으로 잘못 authoring되어 있던 것**(스크립트는 Transform/SpriteRenderer 전제인데 씬의 층들은 Canvas가 전혀 없는 순수 Transform 계층이라 그대로 뒀으면 안 보이거나 깨졌을 상황)을 발견해 SpriteRenderer 기반으로 재작성함(같은 GUID 유지, `Table.prefab` 스프라이트를 재염색해 임시 비주얼로 사용). 또한 **5개 층 어디에도 `Trigger_Bread` 웨이포인트가 없어서 NPC의 `BuyBread` 행동 큐 단계가 항상 실패하던 것**(빵 진열대를 배치해도 NPC가 찾아갈 방법이 없었음)을 발견해 `BreadStand.prefab`에 `Trigger_Bread` 자식 웨이포인트를 추가(인스턴스별 `mTableId`를 진열대와 매칭). (`Assets/Datas/UI/Lobby/BreadStand.prefab`, `Bread.prefab`, `Assets/Scripts/Interaction/Intaraction_BreadStand.cs`)
- [x] **`UIFloorUnlock` 프리팹 제작 + 등록 + 진입 버튼 연결 완료 (2026-08-23)** — `UI_Popup_FloorUnlock.prefab` 신규 제작, `eUIType.UIFloorUnlock`을 `UIManager.prefab`에 등록, `UI_Root_Lobby.prefab`에 "층 언락" 버튼을 배치하고 `UIRootLobby.mBtnFloorUnlock`에 연결(클릭 시 `UIFloorUnlock` 오픈). 이 6단계는 이제 5개 팝업(2·3·4단계)과 달리 등록뿐 아니라 진입 버튼까지 완전히 끝남.
- [x] **(2026-10-12) 층 구조 변경 — 매장 B3~1F + 테라스 T1~T3 (7층)** — 위의 「1~5층 + 6층 테라스」 서술은 이전 구성이다. 새 규칙은 [게임 로비](Lobby.md#층-구성-2026-10-12-변경) 참고.
  - **코드(완료)**: `Floor.csv`(Tid/Name/FloorType/UnlockOrder/UnlockCost) + `FloorRow/FloorTable` 신규. `FloorModel`을 "Order 1~N 열림"에서 열린 층 목록(`HashSet`) + 종류별 해금(`TryUnlockNextFloor(eFloorType)`)으로 변경. `WayPointManager.GetTerraceGroup()`은 열린 테라스 중 무작위. `LobbyFloorCameraController`는 1F에서 시작, 층 버튼 i = 층 ID 순 i번째 층(글자는 Floor.csv Name). `UIFloorUnlock` 매장/테라스 두 줄. `SaveData.UnlockedFloors` + `FloorLayoutVersion`(2), 구 세이브는 층 ID +1 변환.
  - **씬/프리팹(완료)**: `MainLobby`의 World_B2/B1/1F/T1/T2/T3 `mOrder` 1~6 → 2~7, World_B2를 복제해 World_B3(y=-21, `mOrder` 1) 추가 + `UIRootLobby.mWaypointGroups`에 등록(빠지면 B3에 손님이 안 옴). 층 버튼은 `UI_Root_Lobby.prefab` Grid를 3열(26×13)로 바꿔 7개(첫 줄 T3 T2 T1 / 1F B1 B2 / B3), `mFloorButtons`는 아래→위(B3…T3). `UI_Popup_FloorUnlock.prefab` 175×140으로 키우고 매장/테라스 두 줄(텍스트 + [해금]). 씬·UIManager의 오래된 RectTransform override 정리.
  - **검증(Play)**: 구 세이브 변환(B2·B1 열림 유지, 가구 층 1→2), 1F에서 시작, 손님 스폰은 열린 매장층에 고르게, 테라스는 T1만 → T2 해금 후 T1/T2 반반, 매장/테라스 따로 해금·비용 차감, B3 버튼으로 카메라 이동. 테스트 후 save.json 원복.
- **CharStaff는 여전히 미배치** — 캐릭터 프리팹 자체가 없음(아트 리소스 부재). 다만 `CharNpc.cs:221-229`가 `GetComponentInParent<CharStaff>() == null`이면 즉시 `ProcessOrderPayment()`로 폴백하도록 이미 짜여 있어(2026-08-19 `CharStaff` 도입 당시부터), **CharStaff 없이도 카운터 결제는 정상 동작함** — 없으면 픽업 게이지 연출만 생략됨. 즉 기능 블로커가 아니라 순수 비주얼 보강 항목으로 우선순위가 낮음.

**후속 작업(에디터/아트, 남은 것)**:
- `CharStaff`를 붙일 캐릭터 프리팹(스프라이트/애니메이터) 제작 — 아트 리소스 필요, 임시로 기존 NPC 리소스 재사용 가능(`Assets/Datas/Characters/NPC/TestChar.prefab` 등 참고).
- 프리팹 완성 후 각 층에 배치하고, 기존 `Trigger_Order` 웨이포인트(현재 각 층 `PlacementGridArea`의 자식으로 존재)를 `CharStaff` 자식으로 재배선(선택 사항 — 없어도 동작하지만 컨벤션상 "웨이포인트는 가구/NPC 소유"에 맞추려면 필요).
- 빵 진열대 배치 위치(`(-6.5, 2, 0)`, 층별 `PlacementGridArea` 콜라이더 수치로 역산한 값)는 씬 파일 숫자만으로 계산했고 Unity 에디터로 시각 확인은 못 했음 — 다음에 에디터 열면 벽/웨이포인트와 안 겹치는지 확인 필요.
- 층 배경 아트, 잠금 층 오버레이 비주얼, 빵 진열대/카운터 전용 아트(현재는 `Table.prefab` 스프라이트 재염색한 임시 비주얼).
- [x] **빵 진열 겹침 버그 수정 (2026-08-23)** — `Intaraction_BreadStand.SpawnBread()`가 `mActiveBreadQueue.Count` 순번을 기준으로 격자 배치(`BreadSpawnSpacing`/`BreadSpawnPerRow` 상수, 4개씩 한 줄)하도록 수정. 겸사겸사 발견된 버그도 수정: `go.transform.localScale = Vector3.one` 강제 설정 때문에 `Bread.prefab`에 authoring한 작은 스케일(0.3)이 스폰 직후 무시되고 있었음 — 해당 줄 제거(부모 파라칭 시 `SetParent(worldPositionStays: true)` 기본 동작이 알아서 월드 스케일을 유지함). 러프 버전이라 픽업으로 앞쪽 슬롯이 비어도 뒤쪽이 당겨지진 않음(빈 자리가 남을 수 있음) — 기능 블로커 아님. (`Assets/Scripts/Interaction/Intaraction_BreadStand.cs`)
- [x] **(2026-10-07 기록 → 같은 날 완료) 가구 배치 세이브를 셀 좌표 기반으로 전환** — 전환 전에는 `PlacedFurnitureRecord`는 셀 주소가 아니라 **월드 좌표(`Vector3 Position`)만** 저장한다. 로드 시(`PlacementModel.RespawnSavedFurniture`) 저장된 월드 좌표에 그대로 `Instantiate`(재스냅 없음)하고, 영역 판정(`FindAreaContaining` → `TilePlacementArea.Contains`)과 점유 셀 계산(`OccupyBase/OccupySub` → `GetFootprintOrigin`)은 **현재 타일맵의 `WorldToCell`로 다시 역산**한다. 그래서 세이브 이후 배치 타일맵/Grid의 위치·셀 크기·앵커가 바뀌면 (1) 가구는 옛 월드 좌표에 그대로 있는데 점유 셀은 새 기준이라 보이는 위치와 점유 칸이 어긋나고, (2) 저장 위치에 타일이 없으면 area가 null이 되어 경고 로그만 남고 화면엔 보이지만 재드래그 불가 + 점유 없음 상태가 된다. 개선안: 층 ID(`WaypointGroup.Order`) + 셀 좌표(footprint origin)를 저장하고 로드 시 해당 층 영역의 `GetCellCenterWorld`로 위치를 재계산. 구 세이브(월드 좌표) 호환 마이그레이션 필요. (`PlacementModel.cs`, `PlacementModel+Ctrl.cs`, `TilePlacementArea.cs`, `SaveData.cs`)
  - **완료 내용**: `PlacedFurnitureRecord`/`PlacedFurnitureSaveEntry`에 `Floor`(WaypointGroup.Order) + `Cell`(footprint 좌하단 셀) 추가. 배치 확정(`Confirm`) 시 기록하고, 로드 시 `Floor`로 영역을 찾아 `TilePlacementArea.GetFootprintCenterWorld(Cell)`로 위치를 재계산한다. `Floor==0`인 구 세이브는 저장 좌표를 포함하는 영역에서 층/셀을 역산해 채우고 다음 저장부터 새 형식으로 기록된다. `Position`은 구 세이브 변환용으로만 남김. (`SaveManager.cs` 포함)
- [x] **배치 칸을 `EnvironmentGrid` 배경에 맞게 재정렬 (2026-10-07~08)** — 층마다 보이지 않는 타일맵 2개(렌더러 없음, `Assets/Datas/TestFile/TileAssets/Grass.asset`으로 칠함)로 배치 칸을 정의한다.
  - `PlaceableObjects/PlacementTilemap`: 배치 가능한 모든 칸 = 모래 바닥 x -13..11 / y -7..3(275칸, 바깥 잔디·덤불 테두리 제외) + 벽 x -12..14 / y 4..6(81칸, 벽 스프라이트 32×96이라 3칸 높이).
  - `PlaceableObjects/PlacementWallTilemap`: 그중 벽 칸(81칸). `TilePlacementArea.mWallTilemap`이 이걸 가리킨다(예전엔 `BackgroundGrid/.../WallTilemap`).
  - 중간에 칸을 GameObject 프리팹(`PlacementFloorTile`/`PlacementWall`)으로 바꿨다가 "굳이 필요 없다"는 판단으로 같은 칸 배치 그대로 Tilemap 방식으로 되돌림(2026-10-08). 칸 수정은 에디터 Tile Palette로 두 타일맵을 칠하면 된다.
  - 옛 배경 `BackgroundGrid`(층별 Floor/Decoration/WallTilemap)는 참조하는 곳이 없어져 6개 층 모두 씬에서 삭제함. 보이는 배경은 `EnvironmentGrid`만 사용(`EnvironmentGrid`의 빈 `WallTilemap` 삭제, `WallTilemap ` 이름 끝 공백 제거).
- [x] **테이블(빵 진열대) 프리팹을 칸 기준으로 재정비 (2026-10-07)** — `Table.prefab`이 루트 스케일 (0.38,0.88)·콜라이더 0.39×0.88로 1칸과 안 맞았고, 스프라이트(`TestFile/Table2.png`)가 `002e1ff` 리소스 정리에서 삭제돼 비어 있었음. 다른 가구(카펫/바닥타일/벽지)와 같은 구조로 맞춤: 루트·`Square` 스케일 1, 콜라이더 1×1, 스프라이트 `FurnitureArt/Display/fur_0100_bread_display_table_v01`(32px=1칸), NPC 웨이포인트 `Waypoint_1`은 테이블 아래 칸 중앙(로컬 0,-1). `Intaraction_BreadStand` 빵 진열은 3열×3줄(간격 0.25/0.15)로 칸 안에 들어가게 하고 9개 초과분은 같은 자리에 겹쳐 쌓음.
- [x] **벽지 1×3(벽 한 줄) + 그림을 표로 지정 (2026-10-11)** — `Furniture.csv` 30002 Height 1→3, `WallpaperPanel.prefab`을 1×3 칸 가운데 정렬로 변경. 벽지 종류는 프리팹 1개(`FurniturePrefabs/WallpaperPanel`)를 같이 쓰고, `PlaceableObject.SetFurnitureTid()`가 표의 `Atlas`+`FrontResourceName`으로 스프라이트를 바꿔 끼움(없으면 프리팹 그림 유지). 아틀라스는 `Datas/Atlas/FurnitureAtlas.spriteatlas`(`FurnitureArt` 폴더 전체 포함, Addressables 주소 `FurnitureAtlas`). 새 벽지 추가 = 그림을 `FurnitureArt` 아래에 넣고 CSV 한 줄 추가. 아틀라스 조회는 `ExtensionUI.GetAtlasSprite()`로 UI와 공용.
- [x] **가구 에셋 폴더 분리 (2026-10-11)** — 아트 원본은 `Datas/FurnitureArt/{Tiles, Display(매장용 진열 가구), Dining(테라스용 손님 테이블·의자)}`, 배치용 프리팹은 `Datas/FurniturePrefabs/`(같은 하위 분류)로 분리. 옛 `Datas/World`는 `FurniturePrefabs`로 이름 변경(`Table` → `Display/`, `WallpaperPanel`·`FloorTilePanel`·`CarpetRug` → `Tiles/`, `Dining/`은 빈 폴더). Addressables 그룹 `Worlds` → `FurniturePrefabs`, 주소 `Worlds/*` → `FurniturePrefabs/*`, `Furniture.csv`·`SubFurniture.csv`의 `PrefabPath`도 같이 변경(프리팹 GUID는 유지). 타일 팔레트 프리팹(`Tile_Palette_*`, `MarketTestPalette*`)은 에디터 도구라 `FurnitureArt/Tiles`에 둠. 카펫 전용 분류가 생기면 `CarpetRug`를 옮길 것.
- [ ] **(TODO) 유저 꾸미기 — 벽지/바닥 변경 + 벽 가구 (2026-10-11 방향 확정)** — 유저가 직접 꾸민다: 벽지(바닥) 변경, 액자·선반 등 벽 설치 가구. 현재 `WallpaperPanel`(30002 벽지)·`FloorTilePanel`(30003 바닥타일)은 칸 단위 오브젝트 임시 샘플로 유지(벽 가구 배치 규칙·LayoutOrder 겹침 검증용, 그림은 새 팔레트 타일 재사용). 설계 시 검토: 벽지/바닥은 칸마다 오브젝트를 놓기보다 층 단위로 `EnvironmentGrid`의 Wall/FloorTilemap 타일을 교체하는 방식이 나을 수 있음(방 전체 변경이 한 번에 됨). 액자·선반은 기존 벽 가구 경로(`FurnitureType`=벽 또는 `FixedType`=벽고정 → `PlacementWallTilemap` 칸에만 배치) 그대로 사용 가능.
  - **바닥 진행 (2026-11-01)**: 바닥타일을 층별 런타임 바닥 Tilemap(`TilePlacementArea` `FloorTileLayer`) + RuleTile 칠하기로 전환. `Furniture.csv` 바닥 행을 세트 단위로 합침(30003·30013·30016·30019·30022 정원석, 30025 숲 흙길, 30026 숲 풀밭, 30005~30010 숲길 돌바닥 단색). 아트 설정 `FurnitureVisualData.FloorTile`, 생성 툴 `FloorTileSetBuilder`. 세이브 `SaveData.FloorTiles`, 구 바닥 배치는 로드 시 버림. 벽지는 아직 칸 단위 오브젝트. `flr_0130_Wood_Floor_Tile`(7색)은 CSV 미등록. 숲 흙길은 막다른 끝/외톨이 칸 그림이 없어 직선 조각으로 대체.
- [x] **테이블 앞 손님 접근 칸 점유 (2026-10-11)** — 가구 프리팹 자식 `Waypoint` 위치를 칸 오프셋으로 바꿔(`PlaceableObject.AccessOffsets`, 현재 `Table.prefab`은 왼쪽 칸) `TilePlacementArea`가 접근 칸을 예약. 일반 가구(레이어 2 이상)는 다른 가구의 접근 칸에 놓을 수 없고, 접근 칸이 영역 밖·벽이거나 일반 가구로 막힌 위치에는 테이블을 놓을 수 없음. 바닥타일/카펫은 접근 칸에 깔 수 있음. 기존 세이브의 위반 배치는 복원 시 그대로 둠(재배치할 때부터 적용). 프리팹에서 Waypoint를 옮기면 접근 칸도 따라감.
- [x] **가구 비워둘 칸(작업자 설정) + 4방향 회전 (2026-10-11)** — 배치 중 확정/취소 옆 `회전` 버튼(PC는 R키)으로 Down→Right→Up→Left. 표의 `CanRotate=false`면 회전 버튼 숨김. 회전하면 footprint 가로·세로, 손님 칸(자식 Waypoint 실제 위치 포함), 비워둘 칸, 콜라이더가 같이 돈다. 그림은 Down/Up=`FrontResourceName`, Right=`SideResourceName`, Left=옆면 좌우반전(아틀라스에 없으면 프리팹 그림 유지). 방향은 세이브(`PlacedFurnitureSaveEntry.Direction`, 구 세이브=Down).
  - **작업자 설정법**: 가구 프리팹 루트의 `PlaceableObject` → `Clearance` 목록에 칸 추가. 기준은 정면이 아래(Down)일 때, 가구 좌하단 칸이 (0,0)(예: 왼쪽 (-1,0), 위 (0,1), 2칸 가구 오른쪽 끝 다음 칸 (2,0)). 프리팹을 선택하면 Scene 뷰에 흰 칸=가구, 파란 칸=손님 칸(자식 Waypoint), 빨간 칸=비워둘 칸이 보인다(에디터에서는 콜라이더 크기로 칸 수를 어림). 비워둘 칸은 다른 일반 가구만 막고 바닥타일·카펫은 허용, 벽/배치 영역 밖에 걸려도 배치 가능. 손님 칸은 영역 안 바닥이어야 함. 두 테이블이 같은 칸을 함께 비워두는 건 허용.
- **별개로 남은 것**: `LobbyCharUI.AttachBread()`가 픽업된 빵을 손님이 들고 있는 동안의 크기를 `RectTransform.SetSizeWithCurrentAnchors()`로 조정하는데, 이것도 옛 UI(RectTransform) 버전의 `Bread.prefab`을 전제로 한 코드라 지금은 `GetComponent<RectTransform>()`이 항상 null이라 조용히 스킵됨(null 체크가 있어 에러는 안 남). 진열 중일 때는 스케일이 고쳐졌지만 손님이 들고 있는 동안의 크기 조정은 아직 미해결 — 다음에 볼 만한 후보.

## 진행 시 유의사항
- **CTable/CSV 추가 이력(승인 완료)**: 스페셜 주문 삭제(2026-08) 작업 중 "레시피 개발북" 아이템을 위해 `Assets/CTable/TableEnum.cs`의 `eItemType`에 `Normal` 추가, `Assets/CSV/Item.csv`에 `Tid=1002` 행 추가(사용자 승인됨). 획득 경로는 이제 `UIPopupIngredientShop`에서 골드 구매로 구현됨(5단계 3번 참고).
- **(2026-08-23 문서 전체 재감사 결과) `UIManager.prefab`의 `mCachedUIDic` 등록은 이 문서가 다루는 UI 8종(`UIPopupOfflineIncome`/`RecipeBook`/`Upgrade`/`BreadMinigame`/`BreadProduction`/`IngredientShop`/`Workshop`/`FloorUnlock`) 전부 이미 완료되어 있음.** 예전엔 이게 공통 병목이라고 적혀 있었으나 더 이상 아님. `UIPopupRecipeBook`/`UIPopupUpgrade`의 진입 버튼도 같은 날 마저 연결해서, 이제 이 문서가 다루는 범위 안에서는 "등록됐는데 여는 방법이 없는" UI가 없음.
- **가공섬(5단계)의 상점/재배형 공방은 신규 테이블 없이 기존 `DrinkIngredientRow`/`BreadIngredientRow`의 `Price` 컬럼 + `ItemRow`를 그대로 재사용해 완성됨.** "신규 테이블 필요 가능성" 문구는 이제 사실이 아님(2026-08-23 재확인).
- 2단계(카운터 능력치)만 여전히 신규 데이터 테이블이 필요할 가능성이 있음 — `Assets/CTable`, `Assets/CSV`는 직접 수정 금지 대상이므로 착수 전 반드시 먼저 확인받을 것
- 신규 Model/Controller는 `Assets/Scripts/ViewModel/` 하위에 `{Name}Model.cs` / `{Name}Model+Ctrl.cs` 구조로 추가
- `GameInstance.Init()` 이후에만 유효한 매니저/모델 접근은 CLAUDE.md의 "GameInstance 의존 초기화 규칙"을 따를 것
- **이 문서는 에디터 작업이 Claude Code 세션 밖에서 진행되면 며칠 안에 실제 상태와 어긋난다는 게 이번 재감사(2026-08-23)로 확인됨** — "미착수"/"등록 필요" 같은 상태 문구를 그대로 믿지 말고, 착수 전에 관련 스크립트의 `Open()` 호출 여부, `UIManager.prefab`/대상 씬의 GUID 참조를 실제로 grep해서 확인할 것.
