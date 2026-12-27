using System;
using System.Linq;
using UniRx;
using UnityEngine;

// 배달 둘기의 월드 연출. 요청이 오면 우편함에 편지를 떨어뜨리고, 수락하면 픽업대에 와서 기다리고, 보내면 상자를 물고 나갔다가 돌아온다.
// 요청·보상은 DeliveryModel이 바로 처리하고 여기서는 지금 보이는 층에 그리기만 한다. 다른 화면이 덮고 있으면 건너뛴다. UIRootLobby가 런타임에 붙인다.
public class DeliveryDoveView : MonoBehaviour
{
    // 월드 말풍선(40)보다 뒤, 가구와 손님보다 앞.
    private const int SORTING_FLY = 34;
    // 픽업대에 앉아 있을 때는 픽업대(1) 위, 놓인 컵(2) 뒤에 선다.
    private const int SORTING_PERCH = 1;

    // 1초에 나는 거리와, 가까워도 멀어도 지키는 시간.
    private const float FLY_SPEED = 7f;
    private const float FLY_SECONDS_MIN = 0.7f;
    private const float FLY_SECONDS_MAX = 1.4f;
    private const float FLY_HEIGHT = 0.8f;
    // 창가에서 작은 그림으로 보이는 시간과 거리.
    private const float FAR_SECONDS = 0.25f;
    private const float FAR_DISTANCE = 0.6f;
    // 창문이 없는 층에서 드나드는 자리: 화면 위 끝보다 더 위, 옆으로 비스듬히.
    private const float GATE_ABOVE = 1f;
    private const float GATE_SIDE = 4f;

    private const float DROP_SECONDS = 0.35f;
    private const float SHAKE_SECONDS = 0.35f;
    private const float GREET_SECONDS = 0.7f;
    private const float BUBBLE_DELAY = 0.2f;

    // 배달 중에 창밖을 지나가는 때와 시간.
    private const float PASS_DELAY = 1.7f;
    private const float PASS_BACK_DELAY = 2f;
    private const float PASS_SECONDS = 1.6f;
    private const float PASS_SWAY = 3f;
    // 창틀을 뺀 유리 자리(칸).
    private const float WINDOW_SIDE = 4f;
    private const float WINDOW_TOP = 4f;
    private const float WINDOW_BOTTOM = 9f;

    private static readonly Vector3 SIGN_OFFSET = new Vector3(0f, 0.9f, 0f);
    private static readonly Vector2[] FEATHERS = { new Vector2(6f, -6f), new Vector2(-10f, 4f) };

    private readonly SerialDisposable mMailPlay = new SerialDisposable();
    private readonly SerialDisposable mWaiterPlay = new SerialDisposable();
    private Camera mCamera;
    private GameObject mRoot;
    private DoveStage mStage;
    private DoveFigure mMailDove;
    private DoveFigure mWaiter;
    private DoveFigure mPasser;
    private DoveSpeaker mSpeaker;
    private SpriteMask mWindowMask;
    private WorldBadge mSign;
    // 픽업대에 앉아 기다리는 중.
    private bool mIsWaiting;
    // 커피머신에서 보냈지만 아직 날아가는 모습을 보여 주지 않았다. 창을 닫으면 보여 준다.
    private bool mHasDeparture;

    private static DeliveryModel Delivery => GameInstance.Model.Delivery;
    private static int ViewingFloor => GameInstance.Model.Floor.ViewingFloor.Value;

    public void Init(Camera worldCamera)
    {
        mCamera = worldCamera;
        mRoot = new GameObject("DeliveryDoves");
        mStage = DoveStage.CreateWorld(mRoot.transform, SORTING_FLY);
        mMailDove = mStage.CreateFigure();
        mWaiter = mStage.CreateFigure();
        mSpeaker = mWaiter.Body.gameObject.AddComponent<DoveSpeaker>();
        mSpeaker.Init(mWaiter.Body.Renderer);
        CreatePasser();
        mMailPlay.AddTo(this);
        mWaiterPlay.AddTo(this);

        Delivery.OrderArrived.Subscribe(_ => OnOrderArrived()).AddTo(this);
        Delivery.OrderAccepted.Subscribe(_ => OnOrderAccepted()).AddTo(this);
        Delivery.OrderSent.Subscribe(_ => mHasDeparture = true).AddTo(this);
        Delivery.ReviewArrived.Subscribe(_ => OnReviewArrived()).AddTo(this);
        GameInstance.Model.Floor.ViewingFloor.Subscribe(_ => OnFloorChanged()).AddTo(this);
    }

