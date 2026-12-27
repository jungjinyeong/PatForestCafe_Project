// 누르면 바로 반응하는 꾸미기 가구 부품(조명·축음기·책장·전화기 …). 같은 GameObject에 PlaceableObject가 있어야 한다.
public interface IFurnitureTap
{
    // 누른 즉시 하는 일. 이어서 카드를 열어야 하면 false.
    bool HandleTap();
}
