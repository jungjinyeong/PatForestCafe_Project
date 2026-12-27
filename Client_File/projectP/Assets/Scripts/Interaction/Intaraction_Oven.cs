using UniRx;
using UnityEngine;

// 오븐 — 굽는 동안 막대를, 비어 있으면 물음표를, 가공품이 모자라거나 창고가 가득 차면 노란 말풍선을 띄운다.
public class Intaraction_Oven : MonoBehaviour, IPlacedBehaviour
{
    [Header("Gauge")]
    [SerializeField] private Vector3 mGaugeOffset = new Vector3(0f, -0.2f, 0f);
    [SerializeField] private Vector2 mGaugeSize = new Vector2(1.5f, 0.1875f);

    [Header("Badge")]
    [SerializeField] private Vector3 mBadgeOffset = new Vector3(0f, 2.1f, 0f);

    private WorldGaugeBar mGauge;
    private WorldBadge mBadge;

    public OvenData Data { get; private set; }

    private void Update()
    {
        if (Data == null || GameInstance.Model?.Oven == null)
            return;

        mGauge ??= new WorldGaugeBar(transform, mGaugeOffset, mGaugeSize, WorldGaugeBar.YELLOW);
        mGauge.SetVisible(Data.IsBaking);
        if (Data.IsBaking)
            mGauge.SetRatio(Data.Ratio);
        RefreshBadge();
    }

    public void OnPlaced(int placementId) => Data = GameInstance.Model.Oven.Attach(placementId);

    public void OnRemoved(int placementId)
    {
        Data = null;
        GameInstance.Model.Oven.Detach(placementId);
    }

    private void RefreshBadge()
    {
        switch (Data.State.Value)
        {
            case eOvenState.Empty:
                Show(GameIcons.Get("world_question"), false, eBadgeMark.None);
                break;
            case eOvenState.LackProcessed:
                Show(GameInstance.Model.Storage.GetIcon(Data.Bread?.ProcessedTid ?? 0), true, eBadgeMark.Bang);
                break;
            case eOvenState.WaitStorage:
                Show(GameIcons.Get("world_box"), true, eBadgeMark.Bang);
                break;
            default:
                mBadge?.Hide();
                break;
        }
    }

    private void Show(Sprite icon, bool isYellow, eBadgeMark mark)
    {
        mBadge ??= WorldBadge.Create(transform, mBadgeOffset);
        mBadge?.Show(icon, isYellow, mark);
    }
}
