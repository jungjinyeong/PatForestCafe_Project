using System.Linq;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 화면 오른쪽의 아이콘 줄과 패널. 패널은 늘 펼쳐져 있고 평소에는 알림을 보여 준다.
// 상점과 태블릿은 패널을 바꾸지 않고 게임 화면 위에 팝업을 띄운다. 가구를 보는 동안이 배치 모드다.
public class UISidePanel : MonoBehaviour
{
    private const float REFRESH_SECONDS = 0.5f;

    [Tooltip("eSideMenu 순서.")]
    [SerializeField] private UIRailButton[] mRailButtons;

    [Header("Header")]
    [Tooltip("다른 메뉴를 보는 동안 맨 위에 남는 가장 급한 알림 한 줄. 누르면 알림으로 돌아간다.")]
    [SerializeField] private UIButtonEx mBtnTopAlert;
    [SerializeField] private TextMeshProUGUI mTextTopAlert;
    [SerializeField] private GameObject mTitleRoot;
    [SerializeField] private UIPixelIcon mTitleIcon;
    [Tooltip("제목 옆 그림. eSideMenu 순서.")]
    [SerializeField] private Sprite[] mTitleSprites;
    [SerializeField] private TextMeshProUGUI mTextTitle;
    [SerializeField] private UIButtonEx mBtnClose;

    [Header("Views")]
    [SerializeField] private UISideAlertView mAlertView;
    [SerializeField] private UISideStorageView mStorageView;
    [SerializeField] private UISideQuestView mQuestView;
    [SerializeField] private UISideStaffView mStaffView;
    [SerializeField] private UISidePlacementView mPlacementView;
    [SerializeField] private UISideBookView mBookView;
    [SerializeField] private UISideFloorView mFloorView;
    [SerializeField] private UISideOptionView mOptionView;

    private readonly SerialDisposable mRising = new SerialDisposable();

    public eSideMenu Current { get; private set; } = eSideMenu.Alert;
    public UISideStorageView Storage => mStorageView;
    public UISideStaffView Staff => mStaffView;

    // UIRootLobby.Init()에서 부른다.
    public void Init()
    {
        for (int i = 0; i < mRailButtons.Length; i++)
        {
            var menu = (eSideMenu)i;
            mRailButtons[i].Init(() => Toggle(menu));
        }
        mBtnTopAlert.OnSubscribeOnClick(() => Toggle(Current)).AddTo(this);
        mBtnClose.OnSubscribeOnClick(() => Toggle(Current)).AddTo(this);
        mRising.AddTo(this);

        foreach (var view in Views)
        {
            view.Init();
            view.Close();
        }
        Apply(eSideMenu.Alert);

        // 배치 모드는 카드의 [옮기기], 길게 누르기, 상점에서도 켜지고 [배치 끝내기]로 꺼진다.
        GameInstance.Model.Placement.IsEditMode.Skip(1).Subscribe(OnEditModeChanged).AddTo(this);
        this.RepeatWhileActive(REFRESH_SECONDS, RefreshMarks);
        RefreshMarks();
    }

    // 아이콘을 누르거나 단축키를 누를 때. 보고 있던 메뉴를 다시 누르면 알림으로 돌아간다.
    public void Toggle(eSideMenu menu)
    {
        if (IsPopupMenu(menu))
        {
            if (IsTabletOpen(menu))
            {
                GameInstance.Sound.PlayUI(eUISound.Close);
                GameInstance.UI.Close(eUIType.PopupTablet);
            }
            else
            {
                LobbyNavigator.OpenTablet(menu == eSideMenu.Shop ? eTabletApp.Zzik : eTabletApp.Chat);
            }
            RefreshMarks();
            return;
        }

        bool isClosing = menu == Current || menu == eSideMenu.Alert;
        if (Current == eSideMenu.Alert && isClosing)
            GameInstance.Sound.PlayUI(eUISound.Tap); // 이미 알림을 보고 있으면 닫히는 것이 없다
        else
            GameInstance.Sound.PlayUI(isClosing ? eUISound.Close : eUISound.Open);
        Show(isClosing ? eSideMenu.Alert : menu);
    }

