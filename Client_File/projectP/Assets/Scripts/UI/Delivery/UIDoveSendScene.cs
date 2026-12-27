using Extension;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 배달 커피머신에서 보냈을 때의 연출: 컵과 주문서가 상자에 담기고, 둘기가 날아와 인사한 뒤 상자를 물고 날아오른다.
// 보내기는 이미 끝난 뒤라 누르기를 막지 않는다. 도중에 또 보내면 처음부터 다시 보여 준다.
public class UIDoveSendScene : MonoBehaviour
{
    private const float CUP_SECONDS = 0.5f;
    private const float CUP_HEIGHT = 46f;
    private const float SLIP_SECONDS = 0.35f;
    private const float SLIP_HEIGHT = 20f;
    private const float COME_SECONDS = 0.65f;
    private const float GREET_SECONDS = 0.55f;
    private const float LEAVE_SECONDS = 1f;
    private const float BOX_HEIGHT = 20f;
    // 픽업대 판의 윗선에서 상자 발끝까지.
    private const float FLOOR_OFFSET = 1f;
    // 둘기가 날아오고 떠나는 자리(상자에서 벗어난 만큼).
    private static readonly Vector2 COME_FROM = new Vector2(180f, 170f);
    private static readonly Vector2 LEAVE_TO = new Vector2(-90f, 420f);
    private static readonly Vector2[] FEATHERS = { new Vector2(-10f, 30f), new Vector2(16f, 50f), new Vector2(-28f, 74f) };

    private const float BUBBLE_HEIGHT = 25f;
    private const float BUBBLE_PADDING = 9f;
    private const float BUBBLE_GAP = 6f;
    private const float TAIL_WIDTH = 13f;
    private const float TAIL_HEIGHT = 8f;

    private readonly SerialDisposable mPlay = new SerialDisposable();
    private readonly Vector3[] mCorners = new Vector3[4];
    private RectTransform mRect;
    private DoveStage mStage;
    private DoveFigure mDove;
    private DovePart mCup;
    private DovePart mSlip;
    private DovePart mBox;
    private RectTransform mBubble;
    private TextMeshProUGUI mText;

