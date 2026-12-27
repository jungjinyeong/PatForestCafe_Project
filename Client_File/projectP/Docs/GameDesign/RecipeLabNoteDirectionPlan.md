# 레시피 연구소 · G 연구 노트 연출 적용 작업계획서

> **[v5 이전 구현]** 2026-12-25에 v5로 바뀌기 전의 코드를 설명하는 문서입니다. 지금 상태는 [v5 구현 상태](../GDD_v5/Implementation.md)를 봅니다. (v5 11장) 연구 연출의 작업 기록입니다.

- 작성: 2026-12-16
- 원본: `Assets/R&D/CafeReview/CafeReview/` (CLAUDE.md 요청서, README.md, CafeG.html 웹 시안)
- 적용 대상: 가공섬 레시피 연구소 `UI_Popup_RecipeLab` / `UIPopupRecipeLab.cs`

---

## 1. 요약

R&D의 "G 레시피 연구 노트" 연출(컵에 재료가 차오르고 노트에 연필로 기록 → 제작 시 노트 스케치 → 음료 튀어나옴 → 도장)을 기존 레시피 연구소에 입힌다.
웹 시안은 **배치·타이밍·모션만** 참고하고, 화면 UI는 프로젝트의 기존 Unity UI(UIButtonEx, Galmuri 폰트, Localize)를 사용한다.
판정·소모·저장은 기존 체계(Drink.csv 매칭, RecipeBookModel, 레시피 개발권 1002, 재료 소모)를 그대로 쓴다.

## 2. R&D 자료 분석

### 2.1 리소스 목록

| 폴더 | 내용 | 규격 | 사용 여부 |
|---|---|---|---|
| Cups | hot/ice × empty·frame·glass·mask·sample | 94×94 | frame·glass·mask 사용(empty·sample은 참고) |
| Cutouts | 재료 20종 투명 분리본 | 92×76 | 사용(노트 아이콘·모이는 연출) |
| Icons | 재료 20종 배경 포함본 | 92×76 | 미사용(Cutouts와 택1) |
| Note | paper, pencil(18×96, 하단 중앙 펜촉), stamp(260×100), circle·arrow·hot·ice·details·whip 스케치 레이어(800×920) | | paper·pencil·stamp 사용, 스케치 레이어는 참고용(획은 paths.json으로 동적 드로잉) |
| FX | ice1·ice2(17×17), steam, cream, puff, spark, stream, drop | 흰색 → 재료색 곱 | 사용 |
| Audio | clink1~4(얼음, clink1=도장), pencil(필기), pop(완성) | 44.1kHz 모노 WAV | 사용 |
| Data | ingredients.json(키·한글명·색상), paths.json(400×460 좌표 SVG 경로) | | 데이터로 변환 후 사용 |
| Original | 웹 배경 cafe.png, HOT/ICE WebP 원본 | | 미사용(참고용, 이동하지 않음) |

### 2.2 연출 사양(요청서 + 웹 코드 기준 수치)

| 구간 | 사양 |
|---|---|
| ICE 선택 | 얼음 4개가 128ms 간격으로 낙하(345ms 동안 가속 낙하 후 185ms 바운스), 345ms부터 128ms 간격 충돌음 4회, 총 945ms |
| 재료 투입 | 재료당 560ms. 컵 상단에서 재료색 줄기 + 방울 → 수면 상승(물결 sway), 노트에 아이콘·이름·×수량을 연필로 기록 + 필기음 |
| 중복 투입 | 기존 줄의 숫자만 0~35% 구간 지우고 35~100% 구간 새 숫자 기록 |
| 노트 레이아웃 | 400×460 좌표계, 2열(x 28 / 210), 줄 간격 34, 시작 y 90. HOT/ICE 라벨 우상단 |
| 휘핑 | 선택한 경우에만 컵에 크림, 스케치에 whip 획 추가 |
| 제작 1 | 노트가 400ms ease-out으로 중앙 확대(시작 회전 3°) |
| 제작 2 | 동그라미 → 화살표(시작 y = 82 + 34 × floor((재료종류−1)/2) + 17) → 컵 본체(700ms, 온도별) → details(260ms) → whip(선택 시). 각 획 260ms, 획마다 필기음 |
| 제작 3 | 선택 재료 아이콘이 550ms 동안 노트 중앙(174, 325)으로 모임(재료별 4.9% 지연) → pop음 → 560ms 동안 완성 음료가 튀어나옴(오버슈트) + 14개 연기/반짝임 방사 |
| 제작 4 | 도장 "개발 성공!"(반시계 약 11°) + clink1 → 650ms 후 결과 화면(음료 + 이름). 최초 ★ / 재발견 ✓ |
| 투입 다시 보기 | 순서·수량 보존, (ICE면 얼음 945ms) → 180ms 대기 → 투입+필기만 재생. 소비·발견 없음, 재생 중 입력 차단 |
| 규칙 | 첫 재료 후 온도 고정, 중복 포함 최대 9회, 취소는 전체 초기화만(초기화 시 빈 HOT) |

