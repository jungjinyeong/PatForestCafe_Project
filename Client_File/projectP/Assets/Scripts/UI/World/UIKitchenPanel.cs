using System.Collections.Generic;
using CTable;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 조리실 가공 시설을 누르면 창 대신 시설 둘레에 뜨는 조작판. 열 때 자리를 잡고, 그 뒤에는 화면을 움직이거나 줌해도 따라가지 않는다.
// 위에는 지금 하는 일과 가공품 칸, 아래에는 재료·목표·담당 직원·한 번 더 받기가 붙는다. 아직 열지 않은 시설은 UIWorldCard를 쓴다.
public class UIKitchenPanel : MonoBehaviour
{
    private const float REFRESH_SECONDS = 0.2f;
    // 그림 위 끝과 가공품 칸, 그림 아래 끝과 나무판 사이 간격. 아래쪽은 진행 막대를 가리지 않을 만큼 띄운다.
    private const float TOP_GAP = 2f;
    private const float BOTTOM_GAP = 14f;
    private const float EDGE_GAP = 4f;

    [Header("Top")]
    [SerializeField] private RectTransform mTop;
    [SerializeField] private TextMeshProUGUI mTextStatus;
    [SerializeField] private UIKitchenProductTile mTileTemplate;

    [Header("Plank")]
    [SerializeField] private RectTransform mPlank;
    [Tooltip("원재료 칸. 가공품 하나에 드는 원재료는 두 가지까지다.")]
    [SerializeField] private GameObject[] mRawRoots;
    [SerializeField] private UIPixelIcon[] mRawIcons;
    [SerializeField] private TextMeshProUGUI[] mTextRaws;
    [SerializeField] private TextMeshProUGUI mTextProduct;
    [SerializeField] private TextMeshProUGUI mTextTarget;
    [SerializeField] private UIGauge mTargetGauge;
    [SerializeField] private UIButtonEx mBtnDecrease;
    [SerializeField] private UIButtonEx mBtnIncrease;

    [Header("Worker")]
    [SerializeField] private UIButtonEx mBtnWorker;
    [SerializeField] private UIPixelIcon mWorkerIcon;
    [SerializeField] private UIActionButton mBtnAction;
    [Tooltip("누를 것이 없을 때 버튼 자리에 보이는 안내.")]
    [SerializeField] private TextMeshProUGUI mTextInfo;

    private UITemplateList<UIKitchenProductTile> mTiles;
    private List<ProcessRow> mProducts;
    private RectTransform mArea;
    private Camera mCamera;
    private FurnitureTarget mTarget;
    private Intaraction_KitchenFacility mFacility;
    // 열 때 잡은 자리(mArea 기준): 가운데 x, 위쪽 칸의 아래 끝, 나무판의 위 끝.
    private float mAnchorX;
    private float mTopBottom;
    private float mPlankTop;
    // 열릴 때 아래에서 올라오는 동안 제자리에서 벗어난 높이.
    private readonly SerialDisposable mRising = new SerialDisposable();
    private float mOffsetY;

    public bool IsOpen => gameObject.activeSelf;

    // area: 조작판이 넘지 않아야 하는 게임 화면 영역.
    public void Init(RectTransform area, Camera worldCamera)
    {
        mArea = area;
        mCamera = worldCamera;
        mTiles = new UITemplateList<UIKitchenProductTile>(mTileTemplate);

        mBtnDecrease.OnSubscribeOnClick(() => ChangeTarget(-Balance.TargetStep)).AddTo(this);
        mBtnIncrease.OnSubscribeOnClick(() => ChangeTarget(Balance.TargetStep)).AddTo(this);
        mBtnWorker.OnSubscribeOnClick(OpenStaff).AddTo(this);
        this.RepeatWhileActive(REFRESH_SECONDS, Refresh);
        mRising.AddTo(this);
        Close();
    }