    private void OnDestroy()
    {
        if (mRoot != null)
            Destroy(mRoot);
    }

    private void Update()
    {
        if (mRoot == null)
            return;
        if (mHasDeparture && CanPlay())
            PlayDeparture();
        if (!mIsWaiting)
            return;

        // 픽업대를 옮기면 따라간다.
        var table = GetTable();
        if (table != null)
            mWaiter.Sit(table.DovePerch, Time.unscaledTime, true, eDoveMood.Idle);
        else
            mWaiter.Hide();
    }

    // 창밖으로 지나가는 작은 둘기. 유리 자리에서만 보이게 가린다.
    private void CreatePasser()
    {
        mPasser = mStage.CreateFigure();
        mPasser.SetVisibleInsideMask();

        var mask = new GameObject("WindowMask");
        mask.transform.SetParent(mRoot.transform, false);
        mWindowMask = mask.AddComponent<SpriteMask>();
        mWindowMask.sprite = WorldGaugeBar.GetSolidSprite();
        mask.SetActive(false);
    }

    private bool CanPlay() => isActiveAndEnabled && !GameInstance.UI.HasOpenPopup() && !GameInstance.Model.Placement.IsEditMode.Value;

    private static Intaraction_PickupTable GetTable() => Intaraction_PickupTable.GetOnFloor(ViewingFloor);

    private void OnFloorChanged()
    {
        mMailPlay.Disposable = null;
        RefreshWaiter();
    }

    #region 요청 도착

    // 편지를 떨어뜨릴 때까지 우편함의 편지 표시를 미룬다. 요청은 이미 와 있어 우편함을 바로 눌러도 된다.
    private void OnOrderArrived()
    {
        mMailPlay.Disposable = null;
        var mailbox = Intaraction_Mailbox.GetOnFloor(ViewingFloor);
        if (mailbox == null || !CanPlay())
            return;

        mailbox.HoldArrival();
        Vector2 perch = mailbox.DovePerch;
        var letter = mStage.CreatePart("Letter");
        Vector2 letterStart = perch + new Vector2(10f, 8f) * WorldMotion.DOT;
        Vector2 letterEnd = mailbox.LetterSlot;

        mMailPlay.Disposable = Observable.Concat(
                Enter(mMailDove, perch, eDoveCargo.Letter),
                RxTween.Run(DROP_SECONDS, progress =>
                {
                    mMailDove.Sit(perch, 0f, false, eDoveMood.Nod);
                    letter.Show("dove_letter", Vector2.Lerp(letterStart, letterEnd, progress));
                }),
                RxTween.Do(letter.Hide),
                RxTween.Run(SHAKE_SECONDS, progress =>
                {
                    mMailDove.Sit(perch, progress * SHAKE_SECONDS, false, eDoveMood.Hop);
                    mailbox.Shake(progress);
                }),
                RxTween.Do(mailbox.ReleaseArrival),
                Exit(mMailDove, perch, eDoveCargo.None))
            .Finally(() =>
            {
                if (letter != null)
                    Destroy(letter.gameObject);
                if (mailbox != null)
                    mailbox.ReleaseArrival();
                HideFigure(mMailDove);
            })
            .Subscribe();
    }

    #endregion

    #region 픽업대에서 기다리기, 배달

    // 지금 상태에 맞는 모습을 연출 없이 바로 보여 준다: 배달 나감 → 팻말, 수락한 요청이 있음 → 앉아서 기다림.
    private void RefreshWaiter()
    {
        StopWaiter();
        var table = GetTable();
        if (table == null)
            return;

        if (Delivery.DeliveringCount > 0 && !mHasDeparture)
            ShowSign(table);
        else if (mHasDeparture || Delivery.AcceptedOrders.Any())
            SetWaiting();
    }

    private void StopWaiter()
    {
        mWaiterPlay.Disposable = null;
        mIsWaiting = false;
        HideFigure(mWaiter);
        HideFigure(mPasser);
        if (mWindowMask != null)
            mWindowMask.gameObject.SetActive(false);
        if (mSign != null)
            mSign.Hide();
    }

    private void SetWaiting()
    {
        SetPerched(true);
        mIsWaiting = true;
    }

