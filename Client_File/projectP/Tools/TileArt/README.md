# 임시 맵 타일 생성 스크립트

로비 층 맵에 쓰는 **임시 도트 타일**(32px, PPU 32)을 그리는 Python 스크립트입니다. 정식 아트가 나오면 같은 파일 이름으로 png만 바꿔 넣으면 됩니다.

| 스크립트 | 만드는 그림 | 쓰는 층 |
|---|---|---|
| `gen_interior_tiles.py` | `flr_0200_interior_checker`(체크 바닥), `wal_0200_interior_shop_wall_set`(벽지+판넬), `wol_0200_interior_wall_cap`(외곽 벽 47장) | 매장층 1F, B1~B3 |
| `gen_garden_tiles.py` | `flr_0210_garden_grass`(풀·징검돌), `wal_0210_garden_hedge_fence_set`(나무·생울타리·울타리), `bg_0210_garden_sky`(하늘), `wol_0210_garden_hedge_border`(수풀 47장) | 테라스 T1~T3 |

## 다시 그리기 (색·모양 조정)

```bash
# Pillow 필요: pip install pillow
python Tools/TileArt/gen_interior_tiles.py Assets/Datas/Graphic/Furniture/FurnitureArt/Tiles <임시폴더>
python Tools/TileArt/gen_garden_tiles.py   Assets/Datas/Graphic/Furniture/FurnitureArt/Tiles <임시폴더>
```

- 첫 번째 인자 = 타일 폴더. png를 `{분류}/{세트}/Sprites/`에 덮어씁니다.
- 두 번째 인자 = 47장 시트의 이웃 모양 순서(`*_masks.json`)를 저장할 곳. 프로젝트에는 필요 없습니다.
- 시드가 고정이라 고치지 않고 돌리면 지금 png와 똑같이 나옵니다.
- 시트 크기·칸 배치를 바꾸지 않았다면 Unity에서 다시 가져오기만 하면 됩니다(슬라이스·Tile/RuleTile·팔레트는 그대로).

## 주의

- 외곽 벽/수풀 시트(47장)는 칸 순서가 RuleTile 규칙과 1:1로 묶여 있습니다. 순서(`masks`)를 바꾸면 RuleTile도 다시 만들어야 합니다.
- 무작위 RuleTile(풀·징검돌·하늘)은 Perlin 노이즈로 그림을 고르는데 값이 가운데(0.5)에 몰립니다. 자주 나올 그림을 `m_Sprites` 배열 가운데에, 드문 그림을 양 끝에 둡니다(현재 배율 0.93).