### 2.3 컵 페인팅(paintDrink) 핵심

- 94×94 픽셀 격자에 프레임 이미지를 그린 뒤, 컵 내부를 x=−25..25 열 단위로 직접 칠한다.
- 내부 폭 함수: HOT `23 − 4·t`(y 31→60), ICE `25 − 10·t^0.7`(y 21→76). 타원 림(back/front), 바닥 곡선, 수면 타원 + 물결.
- 층 인덱스 = (1 − depth) × qty + 미세 sin 노이즈 → 아래부터 투입 순서대로 층. 수면 하이라이트(+27), 가장자리 어둡게(−20), 측면 반사광 픽셀.
- 수위 = `base − (base − rim) × min(1, qty·0.4 − max(0, qty−2)·0.37)`.
- → **Texture2D(94×94, Point) + RawImage**에 CPU로 그대로 포팅한다(재료당 560ms 동안만 매 프레임 갱신, 8.8K 픽셀 수준이라 부담 없음).

## 3. 기존 프로젝트와의 차이(갭)

| 항목 | R&D 시안 | 현재 프로젝트 | 처리 방향 |
|---|---|---|---|
| 재료 | 20종 고정 | DrinkIngredient.csv 24종(얼음 제외 23) | **결정 필요 ①** |
| 재료 선택 | 버튼 20개 직접 투입, 최대 9회 | 슬롯 5칸 + 선택 모달 | 버튼 그리드 직접 투입으로 교체 |
| 발견 판정 | 어떤 조합이든 이름 생성 → 발견 | Drink.csv 조합+온도 정확 일치 시에만 발견 | 기존 판정 유지, **불일치 시 연출 결정 필요 ②** |
| 소모 | 없음 | 신규 발견 시 개발권 1 + 재료(+얼음) 소모 | 기존 유지(제작하기 시점), 투입·다시 보기는 소모 없음 |
| 재료 색 | ingredients.json hex | 없음 | **결정 필요 ③**(CSV 컬럼 or SO) |
| 재료 아이콘 | Cutouts 20종 | IngredientAtlas에 4종만 존재 | Cutouts를 아틀라스 규칙명으로 편입, CSV Icon 채우기는 승인 필요 |
| 결과 화면 | ★ 새 레시피 / ✓ 기록된 레시피 | Discovered / AlreadyKnown / NotFound 3분기 | ★=Discovered, ✓=AlreadyKnown, NotFound는 ② |
| 효과음 | WebAudio | `SoundManager.PlayEffect`가 리스트에 넣기만 하고 재생 안 함 | SFX 재생 경로 신규 구현 |
| 기타 UI | 없음 | 꾸리 NPC 대사, 확인 팝업, 분석 연출, 오픈된 레시피 목록, 도움말 | **결정 필요 ④** |

### 3.1 재료 키 매핑(R&D → DrinkIngredient.csv)

| R&D 키 | Tid | 비고 | R&D 키 | Tid | 비고 |
|---|---|---|---|---|---|
| water | 100001 물 | | tea | 100009 홍차잎 | |
| milk | 100002 우유 | | matcha | 100010 녹차가루 | |
| espresso | 100003 원두 | | lemon | 100011 레몬 | |
| vanilla | 100005 바닐라시럽 | | grape | 100014 청포도 | |
| caramel | 100006 카라멜시럽 | | strawberry | 100015 딸기 | |
| chocolate | 100007 초콜릿시럽 | | banana | 100016 바나나 | |
| whippedCream | 100022 생크림 | 휘핑 연출 대상 | blueberry | 100017 블루베리 | |
| | | | mango | 100018 망고 | |