    private void SetPerched(bool isPerched) => mWaiter.Body.Renderer.sortingOrder = isPerched ? SORTING_PERCH : SORTING_FLY + 1;

    private void ShowSign(Intaraction_PickupTable table)
    {
        if (mSign == null || mSign.transform.parent != table.transform)
        {
            if (mSign != null)
                Destroy(mSign.gameObject);
            mSign = WorldBadge.Create(table.transform, SIGN_OFFSET);
        }
        if (mSign != null)
            mSign.Show(GameIcons.Get("icon_dove"), text: Localize.Get("Delivery_Out"));
    }

    private void OnOrderAccepted()
    {
        // 배달을 나가 있는 동안 수락한 요청은 돌아온 뒤에 기다린다.
        if (Delivery.DeliveringCount > 0)
            return;

        var table = GetTable();
        // 이미 와 있거나 오고 있으면 다시 날아오지 않고 인사만 한다.
        bool isHere = mIsWaiting || Delivery.AcceptedOrders.Count() > 1;
        if (table == null || !CanPlay())
        {
            RefreshWaiter();
            return;
        }

        StopWaiter();
        SetPerched(isHere);
        Vector2 perch = table.DovePerch;
        var enter = isHere ? Observable.ReturnUnit() : Enter(mWaiter, perch, eDoveCargo.None);
        mWaiterPlay.Disposable = Observable.Concat(
                enter,
                RxTween.Do(() => SetPerched(true)),
                mWaiter.SitFor(perch, BUBBLE_DELAY, true, eDoveMood.Hop),
                RxTween.Do(() => WorldBubbleRequest.Send(mSpeaker, Localize.Get("Delivery_Wait"))),
                mWaiter.SitFor(perch, GREET_SECONDS, true, eDoveMood.Hop),
                RxTween.Do(SetWaiting))
            .Subscribe();
    }

    private void PlayDeparture()
    {
        mHasDeparture = false;
        var table = GetTable();
        if (table == null || Delivery.DeliveringCount == 0)
        {
            RefreshWaiter();
            return;
        }

        StopWaiter();
        SetPerched(false);
        Vector2 perch = table.DovePerch;
        mWaiterPlay.Disposable = Observable.Concat(
                Exit(mWaiter, perch, eDoveCargo.Box),
                RxTween.Do(() =>
                {
                    mWaiter.Hide();
                    if (table != null)
                        ShowSign(table);
                }),
                RxTween.Wait(PASS_DELAY),
                PassWindow(perch, eDoveCargo.Box, false),
                RxTween.Wait(PASS_BACK_DELAY),
                PassWindow(perch, eDoveCargo.None, true))
            .Subscribe();
    }

    private void OnReviewArrived()
    {
        if (Delivery.DeliveringCount > 0)
            return;

        mHasDeparture = false;
        var table = GetTable();
        if (table == null || !Delivery.AcceptedOrders.Any() || !CanPlay())
        {
            RefreshWaiter();
            return;
        }

        StopWaiter();
        SetPerched(false);
        mWaiterPlay.Disposable = Observable.Concat(Enter(mWaiter, table.DovePerch, eDoveCargo.None), RxTween.Do(SetWaiting)).Subscribe();
    }

    private IObservable<Unit> PassWindow(Vector2 near, eDoveCargo cargo, bool isLeft) => Observable.Defer(() =>
    {
        if (!TryFindWindow(near, out var bounds))
            return Observable.ReturnUnit();

        var glass = Rect.MinMaxRect(bounds.min.x + WINDOW_SIDE * WorldMotion.DOT, bounds.min.y + WINDOW_BOTTOM * WorldMotion.DOT,
            bounds.max.x - WINDOW_SIDE * WorldMotion.DOT, bounds.max.y - WINDOW_TOP * WorldMotion.DOT);
        mWindowMask.transform.position = glass.center;
        mWindowMask.transform.localScale = new Vector3(glass.width, glass.height, 1f);
        mWindowMask.gameObject.SetActive(true);

        // 유리 밖에서 시작해 반대쪽 밖으로 나간다.
        const float OUTSIDE = 10f * WorldMotion.DOT;
        float from = isLeft ? glass.xMax + OUTSIDE : glass.xMin - OUTSIDE;
        float to = isLeft ? glass.xMin - OUTSIDE : glass.xMax + OUTSIDE;
        float height = Mathf.Lerp(glass.yMin, glass.yMax, 0.65f);
        return RxTween.Run(PASS_SECONDS, progress =>
            {
                var position = new Vector2(Mathf.Lerp(from, to, progress), height + Mathf.Sin(progress * 7f) * PASS_SWAY * WorldMotion.DOT);
                mPasser.Fly(position, progress * PASS_SECONDS, isLeft, cargo, true);
            })
            .Finally(() =>
            {
                HideFigure(mPasser);
                if (mWindowMask != null)
                    mWindowMask.gameObject.SetActive(false);
            });
    });

