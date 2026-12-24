# 가공섬

> **[현재 구현, 없앨 예정]** v5에서 가공섬은 없어지고 밭, 목장, 조리실로 바뀝니다. 새 기능을 여기에 더하지 말고 [기획서 v5](../GDD_v5/README.md)의 7장, 8장을 봅니다.

- 재료를 수급하는 섬. 지도 위 시설을 눌러 재료를 얻는다.
- 시설 목록(`Assets/CSV/IngredientFacility.csv`, 시설 Tid → 생산 재료 Tid 목록)

| Tid | 시설 | 생산 재료 | 지도 건물 (계절 섬 프리팹) |
|-----|------|-----------|---------------|
| 1001 | 목장 | 우유(음료/디저트), 계란, 생크림 | Ranch |
| 1002 | 유제품 공방 | 버터, 치즈, 크림치즈, 플레인요거트 | MilkFactory |
| 1003 | 농장 | 과일류(레몬·자몽·오렌지·청포도·딸기·바나나·블루베리·망고), 밀가루, 팥앙금, 마늘, 건포도 | Farm |
| 1004 | 차 재배 | 홍차잎, 녹차가루, 타로 | 지도에 없음 (통합형 시설로 정리 예정) |
| 1005 | 커피 농장 | 원두 | Plantation (임시 — 통합형 시설 확정 전까지 커피로 연결) |
| 1006 | 양봉장 | 설탕, 시럽류(헤이즐넛·바닐라·카라멜·초콜릿·흑당), 꿀(재료 추가 예정) | Apiary |
| - | 레시피 연구소 | - (그림만 남음 — 2026-12-23부터 로비 1F 책상에서 연다) | RecipeLab |

- 생산 방식(임시): 시설을 누를 때마다 생산 재료 중 하나를 무작위로 1개 얻는다. 상세 생산 방식은 기획 확정 전.
- 시설이 없는 재료(물·얼음·탄산수 등 기본/무한 재료, 펄·초콜릿 등)는 로비 상점 구매로만 얻는다.
- 가공섬에 남은 기능: 디저트 미니게임, [로비로]. (레시피 연구소는 로비 1F 책상으로 이전)
- 로비로 옮긴 기능: 상점(상점가 찍찍이 [재료 구입]), 디저트 제작(로비 오븐), 재배형 공방(일꾼 고용).

## 계절 섬 (2026-12-15)

- 가공섬 지도는 계절마다 다른 섬(봄·여름·가을·겨울)으로 바뀐다. 계절 = `BusinessModel.CurrentSeason`(Season.csv, 일차 기준).
- **Season.csv `IslandPrefab`** = 그 계절 섬 프리팹의 Addressables 주소. 비우면 섬을 바꾸지 않는다(경고 로그).
  - 기본값: `IngredientIsland/IslandSeason_Spring` / `_Summer` / `_Autumn` / `_Winter`
- 리소스: `Assets/Datas/IngredientIsland/{Season}/Art/` (Ground 1536×864 + 건물 6개 + 플립북 시트 25개 + `Tracks.json`). 원본은 `Assets/R&D/CloverMotion{Season}`.
- 프리팹 생성: Project 창에서 계절 폴더를 선택하고 `Tools/IngredientIsland/계절 섬 프리팹 생성`을 실행한다.
  → `{폴더}/IslandSeason_{폴더명}.prefab`이 만들어지고 Addressables 그룹 `IngredientIsland`에 자동으로 등록된다. 다시 실행하면 같은 프리팹을 덮어쓴다.
  - 건물↔시설 매칭은 빌더 상수표(`IslandSeasonPrefabBuilder.FACILITY_BY_PART`)에 있다.
- 표시: 월드 SpriteRenderer(PPU 100). 가공섬을 여는 동안 로비 카메라를 끄고 섬 전용 카메라(직교 Size 4.32)를 켠다(`IngredientIslandWorld`).
  - 플립북: 12.5fps, 100프레임, 8초 루프(`IslandFlipbook`, Speed 0 = 정지 / 1 = 기본 / 2 = 두 배속).
  - 계절이 바뀌면 섬이 보이는 중엔 즉시, 아니면 다음에 열 때 교체한다. 현재 계절 프리팹 하나만 메모리에 둔다.
