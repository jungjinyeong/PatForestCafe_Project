// 목록에 보여 줄 가구 한 종류(똘이의 가구 탭, 배치 화면의 가진 가구, 선택한 가구).
public class FurnitureItemData
{
    public int Tid;
    public string Name;
    // 가구 설명(표의 Desc). 비어 있을 수 있다.
    public string Desc;
    public long Price;
    // true면 CTable.SubFurnitureRow, false면 CTable.FurnitureRow 소속 Tid.
    public bool IsSub;
    // 구입 목록 탭 분류(표의 Category).
    public CTable.eFurnitureCategory Category;
    // 차지하는 칸 수(가로×세로).
    public int Width;
    public int Height;
    // 보관 중(산 뒤 배치하지 않은) 개수. 0보다 크면 배치 화면에서 골드 없이 꺼내 놓는다.
    public int StoredCount;
    // 이미 산 무제한 설치 가구(바닥타일·벽지). true면 골드 없이 몇 칸이든 깐다.
    public bool IsUnlimitedUnlocked;
    // 보유 수(배치된 것 포함).
    public int OwnedCount;
    // 색상 번호(FurnitureVisualData 색상 목록 순서). 배치 화면은 색별로 칸을 나눈다. 상점(가구 단위)에서는 0.
    public int ColorIndex;

    public FurnitureItemData Clone() => (FurnitureItemData)MemberwiseClone();
}