- R&D에만 있음(6): peach 복숭아, mint 민트, honey 꿀, coconut 코코넛, rose 장미 → 테이블 행 없음
- 프로젝트에만 있음(8): 헤이즐넛시럽, 자몽, 오렌지, 플레인요거트, 탄산수, 흑당시럽, 펄, 타로 → 아트·색 없음(병 모양 Cutout은 12종이 같은 병에 색만 다르므로 색만 정하면 병 아이콘 재사용 가능)

## 4. 결정 사항 (2026-12-16 확정)

> 확정 결과: ① R&D 20종을 모두 테이블에 추가(매핑 15종 + R&D 전용 5종 복숭아·민트·꿀·코코넛·장미 → 100025~100029) ② 권장안 ③ `Color` 컬럼 추가 승인 ④ 기존 부가 UI 유지(분석 연출만 노트 연출로 대체).
> ⑤는 구현하면서 바뀜: 튀어나오는 음료와 결과 화면 모두 **컵 페인팅 결과(RawImage)**를 쓴다. 실패 결과에는 음료 그림이 없다.

| # | 질문 | 권장안(당시) |
|---|---|---|
| ① | 버튼에 나오는 재료 | **DrinkIngredient.csv 기준(얼음 제외)**. 매핑되는 15종은 R&D 아트, 나머지는 병 그림 + 지정 색. R&D 전용 5종(복숭아 등)은 테이블 추가 전까지 제외 |
| ② | 일치하는 레시피가 없을 때 | 확대·스케치까지 동일하게 재생하고, 음료 대신 연기만 피어오른 뒤 "개발 실패" 도장 → 실패 결과. 소모 없음(현행 규칙) |
| ③ | 재료 색 보관 위치 | DrinkIngredient.csv에 `Color` 컬럼 추가(전체 변환). CSV 수정 금지 규칙 대상이라 승인 필요. 대안: `RecipeLabIngredientVisual` SO(Tid → 색·Cutout) |
| ④ | 기존 부가 UI | 꾸리 대사·개발권 수량·오픈된 레시피·도움말은 유지(배치만 조정), 확인 팝업 유지, 기존 분석 연출(mAnalysisSteps)은 노트 연출로 대체 |
| ⑤ | 완성 음료 표시 | 결과 화면·튀어나오는 음료 = 기존 Drinks 아이콘(drk_*). 컵 페인팅 결과 그림은 선택 화면에서만 사용 |
| ⑥ | 프리팹 레이아웃 | 스크립트·컴포넌트·참조 연결은 MCP로 진행하고, 최종 배치 미세 조정은 에디터에서 직접 확인(대형 프리팹 수작업 편집 최소화) |

## 5. 리소스 이동 계획

R&D 원본은 그대로 두고(삭제는 사용자 판단) **.meta와 함께 복사가 아닌 이동(AssetDatabase.MoveAsset)** 으로 GUID를 유지한다. 실제 폴더 구조(`Assets/Datas/Graphic/...`, `Assets/Datas/Sound/`) 기준.