    public void Show(eSideMenu menu)
    {
        var placement = GameInstance.Model.Placement;
        if (menu == eSideMenu.Furniture)
        {
            // 밭과 목장에는 가구를 놓을 수 없으므로 마지막으로 본 카페 층으로 간다.
            var floor = GameInstance.Model.Floor;
            if (!floor.IsCafeFloor(floor.ViewingFloor.Value) && floor.GetFloorType(floor.ViewingFloor.Value) != CTable.eFloorType.Kitchen)
                LobbyNavigator.GoFloor(floor.LastCafeFloor);
            placement.SetEditMode(true);
            return;
        }

        if (placement.IsEditMode.Value)
            placement.SetEditMode(false);
        Apply(menu);
    }

    private void Apply(eSideMenu menu)
    {
        GetView(Current).Close();
        Current = menu;
        var view = GetView(menu);
        view.Open();
        // 새 메뉴를 열 때만 올라온다. 알림으로 돌아갈 때는 바로 바뀐다.
        mRising.Disposable = menu != eSideMenu.Alert ? UIMotion.RisePanel(view.SetOffset).Subscribe() : null;

        mTitleRoot.SetActive(true);
        mTitleIcon.Set(mTitleSprites[(int)menu]);
        mTextTitle.SetTextEx(Localize.Get(menu == eSideMenu.Quest ? "Side_QuestTitle" : "Side_" + menu));
        mBtnClose.gameObject.SetActive(menu != eSideMenu.Alert);
        GameInstance.UI.Get<UIRootLobby>(eUIType.RootLobby)?.Overlay.CloseAll();
        RefreshMarks();
    }

    private void OnEditModeChanged(bool isEditMode)
    {
        if (isEditMode)
        {
            // 팝업이 가리고 있으면 가구를 놓을 수 없다.
            GameInstance.UI.CloseAllPopups();
            Apply(eSideMenu.Furniture);
        }
        else if (Current == eSideMenu.Furniture)
            Apply(eSideMenu.Alert);
    }

    private void RefreshMarks()
    {
        var model = GameInstance.Model;
        for (int i = 0; i < mRailButtons.Length; i++)
        {
            var menu = (eSideMenu)i;
            mRailButtons[i].SetSelected(menu == Current || IsTabletOpen(menu));
            mRailButtons[i].SetBadge(GetBadge(menu));
        }

        var top = Current == eSideMenu.Alert ? null : model.Alert.Top;
        mBtnTopAlert.gameObject.SetActive(Current != eSideMenu.Alert);
        mTextTopAlert.SetTextEx(top != null ? top.Text : Localize.Get("Alert_None"));
        mTextTopAlert.color = top != null && top.Level == eAlertLevel.High ? UIColors.WARN : UIColors.MUTED;
    }

    private int GetBadge(eSideMenu menu)
    {
        var model = GameInstance.Model;
        if (menu == Current)
            return 0;
        switch (menu)
        {
            case eSideMenu.Alert: return model.Alert.UnreadCount;
            case eSideMenu.Storage: return model.Storage.GetAll().Count(i => i.IsFull);
            case eSideMenu.Quest: return model.Delivery.NewOrderCount;
            case eSideMenu.Staff: return model.Staff.GetUnstaffedCount();
            case eSideMenu.Book: return model.RecipeBook.HasNew ? -1 : 0;
            case eSideMenu.Floor: return UISideFloorView.GetStoppedPlaceCount();
            default: return 0;
        }
    }

    private static bool IsPopupMenu(eSideMenu menu) => menu == eSideMenu.Shop || menu == eSideMenu.Tablet;

    // 태블릿 팝업이 떠 있으면 상점 앱은 [상점], 문자는 [태블릿] 아이콘이 켜진다.
    private static bool IsTabletOpen(eSideMenu menu)
    {
        var tablet = IsPopupMenu(menu) ? GameInstance.UI.Get<UIPopupTablet>(eUIType.PopupTablet) : null;
        return tablet != null && tablet.gameObject.activeInHierarchy && (tablet.CurrentApp == eTabletApp.Chat) == (menu == eSideMenu.Tablet);
    }

    private UISideView[] Views => new UISideView[]
    {
        mAlertView, mStorageView, mQuestView, mStaffView, mPlacementView, mBookView, mFloorView, mOptionView,
    };

    private UISideView GetView(eSideMenu menu)
    {
        switch (menu)
        {
            case eSideMenu.Storage: return mStorageView;
            case eSideMenu.Quest: return mQuestView;
            case eSideMenu.Staff: return mStaffView;
            case eSideMenu.Furniture: return mPlacementView;
            case eSideMenu.Book: return mBookView;
            case eSideMenu.Floor: return mFloorView;
            case eSideMenu.Option: return mOptionView;
            default: return mAlertView;
        }
    }
}