    // textSample: 말풍선 글자의 글꼴을 가져올 글자.
    public static UIDoveSendScene Create(RectTransform parent, TextMeshProUGUI textSample)
    {
        var go = new GameObject("DoveSendScene", typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;

        var scene = go.AddComponent<UIDoveSendScene>();
        scene.Init(rect, textSample);
        return scene;
    }

    private void Init(RectTransform rect, TextMeshProUGUI textSample)
    {
        mRect = rect;
        mStage = DoveStage.CreateUI(rect);
        mBox = mStage.CreatePart("Box");
        mCup = mStage.CreatePart("Cup");
        mSlip = mStage.CreatePart("Slip");
        mDove = mStage.CreateFigure();
        CreateBubble(textSample);
        mPlay.AddTo(this);
    }

    public void Play(Sprite cup, RectTransform cupSlot, RectTransform slip)
    {
        Stop();
        Vector2 cupStart = GetPoint(cupSlot, 0.5f, 0.5f);
        Vector2 slipStart = GetPoint(slip, 0.5f, 0.5f);
        // 상자는 픽업대 판의 윗선 가운데에 놓인다.
        var foot = GetPoint((RectTransform)cupSlot.parent, 0.5f, 1f) + new Vector2(0f, FLOOR_OFFSET);
        var boxCenter = foot + new Vector2(0f, BOX_HEIGHT * 0.5f);
        var perch = foot + new Vector2(0f, BOX_HEIGHT);
        var center = mDove.CenterOn(perch);

        mPlay.Disposable = Observable.Concat(
                RxTween.Run(CUP_SECONDS, progress => mCup.Show(cup, GetArcPoint(cupStart, boxCenter, CUP_HEIGHT, progress))),
                RxTween.Do(() =>
                {
                    mCup.Hide();
                    mBox.Show("dove_box", boxCenter);
                    GameInstance.Sound.PlayUI(eUISound.Tap);
                }),
                RxTween.Run(SLIP_SECONDS, progress => mSlip.Show("dove_letter", GetArcPoint(slipStart, boxCenter, SLIP_HEIGHT, progress))),
                RxTween.Do(mSlip.Hide),
                mDove.FlyAlong(DoveFigure.CreateArc(center + COME_FROM, center, 0f), COME_SECONDS, eDoveCargo.None, DoveFigure.EaseOut),
                RxTween.Do(() => ShowBubble(perch)),
                mDove.SitFor(perch, GREET_SECONDS, true, eDoveMood.Hop),
                RxTween.Do(() =>
                {
                    HideBubble();
                    mBox.Hide();
                    mStage.DropFeathers(center, FEATHERS);
                }),
                mDove.FlyAlong(new[] { center, center + LEAVE_TO * 0.4f, center + LEAVE_TO }, LEAVE_SECONDS, eDoveCargo.Box, DoveFigure.EaseIn))
            .Subscribe(_ => { }, Stop);
    }

    public void Stop()
    {
        mPlay.Disposable = null;
        // 게임을 끄는 중에는 그림이 먼저 없어질 수 있다.
        if (mBox == null || mBubble == null)
            return;
        mBox.Hide();
        mCup.Hide();
        mSlip.Hide();
        mDove.Hide();
        HideBubble();
    }

    #region 말풍선

    private void CreateBubble(TextMeshProUGUI textSample)
    {
        mBubble = CreateImage("Bubble", mRect, "dove_bubble", Image.Type.Sliced);
        var tail = CreateImage("Tail", mBubble, "dove_bubble_tail", Image.Type.Simple);
        tail.anchorMin = tail.anchorMax = new Vector2(0.5f, 0f);
        tail.sizeDelta = new Vector2(TAIL_WIDTH, TAIL_HEIGHT);
        // 꼬리 윗부분이 말풍선 테두리를 덮는다.
        tail.anchoredPosition = new Vector2(0f, 1f - TAIL_HEIGHT * 0.5f);

        mText = Instantiate(textSample, mBubble);
        mText.name = "Text";
        mText.color = UIColors.TEXT;
        mText.alignment = TextAlignmentOptions.Center;
        mText.raycastTarget = false;
        var rect = mText.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
        HideBubble();
    }

    private static RectTransform CreateImage(string objectName, Transform parent, string spriteName, Image.Type type)
    {
        var go = new GameObject(objectName, typeof(RectTransform)) { layer = parent.gameObject.layer };
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<Image>();
        image.sprite = GameIcons.Get(spriteName);
        image.type = type;
        image.raycastTarget = false;
        return (RectTransform)go.transform;
    }

    private void ShowBubble(Vector2 perch)
    {
        string text = Localize.Get("Delivery_Sent");
        mText.SetTextEx(text);
        float width = Mathf.Ceil((mText.GetPreferredValues(text).x + BUBBLE_PADDING * 2f) * 0.5f) * 2f;
        mBubble.sizeDelta = new Vector2(width, BUBBLE_HEIGHT);
        float headHeight = 24f + BUBBLE_GAP + TAIL_HEIGHT;
        mBubble.localPosition = new Vector3(Mathf.Round(perch.x), Mathf.Round(perch.y + headHeight + BUBBLE_HEIGHT * 0.5f), 0f);
        mBubble.gameObject.SetActive(true);
    }

    private void HideBubble() => mBubble.gameObject.SetActive(false);

    #endregion

    private static Vector2 GetArcPoint(Vector2 from, Vector2 to, float height, float progress) =>
        Vector2.Lerp(from, to, progress) + new Vector2(0f, Mathf.Sin(progress * Mathf.PI) * height);

    // target의 한 점(왼쪽 아래 0,0 ~ 오른쪽 위 1,1)을 이 화면의 좌표로 바꾼다.
    private Vector2 GetPoint(RectTransform target, float x, float y)
    {
        target.GetWorldCorners(mCorners);
        return mRect.InverseTransformPoint(new Vector3(Mathf.Lerp(mCorners[0].x, mCorners[2].x, x), Mathf.Lerp(mCorners[0].y, mCorners[2].y, y), 0f));
    }
}
