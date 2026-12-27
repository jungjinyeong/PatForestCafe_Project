using System.Collections.Generic;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 배달 리뷰가 도착했을 때 오른쪽 위에 뜨는 알림(제목, 별과 평점, 한 줄 리뷰). 둘기가 편지를 물고 날아와 리뷰 종이를 펼치고,
// 별이 하나씩 켜진 뒤 한 줄 리뷰가 나온다. 여러 장이 오면 둘기는 그대로 앉아 있고 종이만 차례로 펼친다. 누르면 바로 다음으로 넘어간다.
public class UIReviewNotice : MonoBehaviour
{
    private const float FLY_SECONDS = 1.1f;
    private const float LEAVE_SECONDS = 0.8f;
    private const float UNROLL_SECONDS = 0.2f;
    private const int UNROLL_STEPS = 4;
    private const float STAR_SECONDS = 0.25f;
    private const float REASON_DELAY = 0.15f;
    private const int HAPPY_STARS = 3;
    private const int SAD_STARS = 1;
    private const float HAPPY_SECONDS = 1.3f;

    // 둘기 발끝: 종이 왼쪽 아래 모서리에서 벗어난 만큼.
    private static readonly Vector2 PERCH_OFFSET = new Vector2(-16f, 2f);
    private static readonly Vector2 COME_FROM = new Vector2(-230f, 110f);
    private static readonly Vector2 LEAVE_TO = new Vector2(-150f, 130f);
    private const float FLY_HEIGHT = -20f;
    // 발끝에서 하트와 땀방울까지.
    private static readonly Vector2 HEART_OFFSET = new Vector2(0f, 28f);
    private static readonly Vector2 DROP_OFFSET = new Vector2(-14f, 18f);
    private const float DROP_FALL = 4f;

    [SerializeField] private GameObject mRoot;
    [SerializeField] private UIButtonEx mBtnClose;
    [Tooltip("별 1~3개. 받은 만큼만 켜진 그림이 된다.")]
    [SerializeField] private GameObject[] mStarsOn;
    [SerializeField] private TextMeshProUGUI mTextScore;
    [SerializeField] private TextMeshProUGUI mTextReason;
    [SerializeField] private TextMeshProUGUI mTextGold;

    private readonly Queue<DeliveryReviewData> mQueue = new Queue<DeliveryReviewData>();
    private readonly SerialDisposable mPaper = new SerialDisposable();
    private readonly SerialDisposable mDovePlay = new SerialDisposable();
    private RectTransform mPaperRect;
    private Vector2 mPaperSize;
    private DoveStage mStage;
    private DoveFigure mDove;
    private DovePart mDrop;
    // 둘기가 날아오기 시작해 마지막 종이를 접을 때까지.
    private bool mIsShowing;
    private float mCloseTime;

    public void Init()
    {
        mPaperRect = (RectTransform)mRoot.transform;
        mPaperSize = mPaperRect.sizeDelta;
        // 종이가 펼쳐지는 동안 아직 나오지 않은 줄을 가린다.
        mRoot.AddComponent<RectMask2D>();
        mStage = DoveStage.CreateUI((RectTransform)transform);
        mDove = mStage.CreateFigure();
        mDrop = mStage.CreatePart("Drop");

        mRoot.SetActive(false);
        mPaper.AddTo(this);
        mDovePlay.AddTo(this);
        mBtnClose.OnSubscribeOnClick(OnClickClose).AddTo(this);
        GameInstance.Model.Delivery.ReviewArrived.Subscribe(OnReviewArrived).AddTo(this);
    }

    private void Update()
    {
        if (mRoot.activeSelf && Time.unscaledTime >= mCloseTime)
            ShowNext();
    }

    private void OnReviewArrived(DeliveryReviewData review)
    {
        mQueue.Enqueue(review);
        if (mIsShowing)
            return;

        mIsShowing = true;
        mDrop.Hide();
        var perch = GetPerch();
        var center = mDove.CenterOn(perch);
        mDovePlay.Disposable = mDove.FlyAlong(DoveFigure.CreateArc(center + COME_FROM, center, FLY_HEIGHT), FLY_SECONDS, eDoveCargo.Letter, DoveFigure.EaseOut)
            .Subscribe(_ => ShowNext());
    }