    // 열려 있는 가공 시설이 아니면 false(카드로 보여 준다).
    public bool Open(FurnitureTarget target)
    {
        var facility = target.Placeable != null ? target.Placeable.GetComponent<Intaraction_KitchenFacility>() : null;
        if (facility == null || facility.Data == null || !facility.Data.IsUnlocked.Value)
            return false;

        bool isSame = IsOpen && mFacility == facility;
        if (!isSame)
        {
            Close();
            mTarget = target;
            mFacility = facility;
            mFacility.IsPanelOpen = true;
            mProducts = KitchenModel.GetProducts(facility.Data.Tid);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            GameInstance.Sound.PlayUI(eUISound.Open);
            mRising.Disposable = UIMotion.RiseCard(offset => mOffsetY = offset).Subscribe();
        }
        // 이미 열린 시설을 다시 누르면 지금 시설이 보이는 자리로 옮겨 온다.
        Anchor();
        Draw();
        return true;
    }

    public void Close()
    {
        if (mFacility != null)
            mFacility.IsPanelOpen = false;
        mTarget = null;
        mFacility = null;
        gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (IsTargetAlive)
            Place();
        else
            Close();
    }

    // 시설이 치워지거나 층이 꺼지면 조작판도 닫힌다.
    private bool IsTargetAlive => mFacility != null && mFacility.Data != null && mFacility.gameObject.activeInHierarchy;

    private void Refresh()
    {
        if (IsTargetAlive)
            Draw();
        else
            Close();
    }

    private void Draw()
    {
        var data = mFacility.Data;
        mTextStatus.SetTextEx(GetStatus(data));
        mTextStatus.color = data.State.Value == eKitchenState.NoStaff || IsLacking(data) ? UIColors.WARN : UIColors.GOOD;
        mTiles.Show(mProducts, (tile, process) => tile.Set(data, process, () => ChangeProduct(process)));

        DrawRecipe(data);
        DrawTarget(data);
        DrawWorker(data);
        Place();
    }

    private string GetStatus(KitchenFacilityData data)
    {
        var storage = GameInstance.Model.Storage;
        if (data.State.Value == eKitchenState.NoStaff)
            return Localize.Get("Card_NoStaff");
        if (data.IsWorking)
        {
            string step = mFacility.StepName;
            return step != null ? Localize.Format("Kitchen_Step", step, TextFormat.Seconds(data.SecondsLeft))
                : Localize.Format("Card_KitchenWorking", storage.GetName(data.BatchTid), TextFormat.Seconds(data.SecondsLeft));
        }
        return IsLacking(data) ? Localize.Format("Card_KitchenLack", storage.GetName(data.LackTid)) : Localize.Get("Card_KitchenTarget");
    }

    private static bool IsLacking(KitchenFacilityData data) =>
        !data.IsWorking && data.State.Value == eKitchenState.LackRaw && data.LackTid != 0;

    private void DrawRecipe(KitchenFacilityData data)
    {
        var storage = GameInstance.Model.Storage;
        var process = GameInstance.Table.Get<ProcessRow>(data.ProductTid.Value);
        for (int i = 0; i < mRawRoots.Length; i++)
        {
            bool isUsed = process != null && i < process.RawTids.Count;
            mRawRoots[i].SetActive(isUsed);
            if (!isUsed)
                continue;

            int rawTid = process.RawTids[i];
            mRawIcons[i].Set(storage.GetIcon(rawTid));
            mTextRaws[i].SetTextEx(storage.GetCount(rawTid).ToString());
            mTextRaws[i].color = KitchenModel.IsRawShort(process, i) ? UIColors.WARN : UIColors.TEXT;
        }
        mTextProduct.SetTextEx(Localize.Format("Kitchen_Makes", storage.GetName(data.ProductTid.Value)));
    }

    private void DrawTarget(KitchenFacilityData data)
    {
        int target = data.TargetStock.Value;
        mTextTarget.SetTextEx(Localize.Format("Common_Count", target));
        mTargetGauge.SetRatio(target > 0 ? GameInstance.Model.Storage.GetCount(data.ProductTid.Value) / (float)target : 1f);
    }

