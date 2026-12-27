// 자동 생성 파일 — Assets/CSV/Enum.csv를 고치고 Tools/CSV to CS로 다시 만드세요.
namespace CTable
{
    public enum eDrinkType
    {
        Coffee, // 커피
        Tea, // 차
        Ade, // 에이드
        Juice, // 주스
        Smoothie, // 스무디
        BubbleTea, // 버블티
    }

    public enum eDrinkTempType
    {
        Ice, // 아이스
        Hot, // 핫
    }

    public enum eItemType
    {
        Money, // 재화
        Normal, // 일반 아이템
    }

    public enum eMoneyType
    {
        Gold, // 골드
    }

    public enum eFurnitureFixedType
    {
        Fixed, // 고정 — 한번 배치되면 이동 불가
        WallFixed, // 벽고정 — 벽에 붙어서만 배치 가능
        Free, // 자유 — 어디든 자유 배치
    }

    public enum eFurnitureType
    {
        DessertTable, // 빵테이블
        Counter, // 계산대
        Exit, // 출입구 — 층 필수 시설(옮기기만 가능)
        Stairwell, // 통합 계단실
        Kiosk, // 키오스크
        Wall, // 벽
        Tile, // 타일
        Carpet, // 카펫
        Stool, // 의자(스툴) — 테라스 좌석(Trigger_Seat 웨이포인트). 테라스층에 놓인 수 = 테라스 수용 인원
        Deco, // 장식 — 기능 없는 꾸미기 가구(화분·울타리·랜턴·기둥 등)
        DiningTable, // 식탁 — 테라스 상호작용 가구(Trigger_TerraceUse 웨이포인트). 테라스 손님이 돌아다니며 이용
        VendingMachine, // 자판기 — 테라스 수입 가구. 손님이 쓸 때마다 재고 1개를 팔아 골드
        FoodStall, // 포장마차 — 테라스 수입 가구. 손님이 쓸 때마다 재고 1개를 팔아 골드
        Oven, // 오븐 — 매장층에 원하는 자리에 배치. 놓을 수 있는 수 = 산 오븐 수. 누르면 오븐 카드
        RecipeLab, // 레시피 연구대 — 조리실 필수 시설(옮기기만 가능). 누르면 연구대 카드
        Mailbox, // 우편함 — 매장층 시설(옮기기만 가능). 새 배달 요청이 있으면 편지 그림  누르면 배달 화면
        Light, // 조명 — 켜기/끄기 상태가 있는 꾸미기 가구(랜턴·촛대 등)
        ProcessingMachine, // 가공 시설 — 조리실 필수 시설(옮기기만 가능). 누르면 가공 시설 카드
        PickupTable, // 음료 픽업대 — 매장층 필수 시설(옮기기만 가능). 손님이 주문한 음료를 받는 곳(Trigger_Pickup)
    }

    public enum eFurnitureCategory
    {
        All, // 전체 — 표에 쓰지 않는 "전체" 탭 전용 값
        Facility, // 시설 — 계산대·키오스크·계단실·출입구·오븐·레시피 연구대·우편함
        Display, // 진열대
        Table, // 테이블·의자
        Light, // 조명
        Deco, // 장식 — 화분·카펫·자판기 등
        FloorWall, // 바닥·벽지 — 바닥타일과 벽지
    }

    public enum eFloorType
    {
        Store, // 매장층(B2~1F) — 손님이 디저트를 사고 결제하는 층
        Terrace, // 테라스층(T1~T3) — 손님이 마지막에 들러 머무는 층
        Kitchen, // 조리실(특별층) — 가공 시설·연구대. 손님이 오지 않음
        Farm, // 밭 — 작물·나무·차 슬롯
        Ranch, // 목장 — 동물 슬롯
        Village, // 마을 — 이웃집에서 상점과 패널로 이어지는 그림 장소. 손님이 오지 않음
    }

    public enum eIngredientKind
    {
        Raw, // 원재료
        Processed, // 가공품
    }

    public enum eIngredientPlace
    {
        None, // 나는 곳 없음(무한 재료)
        Farm, // 밭
        Ranch, // 목장
        Kitchen, // 조리실
        Shop, // 찍찍이 상점만
    }

    public enum eCropKind
    {
        None, // 키우지 않음
        Crop, // 작물
        Tea, // 차
        Tree, // 나무
        Animal, // 동물
    }

    public enum eStaffJob
    {
        Farm, // 밭
        Ranch, // 목장
        Kitchen, // 조리실
    }

    public enum eNewsType
    {
        PopularDrink, // 인기 음료
        Season, // 계절과 축제
        Villager, // 마을 사람 이야기
    }
}