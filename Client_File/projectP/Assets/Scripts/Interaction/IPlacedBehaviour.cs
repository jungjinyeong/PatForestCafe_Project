// 배치에 딸린 상태를 갖는 가구 부품(진열대의 빵, 오븐의 트레이, 자판기의 재고 …). 같은 GameObject에 PlaceableObject가 있어야 한다.
public interface IPlacedBehaviour
{
    // 자리가 확정됐거나 세이브·되돌리기로 다시 놓였을 때.
    void OnPlaced(int placementId);
    // 보관함으로 치울 때. 테마만 바꿀 때는 부르지 않는다.
    void OnRemoved(int placementId);
}
