using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using Cysharp.Threading.Tasks;

[Serializable]
public enum eUIType
{
    Min = 0,

    RootIntro = eUILayerType.Menu << 16,    // 나고 프롤로그(UIRootPrologue)
    RootLobby,
    RootLogin,
    RootIngredientIsland,     // 미사용. 번호가 밀리면 UIManager.prefab 등록이 어긋나므로 남겨 둔다.
    RootSaveSelect,

    // 아래에서 '미사용'은 v5 화면으로 바뀌며 없어진 창이다.
    PopupOption = eUILayerType.Popup << 16, // 미사용
    PopupDrinkRecipeProduction, // 미사용
    PopupOrderDetail,           // 미사용
    PopupDessertSelect,         // 미사용
    PopupOfflineIncome,         // 미사용
    PopupCollection,            // 미사용
    PopupUpgrade,               // 미사용
    PopupDessertMinigame,       // 미사용
    PopupDessertProduction,     // 미사용
    PopupIngredientShop,        // 미사용
    PopupWorkshop,              // 미사용
    PopupFloorUnlock,           // 미사용
    PopupWarehouse,             // 미사용
    PopupStaff,                 // 미사용
    PopupShopStreet,            // 미사용
    PopupShopFurniture,         // 미사용
    PopupJobOffice,             // 미사용
    PopupDelivery,              // 미사용
    PopupRecipeLab,
    PopupFurnitureList,         // 미사용
    PopupPlacementConfirm,
    PopupComingSoon,            // 미사용
    PopupDessertRecipeShop,     // 미사용
    PopupConfirm,
    PopupSettlement,
    PopupTablet,
    PopupSkin,
    PopupBook,
    PopupBreadSelect,
    PopupCoffeeMachine,
    PopupDrinkExtra,

    HudController = eUILayerType.AlwaysOnTop << 16,
    Loading,
    SystemMsg,

    Max,
}

public enum eUILayerType
{
    Min = 0,
    Menu,
    Popup,
    AlwaysOnTop,
}

public class UIWndStack
{
    public List<UIWndBase> m_uiStack = new List<UIWndBase>();

    public void Add(UIWndBase wnd)
    {
        if(m_uiStack.Contains(wnd))
        {

        }
        else
        {
            m_uiStack.Add(wnd);
        }
    }

    public void Pop(eUIType type)
    {
        var find = m_uiStack.Find(x => x.GetUIType() == type);
        if (find)
        {
            find.Close();
            m_uiStack.Remove(find);
        }
    }

    public bool IsContain(eUIType type)
    {
        return m_uiStack.Find(x => x.GetUIType() == type) != null;
    }

    public void Clear()
    {
        m_uiStack?.Clear();
    }
}

public class UIManager : MonoBehaviour
{
    readonly string UI_PATH_INFO_PATH = "UIPathInfo";

    UIWndStack mUIWndStack;

    // test code
    [SerializeField]
    SerializableDictionary<eUIType, UIWndBase> mCachedUIDic = new SerializableDictionary<eUIType, UIWndBase>();

    Dictionary<eUIType, UIWndBase> mUiContains = new Dictionary<eUIType, UIWndBase>();
    UIWndBase mCurUI = null;

    private UIPathInfo mUiPathInfo = null;
    public UIPathInfo UIPathInfo
    {
        get
        {
            if (mUiPathInfo == null)
            {
                mUiPathInfo = UnityEngine.Resources.Load<UIPathInfo>("UIPathInfo");
            }
            return mUiPathInfo;
        }
    }

    [SerializeField]
    SerializableDictionary<eUILayerType, Canvas> mTargetCanvasDic = new SerializableDictionary<eUILayerType, Canvas>();

    [SerializeField]
    UIHudController mHudController;
    public UIHudController HudController => mHudController;

    [SerializeField]
    UIIndicator mIndicator;
    public UIIndicator Indicator => mIndicator;

    // 화면 전환 연출(UI_Transition 프리팹, Animator의 In/Out 클립). 층 이동 등에서 쓴다.
    [SerializeField]
    UITransition mTransition;
    public UITransition Transition => mTransition;

