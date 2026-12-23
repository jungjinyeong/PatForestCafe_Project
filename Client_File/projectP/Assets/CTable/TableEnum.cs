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
        VendingMachine, // 자판기 — 테라스 전용 수입 가구. 손님이 이용할 때마다 FurnitureRow.UseIncome 골드
        FoodStall, // 포장마차 — 테라스 전용 수입 가구. 손님이 이용할 때마다 FurnitureRow.UseIncome 골드
        Oven, // 오븐 — 매장층 필수 시설(층마다 1개 · 옮기기만 가능). 로비에서 누르면 오븐 제작 화면
        RecipeLab, // 레시피 연구대 — 1F 필수 시설(옮기기만 가능). 로비에서 누르면 레시피 연구실
        Mailbox, // 우편함 — 1F 필수 시설(옮기기만 가능). 배달 주문이 오면 알림,누르면 배달 화면
        Light, // 조명 — 켜기/끄기 상태가 있는 꾸미기 가구(랜턴·촛대 등)
        ProcessingMachine, // 가공 기계 — 특별층 필수 시설(옮기기만 가능). 누르면 가공섬 시설 팝업(유제품 공방·양봉장)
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
        Special, // 특별층(생산 공방) — 손님이 오지 않는 레시피 연구·가공 전용 층. 처음부터 열림
    }

    public enum eIngredientType
    {
        Drink, // 음료 재료 — 커피머신·레시피 연구소에서 사용
        Dessert, // 빵 재료 — 오븐 반죽에서 사용
        Both, // 공용 재료 — 음료와 빵 양쪽에서 사용(예: 우유)
    }
}