    // 지금 할 일 하나만 버튼으로 보여 준다: 직원 배정 → 한 번 더 받기 → 모자란 재료 구하러 가기. 없으면 안내 글이 나온다.
    private void DrawWorker(KitchenFacilityData data)
    {
        var worker = GameInstance.Model.Staff.GetWorker(data.Post);
        mWorkerIcon.Set(worker != null ? worker.Portrait : GameIcons.Get("world_staff"));

        bool hasAction = true;
        if (worker == null)
        {
            mBtnAction.Set(Localize.Get("Card_BtnStaff"), OpenStaff);
        }
        else if (data.IsBonusPending.Value)
        {
            mBtnAction.Set(Localize.Format("Kitchen_Bonus", TextFormat.Gain(data.LastYield)), ClaimBonus);
        }
        else if (IsLacking(data))
        {
            int lackTid = data.LackTid;
            var place = GameInstance.Table.Get<IngredientRow>(lackTid)?.Place ?? eIngredientPlace.Farm;
            mBtnAction.Set(Localize.Format("Card_BtnGoPlace", FarmModel.GetPlaceName(place)), () => LobbyNavigator.GoSource(lackTid));
        }
        else
        {
            hasAction = false;
        }

        mBtnAction.gameObject.SetActive(hasAction);
        mTextInfo.gameObject.SetActive(!hasAction);
        float wait = (float)(data.BonusReadyAt - GameInstance.Time.PlayTime);
        mTextInfo.SetTextEx(wait > 0f ? Localize.Format("Kitchen_BonusWait", TextFormat.Seconds(wait)) : Localize.Get("Kitchen_BonusInfo"));
    }

    private void ChangeProduct(ProcessRow process)
    {
        var data = mFacility.Data;
        if (data.ProductTid.Value == process.Tid)
            return;

        GameInstance.Model.Kitchen.SetProduct(data, process.Tid);
        var storage = GameInstance.Model.Storage;
        string name = storage.GetName(process.Tid);
        int lackTid = KitchenModel.GetLackRaw(process);
        if (lackTid != 0)
            GameInstance.Model.Alert.ShowToast(Localize.Format("Kitchen_ChangeLack", storage.GetName(lackTid)));
        else if (data.IsWorking && data.BatchTid != process.Tid)
            GameInstance.Model.Alert.ShowToast(Localize.Format("Kitchen_ChangeNext", name));
        else
            GameInstance.Model.Alert.ShowToast(Localize.Format("Kitchen_ChangeNow", name));
        Draw();
    }

    private void ChangeTarget(int amount)
    {
        var data = mFacility.Data;
        GameInstance.Model.Kitchen.SetTarget(data, data.TargetStock.Value + amount);
        Draw();
    }

    private void ClaimBonus()
    {
        mTarget.ClaimBonus();
        Draw();
    }

    private void OpenStaff() => LobbyNavigator.OpenStaff(mFacility.Data.Post);

    // 지금 화면에서 시설이 보이는 자리를 기억한다.
    private void Anchor()
    {
        var bounds = mTarget.TargetBounds;
        Vector2 min = ToArea(bounds.min);
        Vector2 max = ToArea(bounds.max);
        mAnchorX = (min.x + max.x) * 0.5f;
        mTopBottom = max.y + TOP_GAP;
        mPlankTop = min.y - BOTTOM_GAP;
    }

    private void Place()
    {
        PlaceAt(mTop, mAnchorX, mTopBottom);
        PlaceAt(mPlank, mAnchorX, mPlankTop - mPlank.rect.height);
    }

    // bottom: 아래 끝의 높이. 게임 화면 밖으로 나가지 않게 한다.
    private void PlaceAt(RectTransform rect, float centerX, float bottom)
    {
        Vector2 size = rect.rect.size;
        Rect area = mArea.rect;
        float x = Mathf.Clamp(centerX - size.x * 0.5f, area.xMin + EDGE_GAP, area.xMax - EDGE_GAP - size.x);
        float y = Mathf.Clamp(bottom, area.yMin + EDGE_GAP, area.yMax - EDGE_GAP - size.y);
        rect.localPosition = new Vector3(Mathf.Round(x + size.x * rect.pivot.x), Mathf.Round(y + size.y * rect.pivot.y) + mOffsetY, 0f);
    }

    private Vector2 ToArea(Vector3 worldPosition)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(mArea, mCamera.WorldToScreenPoint(worldPosition), null, out var local);
        return local;
    }
}
