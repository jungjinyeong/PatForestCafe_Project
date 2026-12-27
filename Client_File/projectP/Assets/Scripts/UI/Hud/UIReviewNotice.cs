using System.Collections.Generic;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 배달 리뷰가 도착했을 때 오른쪽 위에서 밀려 들어오는 알림(제목, 별과 평점, 한 줄 리뷰). 여러 장이 오면 하나씩 차례로 보여 주고, 누르면 바로 닫힌다.
public class UIReviewNotice : MonoBehaviour
{
    private const float SLIDE_SECONDS = 0.45f;
    // 밀려 들어오는 동안의 자리(제자리에서 벗어난 만큼). 닿은 뒤 위로 한 번 튕긴다.
    private static readonly Vector2[] SLIDE_OFFSETS =
    {
        new Vector2(150f, 0f), new Vector2(125f, 0f), new Vector2(100f, 0f), new Vector2(75f, 0f), new Vector2(50f, 0f), new Vector2(25f, 0f),
        Vector2.zero, new Vector2(0f, 3f), new Vector2(0f, -2f), Vector2.zero,
    };

    [SerializeField] private GameObject mRoot;
    [SerializeField] private UIButtonEx mBtnClose;
    [Tooltip("별 1~3개. 받은 만큼만 켜진 그림이 된다.")]
    [SerializeField] private GameObject[] mStarsOn;
    [SerializeField] private TextMeshProUGUI mTextScore;
    [SerializeField] private TextMeshProUGUI mTextReason;
    [SerializeField] private TextMeshProUGUI mTextGold;

    private readonly Queue<DeliveryReviewData> mQueue = new Queue<DeliveryReviewData>();
    private readonly SerialDisposable mSlide = new SerialDisposable();
    private Vector2 mPosition;
    private float mCloseTime;

    public void Init()
    {
        mPosition = ((RectTransform)mRoot.transform).anchoredPosition;
        mRoot.SetActive(false);
        mSlide.AddTo(this);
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
        if (!mRoot.activeSelf)
            ShowNext();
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
            return;

        var review = mQueue.Dequeue();
        for (int i = 0; i < mStarsOn.Length; i++)
            mStarsOn[i].SetActive(i < review.Stars);
        mTextScore.SetTextEx($"{review.Stars}.0");
        mTextReason.SetTextEx(Localize.Get(review.ReasonKey));
        mTextGold.SetTextEx($"+{TextFormat.Gold(review.Gold)}");
        mCloseTime = Time.unscaledTime + Balance.ReviewTime;
        SlideIn();
    }

    private void SlideIn()
    {
        GameInstance.Sound.PlayUI(eUISound.Ring);
        var rect = (RectTransform)mRoot.transform;
        int last = SLIDE_OFFSETS.Length - 1;
        mSlide.Disposable = RxTween.RunSteps(SLIDE_SECONDS, last, step => rect.anchoredPosition = mPosition + SLIDE_OFFSETS[Mathf.RoundToInt(step * last)]).Subscribe();
    }
}
