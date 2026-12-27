// 카드에 자기 내용을 채우는 꾸미기 가구 부품(축음기·메뉴판). 이름과 [옮기기]는 FurnitureCard가 붙이므로 버튼은 하나까지 넣는다.
public interface IFurnitureCard
{
    // 카드가 열려 있는 동안 계속 불린다. 지금 상태만 보고 채운다.
    void BuildCard(WorldCardContent card);
}