| 원본 | 대상 | 파일명 규칙 | 임포트 설정 |
|---|---|---|---|
| Cups/{hot,ice}_{frame,glass,mask}.png | `Datas/Graphic/UI/RecipeLab/Cups/` | `rlab_cup_{hot,ice}_{frame,glass,mask}` | Sprite, Point, 압축 없음, Read/Write(mask) |
| Note/paper·pencil·stamp.png | `Datas/Graphic/UI/RecipeLab/Note/` | `rlab_note_paper`, `rlab_note_pencil`(pivot 하단 중앙), `rlab_note_stamp` | Sprite, Bilinear(노트는 image-rendering:auto) |
| Note/circle·arrow·hot·ice·details·whip.png | 이동하지 않음(참고용) | | |
| FX/*.png | `Datas/Graphic/UI/Fx/RecipeLab/` | `rlab_fx_{ice1,ice2,steam,cream,puff,spark,stream,drop}` | Sprite, Point |
| Cutouts/*.png | `Datas/Graphic/UI/Atlas/Icons/Ingredients/` | `ing_01xx_{key}` (기존 번호 규칙 이어서) | 기존 IngredientAtlas 설정 따름 |
| Audio/*.wav | `Datas/Sound/Sfx/RecipeLab/` | `sfx_rlab_{clink1..4,pencil,pop}` | Decompress On Load, Mono |
| Data/paths.json | `Datas/Graphic/UI/RecipeLab/Data/` → 에디터에서 SO로 변환 | `RecipeNoteSketchPaths.asset` | |
| Data/ingredients.json | 변환 후 미보관(색은 ③에 따라 CSV 또는 SO) | | |
| Icons/, Original/, Cups/*_empty·sample | 이동하지 않음 | | |

> 기존 이름 `ing_0140_strawberry` 등 이미 있는 재료(물·우유·원두·딸기·얼음)는 기존 아이콘을 유지하고, Cutout은 없는 재료만 채운다. 아이콘 교체 여부는 아트 비교 후 결정.

## 6. 구현 설계

### 6.1 파일 구성

```
Assets/Scripts/ViewModel/RecipeLab/
├── RecipeLabModel.cs          # 세션 상태: Temp, Sequence(List<int>), IsLocked(첫 투입 후 온도 고정)
└── RecipeLabModel+Ctrl.cs     # TryAdd(최대 9), Reset(→ 빈 HOT), GetCounts, Evaluate(→ Discovered/AlreadyKnown/NotFound)

Assets/Scripts/UI/Drink/RecipeLab/
├── UIRecipeCupPainter.cs      # RawImage + Texture2D 94×94. paintDrink 포팅, 얼음 낙하, 투입 줄기·방울, HOT 김
├── UIRecipeNote.cs            # 노트 페이지: 재료 줄(아이콘+이름+×n), 연필 기록/숫자 고쳐쓰기, HOT/ICE 라벨, 펜 위치
├── UIRecipeNoteLine.cs        # 줄 1개: TMP maxVisibleCharacters 대신 RectMask2D 폭으로 글씨 노출(웹 clip 방식)
├── UISketchStroke.cs          # MaskableGraphic. 폴리라인을 progress만큼 그리기 + 끝점 반환(연필 추적)
├── UIRecipeLabDirector.cs     # 제작 시퀀스(확대→스케치→모임→튀어나옴→도장→결과) / 다시 보기 시퀀스
└── RecipeNoteSketchPaths.cs   # SO: 획 이름별 폴리라인(Vector2[], 400×460 좌표)

Assets/Scripts/Tools/RecipeLab/Editor/
└── RecipeNoteSketchPathImporter.cs  # paths.json(선택한 TextAsset) → SVG M/L/Q/C/S/m/l/q/Z 파싱 → 폴리라인 SO 생성

Assets/Scripts/Utill/
└── RxTween.cs                 # Run(seconds, Action<float>) → IObservable<Unit>. EveryUpdate 기반 진행률 헬퍼(코루틴 대신)
```

- 기존 `UIPopupRecipeLab.cs`는 슬롯/피커/분석 부분을 걷어내고 위 컴포넌트를 조립하는 역할로 개편(.cs.meta GUID 유지).
- `SoundManager`에 `PlaySfx(AudioClip)` 추가(별도 AudioSource `PlayOneShot`, `SfxVolume` 적용). 클립은 팝업의 SerializeField로 참조(경로 하드코딩 금지).

### 6.2 시퀀스 구현 원칙

- 모든 타이밍은 UniRx: `RxTween.Run(0.56f, p => ...)`을 `Concat`/`SelectMany`로 연결, `SerialDisposable`로 관리하고 팝업에 `AddTo(this)`.
- 재생 중에는 `IsBusy` ReactiveProperty로 버튼 interactable·CanvasGroup 입력 차단을 일괄 제어.
- 팝업을 연출 도중 닫으면: 시퀀스 폐기 후 결과만 보존(현행 `mPendingOutcome` 방식 유지). 소모/발견은 기존처럼 **제작하기 확정 시점**에 처리 → 연출이 끊겨도 데이터 일관성 유지.
- 노트 확대: 노트 RectTransform을 중앙 레이어로 reparent 후 400ms 스케일/위치 보간(ease-out), 종료 후 원위치.
- 스케치 좌표: 노트 400×460 → RectTransform 로컬 좌표 변환. 화살표 시작점은 재료 종류 수로 계산.
- 모이는 연출: 투입 순서대로 Cutout Image를 풀링해 2열 위치 → (174, 325) 이동, y는 k² 가속.
- 튀어나옴: 완성 음료 아이콘 스케일 `min(1, 3p) × (1 + 0.18·sin(8p)·(1−p))` + puff/spark 14개 방사.

### 6.3 판정 흐름(제작하기)

1. 개발권 확인 → 확인 팝업(현행 유지).
2. `RecipeLabModel.Evaluate()` → Discovered면 재료 부족 확인 후 소모·발견 등록(현행 로직 이동).
3. 노트 연출 재생 → 도장(성공/실패 ②) → 650ms → 결과: Discovered=★ + `UIDrinkCraftResult`(픽업대/폐기), AlreadyKnown=✓ 결과, NotFound=실패 결과.
4. 결과 닫으면 초기화(빈 HOT).

## 7. 작업 단계

| 단계 | 내용 | 산출물 |
|---|---|---|
| 0 | 결정 사항 ①~⑥ 확정 (CSV 변경 시 승인) | 이 문서 갱신 |
| 1 | 리소스 이동·리네임·임포트 설정, Cutout 아틀라스 편입, SFX 폴더 | 이동된 에셋 |
| 2 | 데이터: paths.json → SO 변환 툴, 재료 색(CSV 전체 변환 또는 SO) | SO / CTable |
| 3 | 기반: RxTween, SoundManager.PlaySfx, RecipeLabModel(+Ctrl) | 스크립트 |
| 4 | 컵: UIRecipeCupPainter(HOT/ICE, 층·수면·반사광, 얼음 낙하, 휘핑, 김) — 단독 테스트 | 스크립트 |
| 5 | 노트: UIRecipeNote/Line(필기·숫자 고쳐쓰기·연필), UISketchStroke | 스크립트 |
| 6 | 팝업 개편: 재료 버튼 그리드(수량 뱃지·보유 수량), 온도 고정, 9회 제한, 초기화·다시 보기·제작하기 | UIPopupRecipeLab.cs |
| 7 | 제작 연출 Director + 결과(★/✓/실패) 연동 | 스크립트 |
| 8 | 프리팹 UI_Popup_RecipeLab 재구성(중앙 컵 / 우측 노트 / 하단 온도·재료·버튼) 및 참조 연결 | 프리팹 |
| 9 | 로컬라이징 키 추가(LocalizeCommon.csv `RecipeLab_*`), 추출 | Localize_*.csv |
| 10 | 검수(아래) + 코드 리뷰 + 기획 문서(SpecialDrinkProduction.md) 갱신 | 보고 |

## 8. 검수 체크리스트(요청서 기준 + 프로젝트 규칙)

- [ ] HOT·ICE 각각 우유 → 말차 → 우유: 노트 2줄, 우유 ×2(숫자만 고쳐쓰기), 컵 층 구분 가능
- [ ] ICE 선택 시 얼음 4개 128ms 간격·충돌음 4회·945ms, 얼음 형태 유지
- [ ] 투입 다시 보기 2회 연속 → 이후 추가 투입·제작 정상, 다시 보기 중 입력 차단, 소모/발견 없음
- [ ] 휘핑 유/무: 컵 크림·스케치 whip 획
- [ ] 최대 9회 도달 시 재료 버튼 비활성, 초기화 → 빈 HOT, 첫 투입 후 온도 버튼 잠금
- [ ] 첫 발견 ★(개발권·재료 소모, 도감 등록) / 재발견 ✓(소모 없음) / 불일치(②)
- [ ] 연출 중 팝업 닫기 → 재오픈 시 결과 유지, 구독 누수 없음
- [ ] 재료 순서만 다른 같은 조합 → 같은 레시피로 판정
- [ ] Play 테스트 시 세이브 오염 주의(발견 등록이 save.json에 저장됨 → 테스트 후 정리), runInBackground 설정 원복

## 9. 리스크

- **CSV 변경**: 재료 색·아이콘·R&D 전용 재료 추가는 모두 `Assets/CSV/` 수정이라 승인 필요.
- **레시피 수 한계**: Drink.csv는 재료 5칸(얼음 포함). 9회까지 투입 가능하지만 6종 이상/과다 수량 조합은 항상 불일치 → ② 연출이 자주 나올 수 있음.
- **SFX 인프라 부재**: 현재 효과음 재생 경로가 없어 SoundManager 확장이 이번 작업에 포함됨.
- **프리팹 규모**: UI_Popup_RecipeLab은 UIManager.prefab/MainLobby 중첩 가능성 → 레이아웃 변경 후 stale RectTransform 오버라이드 정리 필요.
- **폰트**: 웹은 손글씨체(Nanum Pen Script). 요청서대로 기존 Galmuri 사용 → 손글씨 느낌은 기울임(shear)·잉크색으로만 표현.

---

## 10. 구현 결과 (2026-12-16)

### 10.1 주요 파일
- 모델: `Scripts/ViewModel/RecipeLab/RecipeLabModel(.cs, +Ctrl.cs)`. 온도, 투입 순서, 최대 9회, 판정(`Evaluate`)을 담당한다.
- 연출: `Scripts/UI/Drink/RecipeLab/`
  - `UIRecipeCupPainter`: 94×94 컵 페인팅
  - `UIRecipeNote`, `UIRecipeNoteLine`: 노트
  - `UISketchStroke`, `SvgPathPolyline`: 스케치
  - `UIRecipeLabStage`: 시퀀스
  - `UIRecipeLabIngredientButton`, `RecipeLabPalette`
- 공용 코드: `Scripts/Utill/RxTween.cs`(실시간 기준 트윈), `SoundManager.PlaySfx`
- 팝업:
  - `UIPopupRecipeLab.cs`: 슬롯·피커·분석 단계를 걷어내고 재료 그리드와 노트 시퀀스로 바꿈
  - `UIDrinkCraftResult.SetPaintedDrink`
- 리소스:
  - 재료 아이콘 `Atlas/Icons/Ingredients/ing_0150~0173` (IngredientAtlas)
  - `Atlas/Icons/RecipeLab` (RecipeLabAtlas: 연필, puff, spark, 도장 틀)
  - `Texture/RecipeLab` (컵 레이어, 노트 종이)
  - `Sound/Sfx/RecipeLab` (얼음 소리 4개, 연필, pop)

### 10.2 검수 결과 (MainLobby Play)

| 항목 | 결과 |
|---|---|
| HOT 우유→녹차→우유 | 노트 2줄(우유 ×2, 녹차가루 ×1), 머그잔과 김 표시 |
| ICE 같은 순서 | 얼음 4개가 떨어짐(측정 0.949s), 노트 2줄 |
| 다시 보기 2회 → 휘핑 추가 | 순서 유지. 휘핑은 선택했을 때만 그려짐 |
| 최대 9회 / 초기화 | 10번째 입력은 막힘. 초기화하면 빈 HOT 컵으로 돌아감 |
| 불일치 제작 | 스케치 후 "개발 실패" 도장. 개발권과 재료 소모 없음 |
| 첫 발견 / 재발견 | ★ 새 레시피(개발권·재료 소모) / √ 기록된 레시피(소모 없음) |
| 연출 중 닫기 | 시퀀스가 중단되고 노트가 원위치. 다시 열면 결과 표시 |

### 10.3 남은 항목
- `Assets/R&D` 원본 폴더 삭제는 사용자가 판단한다.
- R&D 전용 5종(100025~100029)을 쓰는 레시피는 Drink.csv에 아직 없다.
- 기존 아이콘을 유지한 재료(물, 우유, 원두, 딸기)는 새 아이콘과 화풍이 다르다.
- 실패 결과 박스의 빈 여백 정리(외형 문제).