    #endregion

    #region 드나들기

    // 가장 가까운 창문(없으면 화면 위)에서 날아와 foot에 내려앉는다.
    private IObservable<Unit> Enter(DoveFigure dove, Vector2 foot, eDoveCargo cargo) => Observable.Defer(() =>
    {
        var to = dove.CenterOn(foot);
        var gate = GetGate(foot, out bool isWindow);
        if (!isWindow)
            return dove.FlyAlong(DoveFigure.CreateArc(gate, to, 0f), GetSeconds(gate, to), cargo, DoveFigure.EaseOut);

        var near = Vector2.MoveTowards(gate, to, FAR_DISTANCE);
        return Observable.Concat(
            dove.FlyAlong(new[] { gate, near }, FAR_SECONDS, cargo, null, true),
            dove.FlyAlong(DoveFigure.CreateArc(near, to, FLY_HEIGHT), GetSeconds(near, to), cargo, DoveFigure.EaseOut));
    });

    private IObservable<Unit> Exit(DoveFigure dove, Vector2 foot, eDoveCargo cargo) => Observable.Defer(() =>
    {
        var from = dove.CenterOn(foot);
        mStage.DropFeathers(from, FEATHERS);
        var gate = GetGate(foot, out bool isWindow);
        if (!isWindow)
            return dove.FlyAlong(DoveFigure.CreateArc(from, gate, 0f), GetSeconds(from, gate), cargo, DoveFigure.EaseIn);

        var near = Vector2.MoveTowards(gate, from, FAR_DISTANCE);
        return Observable.Concat(
            dove.FlyAlong(DoveFigure.CreateArc(from, near, FLY_HEIGHT), GetSeconds(from, near), cargo, DoveFigure.EaseIn),
            dove.FlyAlong(new[] { near, gate }, FAR_SECONDS, cargo, null, true));
    });

    private static float GetSeconds(Vector2 from, Vector2 to) => Mathf.Clamp(Vector2.Distance(from, to) / FLY_SPEED, FLY_SECONDS_MIN, FLY_SECONDS_MAX);

    private Vector2 GetGate(Vector2 near, out bool isWindow)
    {
        isWindow = TryFindWindow(near, out var bounds);
        if (isWindow)
            return bounds.center;

        // 화면 가운데 쪽에서 비스듬히 드나든다.
        float top = mCamera.ViewportToWorldPoint(new Vector3(0.5f, 1f, 0f)).y;
        float side = near.x <= mCamera.transform.position.x ? GATE_SIDE : -GATE_SIDE;
        return new Vector2(near.x + side, top + GATE_ABOVE);
    }

    // 지금 화면에 보이는 창문 가구 중 가장 가까운 것. 창문은 표에 따로 구분이 없는 장식이라 프리팹·그림 이름으로 찾는다.
    private bool TryFindWindow(Vector2 near, out Bounds bounds)
    {
        bounds = default;
        float best = float.MaxValue;
        foreach (var placeable in PlaceableObject.GetAllPlaced())
        {
            if (!IsWindow(placeable) || GameInstance.Model.Placement.GetFloorOf(placeable.PlacementId) != ViewingFloor)
                continue;

            var picture = placeable.PictureBounds;
            Vector2 viewport = mCamera.WorldToViewportPoint(picture.center);
            float distance = Vector2.Distance(near, picture.center);
            if (distance >= best || viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f)
                continue;
            best = distance;
            bounds = picture;
        }
        return best < float.MaxValue;
    }

    private static bool IsWindow(PlaceableObject placeable) =>
        placeable.name.Contains("window") || (placeable.Picture != null && placeable.Picture.sprite != null && placeable.Picture.sprite.name.Contains("window"));

    // 게임을 끄는 중에는 그림이 먼저 없어질 수 있다.
    private static void HideFigure(DoveFigure dove)
    {
        if (dove?.Body != null)
            dove.Hide();
    }

    #endregion
}
