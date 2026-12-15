클로버섬 여름 애니메이션 | projectP

설치
CloverMotionSummer 폴더를 Assets 바로 아래에 복사합니다. 기존 CloverSpring과 독립적입니다.
Play 모드 밖에서 Tools > ProjectP > Clover Seasons/Summer를 실행합니다.
Project 창에 선택된 CloverIslandSummer.prefab을 테스트 씬 원점에 배치합니다.
재실행 시 별도 출력 폴더가 생성됩니다. 정적 맵과 동시에 표시하지 마세요.
기준 화면 1536×864, PPU 100, 16:9, 직교 카메라 (0,0,-10), 회전 0, Size 4.32.
기본 SpriteRenderer를 사용합니다. 프로젝트 조명으로 색이 달라지면 해당 파이프라인의 Unlit 스프라이트 재질을 지정합니다.

재생과 편집
Play 모드에서 12.5fps, 100프레임, 8초 루프가 자동 재생됩니다. Edit 모드에는 정지 맵이 보입니다.
각 자식의 CloverFlipbookSummer Speed를 0으로 하면 일시 정지, 1이 기본, 2는 두 배속입니다.
효과를 숨기려면 자식 GameObject를 끄세요. 부모 건물의 GameObject를 끄면 자식도 함께 사라집니다.
Ground 아래 Waterfall, Cloud1~3, Glint1~11이 있습니다. Cloud와 Glint는 새 효과입니다.
RecipeLab 아래 Smoke0, Ranch 아래 Cows 및 Smoke1, Farm 아래 Windmill, MilkFactory 아래 Smoke2, Apiary 아래 Bee1~5가 있습니다. Plantation은 정적입니다.
여름 정지 배경의 원래 구름은 그대로이며 추가된 작은 구름만 움직입니다.
계절 전환 로직은 없습니다. Prefab Variant에서 Ground와 건물의 Sprite를 직접 교체하세요.
원본과 같은 중심 피벗, 크기 및 PPU를 유지합니다. 건물에 주변 지형이 일부 포함되어 있습니다.
Cows, Windmill, Waterfall은 여름 이미지의 변경 픽셀을 포함해 다른 계절에는 해당 효과를 끄거나 시트도 교체하세요.
시트는 10열×10행, 왼쪽 아래부터 오른쪽으로 읽습니다. 시트 변경은 재생 전 Inspector에서 합니다.

로컬 Codex 검증
Unity MCP에서 projectP를 확인하고 기존 작업과 미저장 씬을 보존하세요. 새 테스트 씬에서 위 메뉴를 실행하세요.
Prefab 8개, 활성 CloverFlipbookSummer 25개, 스크립트 누락과 Console 오류를 확인하세요.
Play 모드에서 8초 이상 재생하고 2개 시점의 Game View를 비교하세요. 건물별로 껐다 켜면서 자식 효과와 빈터 경계를 확인하세요.
테스트 종료 후 Play 모드를 해제하고 테스트 씬만 별도 저장하세요. 자동 계절 교체는 구현하지 마세요.