    public Canvas GetTargetCanvas(eUILayerType type)
    {
        if (mTargetCanvasDic.TryGetValue(type, out var canvas))
            return canvas;
        else
        {
            Logger.Error($"ui layer type : {type} ::: target canvas is null");
            return null;
        }
    }

    static UIManager mInstance;
    public static UIManager Instance { get { return mInstance; } }

    void Awake()
    {
        EnsureInstance();
    }

    // 씬에 놓인 UIManager의 Awake가 GameInstance.Awake보다 늦게 불릴 수 있다(오브젝트 간 Awake 순서는 보장되지 않음).
    // 그러면 GameInstance.Init → 로비 UI 열기 시점에 Instance가 비어 있으므로, GameInstance.Init이 먼저 불러 준다.
    // 두 번 불려도(이후 Awake) 한 번만 초기화한다.
    public void EnsureInstance()
    {
        if (mInstance == this)
            return;

        Logger.Log("awake ui");
        mInstance = this;
        DontDestroyOnLoad(this);
        mUIWndStack = new UIWndStack();

        SetupCanvasRenderMode();
    }

    // UI 캔버스는 Screen Space - Overlay로 그린다.
    // 메인 카메라(PixelPerfectCamera, Upscale Render Texture)에 Screen Space - Camera로 붙이면, 로비 휠 줌
    // (LobbyFloorCameraController가 기준 해상도를 바꾸는 방식)에 UI까지 같이 확대되고 저해상도 RT로 뭉개진다.
    // Overlay는 카메라와 무관하게 화면 해상도 그대로 그려서 줌 영향을 받지 않는다. 정렬은 각 캔버스 sortingOrder 그대로.
    private void SetupCanvasRenderMode()
    {
        foreach (var canvas in mTargetCanvasDic.Values)
        {
            if (canvas == null)
                continue;

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = null;
        }
    }

    void Start()
    {
        Initialize();
    }

    public void Initialize()
    {
        foreach(var ui in mCachedUIDic)
        {
            // 이미 Open()되어 mUiContains에 등록된 UI는 꺼진 상태로 되돌리지 않는다.
            if (mUiContains.ContainsKey(ui.Key))
                continue;

            ui.Value.gameObject.SetActive(false);
        }
    }

    public void Destroy()
    {
        mUiPathInfo = null;

        mUiContains?.Clear();
        mUiContains = null;

        mUIWndStack?.Clear();
    }

    /// <summary>
    /// 씬 이동 시 ui clear
    /// </summary>
    public void Clear()
    {
        foreach (var ui in mUiContains)
        {
            GameObject.Destroy(ui.Value.gameObject);
        }

        mUIWndStack?.Clear();
        mUiContains?.Clear();
    }

    public T OpenAlwaysOnTop<T, T1>(eUIType uiType, T1 param) where T : UIWndBase
    {
        UIWndBase ui = null;
        if (!mUiContains.TryGetValue(uiType, out ui))
        {
            string uiPath = GetUIPath(uiType);
            GameObject uiPrefab = Resources.Load(uiPath) as GameObject;
            if (uiPrefab != null)
            {
                ui = Instantiate(uiPrefab).GetComponent<UIWndBase>();
                DontDestroyOnLoad(ui);
                ui.gameObject.name = uiPrefab.name;
                RectTransform rect = ui.gameObject.GetComponent<RectTransform>();
                rect.SetParent(GetTargetCanvas(eUILayerType.AlwaysOnTop).gameObject.transform);
                rect.offsetMax = Vector2.zero;
                rect.offsetMin = Vector2.zero;
                rect.localPosition = Vector3.zero;
                rect.localScale = Vector3.one;
                rect.rotation = Quaternion.identity;
                mUiContains.Add(uiType, ui);

                ui.Init();
            }
        }
        ui.transform.SetAsLastSibling();
        ui.Open();
        return ui as T;
    }

