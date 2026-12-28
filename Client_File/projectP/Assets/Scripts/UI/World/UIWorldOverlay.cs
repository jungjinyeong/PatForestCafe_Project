using UniRx;
using UnityEngine;

// 게임 화면(월드) 위에 뜨는 것: 대상 카드, 말풍선, 커서를 올렸을 때의 이름표, 재료를 얻었을 때의 연출.
// 카드는 한 번에 하나이고 층이나 메뉴를 바꾸면 닫힌다.
public class UIWorldOverlay : MonoBehaviour
{
    [Tooltip("상단 바와 오른쪽 패널을 뺀 게임 화면 영역. 카드는 이 밖으로 나가지 않는다.")]
    [SerializeField] private RectTransform mArea;
    [SerializeField] private UIWorldCard mCard;
    [Tooltip("가공 시설은 카드 대신 그 자리에서 조작한다.")]
    [SerializeField] private UIKitchenPanel mKitchenPanel;
    [SerializeField] private UIWorldBubble mBubble;
    [SerializeField] private UIWorldHover mHover;
    [SerializeField] private UIWorldGain mGain;
    [Tooltip("배치 모드에서 고른 가구 위에 뜨는 버튼.")]
    [SerializeField] private UIPlacementFurnitureBar mFurnitureBar;

    private readonly SerialDisposable mPendingCard = new SerialDisposable();
    // 떠 있는 말풍선이 손님이 스스로 한 말인지. 유저가 연 것이 아니라서 Esc로 닫을 것으로 세지 않는다.
    private bool mIsSpeech;
    private Camera mCamera;
    private LobbyFloorCameraController mFloorCamera;

    // UIRootLobby.Init()에서 부른다.
    public void Init(LobbyFloorCameraController floorCamera)
    {
        mFloorCamera = floorCamera;
        mCamera = floorCamera.WorldCamera;
        mCard.Init(mArea, mCamera);
        mKitchenPanel.Init(mArea, mCamera);
        mBubble.Init(mArea, mCamera);
        mHover.Init(mArea, mCamera);
        mGain.Init(mArea, mCamera);
        mFurnitureBar.Init(mArea, mCamera);
        mPendingCard.AddTo(this);

        GameInstance.Model.Floor.ViewingFloor.Subscribe(_ => CloseOpened()).AddTo(this);
        MessageBroker.Default.Receive<WorldBubbleRequest>().Subscribe(r => ShowSpeech(r.Target, r.Text)).AddTo(this);
    }

    // 카드나 말풍선, 상단 바의 설명 카드, 직원 패널의 말풍선이 떠 있는지(Esc로 먼저 닫는다).
    public bool IsAnyOpen => mCard.IsOpen || mKitchenPanel.IsOpen || (mBubble.IsOpen && !mIsSpeech) || GameInstance.UI.HudController.Topbar.IsCardOpen || IsStaffBubbleOpen;

    // 유저가 보고 있는 대상인지(커서가 올라가 있거나 카드가 열려 있음).
    public bool IsFocused(IWorldTarget target) => mCard.IsShowing(target) || mHover.IsShowing(target);

    public void CloseAll()
    {
        mPendingCard.Disposable = null;
        CloseOpened();
    }

    // 층이 바뀔 때도 부른다. 도착하면 열기로 한 카드(mPendingCard)는 남겨 둔다.
    private void CloseOpened()
    {
        mCard.Close();
        mKitchenPanel.Close();
        mBubble.Close();
        CloseTopbarCard();
        CloseStaffBubble();
    }

    private static void CloseTopbarCard() => GameInstance.UI.HudController.Topbar.CloseCard();

    // 직원 패널의 말풍선은 패널에 붙어 있지만 게임 화면 위에 뜨므로 카드와 함께 닫는다.
    private static UISideStaffView StaffView
    {
        get
        {
            var root = GameInstance.UI.Get<UIRootLobby>(eUIType.RootLobby);
            return root != null ? root.SidePanel.Staff : null;
        }
    }

    private static bool IsStaffBubbleOpen => StaffView != null && StaffView.IsBubbleOpen;

    private static void CloseStaffBubble()
    {
        if (StaffView != null)
            StaffView.CloseBubble();
    }

    public bool ShowCard(IWorldTarget target)
    {
        mBubble.Close();
        CloseTopbarCard();
        CloseStaffBubble();
        if (target is FurnitureTarget furniture && mKitchenPanel.Open(furniture))
        {
            mCard.Close();
            return true;
        }
        mKitchenPanel.Close();
        return mCard.Open(target);
    }

    // 손님이나 직원을 눌렀을 때.
    public void ShowBubble(IWorldTarget target, string text)
    {
        if (!CanShowBubble(target, text))
            return;
        mCard.Close();
        mKitchenPanel.Close();
        CloseStaffBubble();
        mBubble.Open(target, text);
        mIsSpeech = false;
    }

    // 손님이 스스로 하는 말. 유저가 열어 둔 카드와 말풍선은 닫지 않는다.
    private void ShowSpeech(IWorldTarget target, string text)
    {
        if (!CanShowBubble(target, text) || (mBubble.IsOpen && !mIsSpeech))
            return;
        mBubble.Open(target, text);
        mIsSpeech = true;
    }

    private bool CanShowBubble(IWorldTarget target, string text) =>
        !string.IsNullOrEmpty(text) && target?.TargetTransform != null && IsOnScreen(target.TargetTransform.position);

    // 그 가구가 있는 층으로 옮겨 가는 중이면 도착한 뒤에 카드를 연다.
    public void ShowPlacementCard(int placementId)
    {
        int floor = GameInstance.Model.Placement.GetFloorOf(placementId);
        mPendingCard.Disposable = GameInstance.Model.Floor.ViewingFloor
            .Where(f => f == floor)
            .Take(1)
            .DelayFrame(1)
            .Subscribe(_ =>
            {
                var target = FurnitureTarget.Create(PlaceableObject.FindByPlacementId(placementId));
                if (target == null)
                    return;
                mFloorCamera.EnsureVisible(target.TargetBounds);
                ShowCard(target);
            });
    }

    private bool IsOnScreen(Vector3 worldPosition)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(mArea, mCamera.WorldToScreenPoint(worldPosition), null, out var local);
        return mArea.rect.Contains(local);
    }
}
