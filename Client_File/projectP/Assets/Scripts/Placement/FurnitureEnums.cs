using Sirenix.OdinInspector;

namespace CTable
{
    // eFurnitureFixedType·eFurnitureType·eFurnitureCategory는 Assets/CSV/Enum.csv에서 TableEnum.cs로 생성된다.

    // 배치된 가구가 바라보는 방향. 값 = Down(정면이 아래) 기준 반시계 90° 회전 횟수(칸/손님 위치 계산에 그대로 쓴다).
    // 프리팹은 Down 기준으로 만들고, R키는 시계 방향(Down→Left→Up→Right)으로 돈다.
    // 그림(DirectionalSprite)은 Down=Front, Up=Back, Right=Side, Left=Side 좌우반전.
    public enum eFurnitureDirection
    {
        Down,
        Right,
        Up,
        Left,
    }

    // 가구의 회전(R) 방식. 아트 데이터(FurnitureVisualData)에서 가구마다 지정한다.
    public enum eFurnitureOrientMode
    {
        [LabelText("회전 없음")]
        None,
        [LabelText("일반 가구 (방향별 그림)")]
        DirectionalSprite,  // 일반 가구 — 방향별 스프라이트(앞/뒤/오른쪽/왼쪽, 왼쪽이 없으면 오른쪽을 FlipX), footprint도 같이 돈다
        [LabelText("벽가구 (좌우반전)")]
        FlipXOnly,          // 벽가구 — 좌우반전만
        // 바닥타일은 회전하지 않는다(None). 예전 바닥타일 그림 회전(3)은 없앴다 — 새 값을 추가할 때 3을 재사용하지 말 것.
    }

    // 가구 패널 '가진 가구'의 탭. 표의 FurnitureType/FixedType으로 정한다(PlacementModel.GetPlaceGroup).
    public enum eFurniturePlaceGroup
    {
        FloorFurniture, // 바닥가구 — 아래 그룹이 아닌 가구 전부 + sub가구
        WallFurniture,  // 벽가구 — 벽고정(FixedType=1) 가구(벽지 제외)
        FloorTile,      // 바닥 타일 — FurnitureType=타일
        WallTile,       // 벽 타일 — FurnitureType=벽(벽지)
    }
}