    private void OnClickClose()
    {
        GameInstance.Sound.PlayUI(eUISound.Close);
        ShowNext();
    }

    private void ShowNext()
    {
        mRoot.SetActive(mQueue.Count > 0);
        if (mQueue.Count == 0)
        {
            Leave();
            return;
        }

        var review = mQueue.Dequeue();
        foreach (var star in mStarsOn)
            star.SetActive(false);
        mTextScore.SetTextEx($"{review.Stars}.0");
        mTextReason.SetTextEx(string.Empty);
        mTextGold.SetTextEx($"+{TextFormat.Gold(review.Gold)}");
        mCloseTime = Time.unscaledTime + Balance.ReviewTime;
        Unroll(review);
    }

    // 종이가 위에서부터 펼쳐지고 별, 한 줄 리뷰 순서로 나온다.
    private void Unroll(DeliveryReviewData review)
    {
        GameInstance.Sound.PlayUI(eUISound.Ring);
        var perch = GetPerch();
        mDrop.Hide();
        mDovePlay.Disposable = mDove.SitFor(perch, Balance.ReviewTime, false, eDoveMood.Idle).Subscribe();

        int stars = Mathf.Min(review.Stars, mStarsOn.Length);
        var show = RxTween.RunSteps(UNROLL_SECONDS, UNROLL_STEPS, step =>
            mPaperRect.sizeDelta = new Vector2(mPaperSize.x, Mathf.Round(mPaperSize.y * Mathf.Max(step, 1f / UNROLL_STEPS))));
        for (int i = 0; i < stars; i++)
        {
            int index = i;
            show = Observable.Concat(show, RxTween.Wait(STAR_SECONDS), RxTween.Do(() =>
            {
                mStarsOn[index].SetActive(true);
                GameInstance.Sound.PlayUI(eUISound.Tap);
            }));
        }
        mPaper.Disposable = Observable.Concat(show, RxTween.Wait(REASON_DELAY), RxTween.Do(() =>
        {
            mTextReason.SetTextEx(Localize.Get(review.ReasonKey));
            React(review.Stars, perch);
        })).Subscribe();
    }

    // 별 3개면 뛰며 하트가 오르고, 1개면 고개를 숙이고 땀을 흘린다.
    private void React(int stars, Vector2 perch)
    {
        if (stars >= HAPPY_STARS)
        {
            mStage.RaiseHearts(perch + HEART_OFFSET);
            mDovePlay.Disposable = Observable.Concat(
                    mDove.SitFor(perch, HAPPY_SECONDS, false, eDoveMood.Hop),
                    mDove.SitFor(perch, Balance.ReviewTime, false, eDoveMood.Idle))
                .Subscribe();
        }
        else if (stars <= SAD_STARS)
        {
            mDovePlay.Disposable = RxTween.Run(Balance.ReviewTime, progress =>
            {
                float time = progress * Balance.ReviewTime;
                mDove.Sit(perch, time, false, eDoveMood.Sad);
                mDrop.Show("dove_drop", perch + DROP_OFFSET - new Vector2(0f, (int)(time * 6f) % DROP_FALL));
            }).Subscribe();
        }
    }

    private void Leave()
    {
        mIsShowing = false;
        mPaper.Disposable = null;
        mDrop.Hide();
        var center = mDove.CenterOn(GetPerch());
        mDovePlay.Disposable = mDove.FlyAlong(DoveFigure.CreateArc(center, center + LEAVE_TO, 0f), LEAVE_SECONDS, eDoveCargo.None, DoveFigure.EaseIn)
            .Subscribe(_ => mDove.Hide());
    }

    // 다 펼친 종이의 왼쪽 아래에 앉는다. 종이는 위쪽이 기준점이라 접혀 있어도 윗선은 그대로다.
    private Vector2 GetPerch()
    {
        var rect = mPaperRect.rect;
        Vector2 topLeft = (Vector2)mPaperRect.localPosition + new Vector2(rect.xMin, rect.yMax);
        return topLeft + new Vector2(0f, -mPaperSize.y) + PERCH_OFFSET;
    }
}
