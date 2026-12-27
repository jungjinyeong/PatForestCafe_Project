using UniRx;
using UnityEngine;

// 밭·목장·조리실에서 일하는 직원의 모습. 맡은 자리 옆에 서 있고, 누르면 하는 일을 말풍선으로 말한다.
// 맡은 칸이 모두 창고가 가득 차 쉬면 졸음 표시를 띄운다.
public class CharStaff : CharBase, IWorldTarget
{
    private const float REFRESH_INTERVAL = 0.5f;

    [SerializeField] private Vector3 mBadgeOffset = new Vector3(0f, 1.1f, 0f);
    [SerializeField] private float mWalkSpeed = 1.2f;

    private StaffData mStaff;
    private WorldBadge mBadge;
    private float mRefreshLeft;
    private string mAnimName;

    public Transform TargetTransform => this != null ? transform : null;
    public Bounds TargetBounds => mSpriteRenderer != null ? mSpriteRenderer.bounds : new Bounds(transform.position, Vector3.one);

    private void Update()
    {
        mRefreshLeft -= Time.unscaledDeltaTime;
        if (mStaff == null || mRefreshLeft > 0f)
            return;
        mRefreshLeft = REFRESH_INTERVAL;

        if (IsResting())
        {
            mBadge ??= WorldBadge.Create(transform, mBadgeOffset);
            mBadge?.Show(GameIcons.Get("world_sleep"));
        }
        else
        {
            mBadge?.Hide();
        }
    }

    public void SetStaff(StaffData staff)
    {
        mStaff = staff;
        mRefreshLeft = 0f;
    }

    // 그 자리로 걸어간다. 도착해 있으면 서 있는다. 걷기는 연출일 뿐 수확은 기다리지 않는다.
    public void WalkTo(Vector3 position)
    {
        var next = Vector3.MoveTowards(transform.position, position, mWalkSpeed * Time.deltaTime);
        bool isWalking = next != transform.position;
        if (isWalking && mSpriteRenderer != null && Mathf.Abs(next.x - transform.position.x) > 0.0001f)
            mSpriteRenderer.flipX = next.x < transform.position.x;
        transform.position = next;
        Play(isWalking ? CharAnimName.WALK : CharAnimName.IDLE);
    }

    public string TargetName => mStaff != null ? mStaff.Name : string.Empty;
    public SpriteRenderer TargetRenderer => mSpriteRenderer;
    public bool HasClaim => false;
    public void SetPressed(bool isPressed) { }
    public bool HandleTap() => false;
    public bool BuildCard(WorldCardContent card) => false;

    public string GetBubbleText()
    {
        if (mStaff == null)
            return null;

        var storage = GameInstance.Model.Storage;
        var post = mStaff.Post.Value;
        if (IsResting())
        {
            var paused = GetPausedSlot();
            return paused != null ? Localize.Format("Staff_BubbleFull", storage.GetName(paused.ItemTid.Value)) : Localize.Get("Staff_BubbleRest");
        }

        var facility = StaffModel.IsKitchen(post) ? GameInstance.Model.Kitchen.GetByPost(post) : null;
        if (facility != null && facility.State.Value == eKitchenState.LackRaw)
            return Localize.Format("Staff_BubbleLack", storage.GetName(facility.LackTid));
        return Localize.Format("Staff_BubbleWork", StaffModel.GetPostName(post));
    }

    // 맡은 일이 모두 멈췄으면(창고 가득, 재료 부족) 다른 곳으로 보낼 수 있게 직원 패널로 가는 버튼을 붙인다.
    public WorldCardButton GetBubbleButton()
    {
        if (mStaff == null || StaffModel.GetStopReason(mStaff.Post.Value) == null)
            return null;
        var staff = mStaff;
        return new WorldCardButton { Text = Localize.Get("Staff_BtnShow"), OnClick = () => LobbyNavigator.OpenStaff(staff) };
    }

    // 맡은 밭·목장 칸이 모두 가득 차 쉬고 있거나, 맡은 가공 시설이 목표 재고에 닿았는지.
    private bool IsResting()
    {
        var post = mStaff.Post.Value;
        if (StaffModel.IsKitchen(post))
            return GameInstance.Model.Kitchen.GetByPost(post)?.State.Value == eKitchenState.TargetReached;

        bool hasPaused = false;
        foreach (var slot in GameInstance.Model.Farm.GetSlotsByPost(post))
        {
            if (slot.State.Value == eFarmSlotState.Growing || slot.State.Value == eFarmSlotState.Ready)
                return false;
            hasPaused |= slot.State.Value == eFarmSlotState.Paused;
        }
        return hasPaused;
    }

    private void Play(string animName)
    {
        if (mAnimName == animName || mAnimator2D == null)
            return;
        mAnimName = animName;
        mAnimator2D.PlayAnimation(animName);
    }

    private FarmSlotData GetPausedSlot()
    {
        foreach (var slot in GameInstance.Model.Farm.GetSlotsByPost(mStaff.Post.Value))
        {
            if (slot.State.Value == eFarmSlotState.Paused)
                return slot;
        }
        return null;
    }
}