    public T Open<T, T1>(eUIType uiType, T1 param) where T : UIWndBase
        where T1 : struct
    {
        eUILayerType layerType = GetLayerType(uiType);

        if(layerType == eUILayerType.AlwaysOnTop)
        {
            var aways = OpenAlwaysOnTop<T, T1>(uiType, param);
            return aways;
        }

        if (layerType == eUILayerType.Menu && mCurUI != null)
        {
            mCurUI.Close();
        }

        UIWndBase ui = null;

        if (!mUiContains.TryGetValue(uiType, out ui))
        {
            if(mCachedUIDic.TryGetValue(uiType, out var cachedUI))
            {
                if (cachedUI != null)
                {
                    ui = cachedUI;
                }
            }
            else
            {
                string uiPath = GetUIPath(uiType);
                GameObject uiPrefab = Resources.Load(uiPath) as GameObject;
                if (uiPrefab != null)
                {
                    ui = Instantiate(uiPrefab).GetComponent<UIWndBase>();
                    ui.gameObject.name = uiPrefab.name;
                }
            }
            if (null == ui)
                return null;

            DontDestroyOnLoad(ui);
            RectTransform rect = ui.gameObject.GetComponent<RectTransform>();
            rect.SetParent(GetTargetCanvas(layerType).gameObject.transform);
            rect.offsetMax = Vector2.zero;
            rect.offsetMin = Vector2.zero;
            rect.localPosition = Vector3.zero;
            rect.localScale = Vector3.one;
            rect.rotation = Quaternion.identity;
            mUiContains.Add(uiType, ui);

            ui.Init();
        }

        mUIWndStack.Add(ui);
        ui.transform.SetAsLastSibling();
        if(ui is IUIParam<T1> uiParam)
            uiParam.Set(param);
        ui.Open();

        if (layerType == eUILayerType.Menu)
            mCurUI = ui;

        return ui as T;
    }

    // 이미 만들어진(한 번이라도 연) 창을 가져온다. 없으면 null — 새로 만들거나 열지는 않는다.
    public T Get<T>(eUIType uiType) where T : UIWndBase
    {
        return mUiContains.TryGetValue(uiType, out var ui) ? ui as T : null;
    }

    public void Close(eUIType eUIType)
    {
        if(mUIWndStack.IsContain(eUIType))
        {
            mUIWndStack.Pop(eUIType);
        }
    }

    string GetUIPath(eUIType uiType)
    {
        var pathInfos = UIPathInfo.m_pathInfoDic;
        if (pathInfos != null && pathInfos.TryGetValue(uiType, out string path))
            return path;

        return null;
    }

    public bool IsPopupOpen(eUIType uiType) => mUiContains.TryGetValue(uiType, out var ui) && ui != null && ui.gameObject.activeInHierarchy;

    // 팝업을 모두 닫는다. except 하나는 열린 채로 둔다. 가구를 들고 있는 동안의 확정·취소 버튼은 배치 모드가 스스로 닫는다.
    public void CloseAllPopups(eUIType except = eUIType.Min)
    {
        foreach (var wnd in mUIWndStack.m_uiStack.ToArray())
        {
            var type = wnd != null ? wnd.GetUIType() : eUIType.Min;
            if (type != except && type != eUIType.PopupPlacementConfirm && GetLayerType(type) == eUILayerType.Popup)
                Close(type);
        }
    }

    // 팝업 레이어 창이 하나라도 열려 있는지 — 로비 카메라 줌처럼 팝업이 떠 있을 때 막아야 하는 입력에서 쓴다.
    public bool HasOpenPopup()
    {
        return HasOpenPopupExcept(eUIType.Min);
    }

    // ignoreType 팝업은 빼고 센다. 가구를 들고 있는 동안 떠 있는 확정/취소 팝업(PopupPlacementConfirm)처럼
    // 월드 조작을 막지 않는 팝업을 무시할 때 쓴다.
    public bool HasOpenPopupExcept(eUIType ignoreType)
    {
        if (mUIWndStack == null)
            return false;

        return mUIWndStack.m_uiStack.Exists(wnd => wnd != null
            && wnd.gameObject.activeInHierarchy
            && wnd.GetUIType() != ignoreType
            && GetLayerType(wnd.GetUIType()) == eUILayerType.Popup);
    }

    public static eUILayerType GetLayerType(eUIType type)
    {
        return (eUILayerType)((int)type >> 16);
    }
}