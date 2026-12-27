using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 태블릿의 앱. 왼쪽 앱 줄 순서다.
public enum eTabletApp
{
    Zzik,
    Ttol,
    Hire,
    Chat,
}

// 찍찍이의 분류 탭 순서.
public enum eZzikTab
{
    Ingredient,
    Recipe,
    Ticket,
    Farm,
}

// 똘이의 분류 탭 순서.
public enum eTtolTab
{
    Furniture,
    Facility,
    Floor,
}

// 태블릿 팝업(프리팹 UI_Popup_Tablet). 상점 세 곳과 똘이 문자가 들어 있고, 창을 닫지 않고 앱만 바꾼다.
// 오른쪽 패널은 그대로 두며, 어두운 바깥이나 ×를 누르면 팝업만 닫힌다.
public class UIPopupTablet : UIWndBase, IUIParam<UIPopupTablet.Param>
{
    public struct Param
    {
        public eTabletApp App;
        // 상점의 분류 탭(eZzikTab·eTtolTab). null이면 마지막에 보던 탭.
        public int? Tab;
        // 처음부터 골라 둘 상품이나 심을 재료. 0이면 첫 상품.
        public int ItemTid;
        // 문자에서 처음부터 골라 둘 칸.
        public FarmSlotData Slot;
    }

    [Header("App")]
    [Tooltip("eTabletApp 순서.")]
    [SerializeField] private UITabBar mApps;
    [SerializeField] private UIPixelIcon mFace;
    [Tooltip("말하는 이의 얼굴. eTabletApp 순서.")]
    [SerializeField] private Sprite[] mFaceSprites;
    [SerializeField] private TextMeshProUGUI mTextTalk;

    [Header("Page")]
    [SerializeField] private UITabletShopPage mShopPage;
    [SerializeField] private UITabletHirePage mHirePage;
    [SerializeField] private UITabletChatPage mChatPage;

    private readonly ZzikCatalog mZzik = new ZzikCatalog();
    private readonly TtolCatalog mTtol = new TtolCatalog();
    private readonly int[] mLastTabs = new int[2];
    private Param mParam;

    public eTabletApp CurrentApp => (eTabletApp)mApps.Selected;

    public override eUIType GetUIType() => eUIType.PopupTablet;

    public override void Init()
    {
        base.Init();
        mShopPage.Init(tab => mLastTabs[mApps.Selected] = tab);
        mHirePage.Init();
        mChatPage.Init();
        mApps.Init(index => Show(new Param { App = (eTabletApp)index }));
        GameInstance.Model.Staff.Changed.Where(_ => isActiveAndEnabled).Subscribe(_ => RefreshTalk()).AddTo(this);
    }

    public void Set(Param param) => mParam = param;

    public override void Open()
    {
        base.Open();
        Show(mParam);
    }

    protected override void OnLanguageChanged() => Show(new Param { App = CurrentApp });

    private void Show(Param param)
    {
        mApps.Mark((int)param.App);
        mFace.Set(mFaceSprites[(int)param.App]);
        RefreshTalk();

        bool isShop = param.App == eTabletApp.Zzik || param.App == eTabletApp.Ttol;
        mShopPage.gameObject.SetActive(isShop);
        mHirePage.gameObject.SetActive(param.App == eTabletApp.Hire);
        mChatPage.gameObject.SetActive(param.App == eTabletApp.Chat);

        if (isShop)
        {
            int app = (int)param.App;
            mLastTabs[app] = param.Tab ?? mLastTabs[app];
            mShopPage.Open(param.App == eTabletApp.Zzik ? mZzik : (IShopCatalog)mTtol, mLastTabs[app], param.ItemTid);
        }
        else if (param.App == eTabletApp.Hire)
        {
            mHirePage.Open();
        }
        else
        {
            mChatPage.Open(param.Slot, param.ItemTid);
        }
    }

    private void RefreshTalk()
    {
        int resumes = GameInstance.Model.Staff.Resumes.Count;
        string text = CurrentApp != eTabletApp.Hire ? Localize.Get("Tablet_Talk" + CurrentApp)
            : resumes > 0 ? Localize.Format("Tablet_TalkHire", resumes) : Localize.Get("Tablet_TalkHireEmpty");
        mTextTalk.SetTextEx(text);
    }
}
