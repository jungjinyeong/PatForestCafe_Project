using CTable;
using UnityEngine;

public enum eVillageHouse
{
    Cafe,
    Seed,
    Wood,
    Post,
    Office,
    Hall,
    Kitchen,
    Farm,
    Ranch,
}

// 마을의 집 하나. 누르면 카드가 뜨고, 카드의 버튼이 그 집이 맡은 화면이나 장소로 보낸다.
// 이름·설명·버튼 글은 LocalizeCommon.csv의 Village_{집}Name / Desc / Button(회관은 버튼 없음).
public class VillageHouseView : MonoBehaviour, IWorldTarget
{
    [SerializeField] private eVillageHouse mHouse;
    [Tooltip("누르는 동안 한 칸 내려가는 그림(낮·저녁·밤을 함께 담은 오브젝트).")]
    [SerializeField] private Transform mPicture;
    [Tooltip("테두리와 카드 자리의 기준이 되는 낮 그림.")]
    [SerializeField] private SpriteRenderer mRenderer;

    private Vector3 mHome;

    // 파괴된 뒤에도 불린다(IWorldTarget 설명 참고).
    public Transform TargetTransform => this != null ? transform : null;
    public Bounds TargetBounds => mRenderer.bounds;
    public string TargetName => GetText("Name");
    public SpriteRenderer TargetRenderer => this != null ? mRenderer : null;
    public bool HasClaim => false;

    public void Init() => mHome = mPicture.localPosition;

    public void SetPressed(bool isPressed)
    {
        if (this != null)
            mPicture.localPosition = isPressed ? mHome + Vector3.down * WorldMotion.DOT : mHome;
    }

    public bool HandleTap() => false;

    public bool BuildCard(WorldCardContent card)
    {
        card.Title = TargetName;
        card.Status = GetText("Desc");
        // 회관은 보낼 곳 없이 오늘 소식지 제목을 바로 보여 준다.
        if (mHouse == eVillageHouse.Hall)
        {
            foreach (var page in GameInstance.Model.Village.GetNews())
                card.AddLine(page.Title, string.Empty);
            return true;
        }
        card.AddButton(GetText("Button"), Enter, eCardButtonStyle.Main);
        return true;
    }

    public string GetBubbleText() => null;
    public WorldCardButton GetBubbleButton() => null;

    private string GetText(string part) => Localize.Get($"Village_{mHouse}{part}");

    private void Enter()
    {
        switch (mHouse)
        {
            case eVillageHouse.Cafe: LobbyNavigator.GoFloor(GameInstance.Model.Floor.LastCafeFloor); break;
            case eVillageHouse.Seed: LobbyNavigator.OpenTablet(eTabletApp.Zzik); break;
            case eVillageHouse.Wood: LobbyNavigator.OpenTablet(eTabletApp.Ttol); break;
            case eVillageHouse.Office: LobbyNavigator.OpenTablet(eTabletApp.Hire); break;
            case eVillageHouse.Post: LobbyNavigator.OpenPanel(eSideMenu.Quest); break;
            case eVillageHouse.Kitchen: LobbyNavigator.GoPlace(eFloorType.Kitchen); break;
            case eVillageHouse.Farm: LobbyNavigator.GoPlace(eFloorType.Farm); break;
            case eVillageHouse.Ranch: LobbyNavigator.GoPlace(eFloorType.Ranch); break;
        }
    }
}
