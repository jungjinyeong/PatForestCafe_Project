using UnityEngine;

// 계산대 — 손님의 음료 주문을 저절로 받는다. 배운 음료 중 재료가 없어 못 파는 메뉴가 있으면 빈 컵을,
// 하나도 팔 수 없으면 느낌표를 띄운다.
public class Intaraction_Counter : PaymentFacility
{
    private const float REFRESH_INTERVAL = 0.5f;

    [Header("Badge")]
    [SerializeField] private Vector3 mBadgeOffset = new Vector3(0f, 1.4f, 0f);

    private WorldBadge mBadge;
    private float mRefreshLeft;

    protected override float ServiceSeconds => Balance.CounterTime;

    protected override void Update()
    {
        base.Update();

        mRefreshLeft -= Time.unscaledDeltaTime;
        if (mRefreshLeft > 0f || GameInstance.Model?.Drink == null)
            return;
        mRefreshLeft = REFRESH_INTERVAL;
        RefreshBadge();
    }

    private void RefreshBadge()
    {
        if (!GameInstance.Model.Drink.HasSoldOut())
        {
            mBadge?.Hide();
            return;
        }

        mBadge ??= WorldBadge.Create(transform, mBadgeOffset);
        if (mBadge == null)
            return;
        mBadge.SetPosition(ToFacingOverlay(mBadgeOffset));
        mBadge.Show(GameIcons.Get("world_cup"), true, GameInstance.Model.Drink.CanMakeAny() ? eBadgeMark.None : eBadgeMark.Bang);
    }
}
