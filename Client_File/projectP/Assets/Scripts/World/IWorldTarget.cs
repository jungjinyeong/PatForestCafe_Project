using UnityEngine;

// 월드에서 누르면 반응하는 대상(시설·가구·밭 칸·손님·직원).
// 겹쳐 있을 때 누가 눌리는지는 InputManager가 정한다: 받을 것 → 시설·가구 → 손님·직원.
public interface IWorldTarget
{
    // 카드·말풍선이 따라다니는 오브젝트. 사라지면 카드도 닫힌다.
    // 파괴된 뒤에도 불리므로(카드·말풍선·이름표가 매 프레임 확인) 그때는 null을 돌려준다.
    Transform TargetTransform { get; }
    // 카드가 가리지 않아야 하는 그림 영역(월드 좌표).
    Bounds TargetBounds { get; }
    // 커서를 올리면 보이는 이름(이름표가 늘 붙어 있어 따로 띄우지 않으면 null)과, 테두리를 두를 그림.
    string TargetName { get; }
    SpriteRenderer TargetRenderer { get; }
    // 바로 받을 것(수확, 가공 보너스)이 있는지.
    bool HasClaim { get; }
    // 누르고 있는 동안 그림이 한 칸 내려간다.
    void SetPressed(bool isPressed);
    // 누른 즉시 하는 일(수확, 빵 고르기 창, 직원 보내기 …). 이어서 카드를 열어야 하면 false.
    bool HandleTap();
    // 카드 내용을 채운다. 카드가 없는 대상이면 false.
    bool BuildCard(WorldCardContent card);
    // 누르면 뜨는 말풍선 문구. 없으면 null.
    string GetBubbleText();
    // 말풍선에 붙는 버튼. 없으면 null.
    WorldCardButton GetBubbleButton();
}
