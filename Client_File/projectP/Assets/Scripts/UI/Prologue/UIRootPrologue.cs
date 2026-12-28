using System;
using Extension;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 프롤로그 화면: 말풍선 대사, 위쪽 해설, 아래쪽 조작 안내, 할 일을 가리키는 표시, 커피 잔, 둥글게 열리는 막.
// 언제 무엇을 띄울지는 PrologueDirector가 정하고, 카메라를 움직인 뒤 매 프레임 Tick을 부른다.
public class UIRootPrologue : UIWndBase, IUIParam<UIRootPrologue.Param>
{
    public struct Param
    {
        public Camera WorldCamera;
        // 말풍선이 가리지 않게 할 나고.
        public PrologueActor Nago;
    }

    // 조작 안내 한 칸: 키와 하는 일.
    [Serializable]
    private class GuideItem
    {
        public GameObject Root;
        public TextMeshProUGUI Key;
        public TextMeshProUGUI Label;
    }

    private const float LETTERS_PER_SECOND = 22f;
    // 나무의 목소리는 천천히 나온다.
    private const float VOICE_LETTERS_PER_SECOND = 9f;
    // 해설이 나타나고 사라지는 빠르기(초당 투명도).
    private const float CAPTION_FADE_IN = 2.5f;
    private const float CAPTION_FADE_OUT = 2f;
    private static readonly Color CAPTION_COLOR = new Color32(255, 248, 232, 255);
    private static readonly Color VOICE_COLOR = new Color32(255, 243, 168, 255);
    private const float LINE_MAX_WIDTH = 240f;
    // 화면 가장자리에서 띄우는 거리.
    private const float EDGE = 8f;
    private const float BUBBLE_GAP = 8f;
    private const float ARROW_EDGE = 24f;
    private const float ARROW_GAP = 16f;
    private const float FLOAT_HEIGHT = 3f;
    // 꼬리가 말풍선의 둥근 모서리에 걸리지 않게 띄우는 거리.
    private const float TAIL_MARGIN = 14f;
    // 말풍선이 피하는 나고 그림의 반쪽 폭.
    private const float NAGO_HALF_WIDTH = 36f;
    private const float PIXELS_PER_UNIT = 32f;
    private const float GUIDE_TOP = 64f;

    [Header("Line")]
    [SerializeField] private RectTransform mBubble;
    [SerializeField] private RectTransform mTail;
    [SerializeField] private TextMeshProUGUI mTextLine;
    [SerializeField] private LayoutElement mLineLayout;
    [Tooltip("대사가 다 나왔을 때 깜빡이는 표시.")]
    [SerializeField] private GameObject mNextMark;

    [Header("Caption, Guide")]
    [SerializeField] private GameObject mCaption;
    [SerializeField] private TextMeshProUGUI mTextCaption;
    [SerializeField] private GameObject mGuide;
    [SerializeField] private GuideItem[] mGuideItems;

    [Header("Marker")]
    [Tooltip("가까이 갔을 때: 키와 하는 일.")]
    [SerializeField] private RectTransform mAction;
    [SerializeField] private TextMeshProUGUI mTextAction;
    [Tooltip("멀 때의 아래 화살표. 화면 밖이면 가장자리에서 그쪽을 가리킨다.")]
    [SerializeField] private RectTransform mArrow;

    [Header("Cup")]
    [SerializeField] private GameObject mCup;
    [SerializeField] private Image mCoffee;
    [Tooltip("잔 그림에서 커피가 0%일 때와 100%일 때의 높이 비율.")]
    [SerializeField] private Vector2 mCoffeeRange = new Vector2(0.1f, 0.84f);
    [SerializeField] private RectTransform[] mCupLines;
    [SerializeField] private float[] mCupLineLevels;

    [Header("Iris")]
    [SerializeField] private PrologueIris mIris;

    private Camera mCamera;
    private PrologueActor mNago;
    private RectTransform mRect;
    // 프리팹에서 정한, 조작 안내의 화면 아래 끝에서의 높이.
    private float mGuideBottom;
    private float mLetters;
    private int mLetterCount;
    private PrologueActor mSpeaker;
    private bool mIsLineBelow;
    // 말하는 캐릭터 없이 말풍선만 놓는 자리(창가 클로즈업의 나고 뒤통수).
    private Func<Vector2> mLineSpot;
    // 저절로 닫히는 말풍선에 남은 시간. 0이면 넘길 때까지 기다린다.
    private float mLineLeft;
    // 0이면 숨길 때까지 남는다.
    private float mCaptionSeconds;
    private float mCaptionTime;
    private float mCaptionLettersPerSecond;
    private Vector2? mMarker;
    private bool mIsActionShown;
    private float mTime;

    public override eUIType GetUIType() => eUIType.RootIntro;

    private bool IsLineOpen => mSpeaker != null || mLineSpot != null;

    public override void Init()
    {
        base.Init();
        mRect = (RectTransform)transform;
        mGuideBottom = ((RectTransform)mGuide.transform).anchoredPosition.y;
        for (int i = 0; i < mCupLines.Length; i++)
        {
            float height = Mathf.Lerp(mCoffeeRange.x, mCoffeeRange.y, mCupLineLevels[i]);
            mCupLines[i].anchorMin = new Vector2(mCupLines[i].anchorMin.x, height);
            mCupLines[i].anchorMax = new Vector2(mCupLines[i].anchorMax.x, height);
        }
    }

    public override void Open()
    {
        base.Open();
        CloseLine();
        HideCaption();
        HideGuide();
        HideMarker();
        HideCup();
        SetIris(0f, Vector2.zero);
    }

    public void Set(Param param)
    {
        mCamera = param.WorldCamera;
        mNago = param.Nago;
    }

    #region Line

    // isBelow = 말풍선을 발 아래에 놓는다.
    public void ShowLine(PrologueActor speaker, string text, bool isBelow)
    {
        mSpeaker = speaker;
        mLineSpot = null;
        mIsLineBelow = isBelow;
        ShowBubble(text);
    }

    // spot 위에 말풍선을 놓는다.
    public void ShowLine(Func<Vector2> spot, string text)
    {
        mSpeaker = null;
        mLineSpot = spot;
        mIsLineBelow = false;
        ShowBubble(text);
    }

    // 걸으면서 하는 말. 다 나오고 seconds 뒤에 저절로 닫힌다.
    public void ShowBark(PrologueActor speaker, string text, float seconds)
    {
        ShowLine(speaker, text, false);
        mLineLeft = mLetterCount / LETTERS_PER_SECOND + seconds;
    }

    private void ShowBubble(string text)
    {
        mLineLeft = 0f;
        mTextLine.SetTextEx(text);
        mLineLayout.preferredWidth = Mathf.Min(LINE_MAX_WIDTH, Mathf.Ceil(mTextLine.GetPreferredValues(text, float.PositiveInfinity, float.PositiveInfinity).x) + 1f);
        mTextLine.maxVisibleCharacters = 0;
        mBubble.gameObject.SetActive(true);
        mNextMark.SetActive(false);
        LayoutRebuilder.ForceRebuildLayoutImmediate(mBubble);
        mTextLine.ForceMeshUpdate();
        mLetterCount = mTextLine.textInfo.characterCount;
        mLetters = 0f;
    }

    // 아직 글자가 나오는 중이면 모두 보여 주고 false, 다 나왔으면 말풍선을 닫고 true.
    public bool NextLine()
    {
        if (mLetters < mLetterCount)
        {
            mLetters = mLetterCount;
            return false;
        }
        CloseLine();
        return true;
    }

    public void CloseLine()
    {
        mSpeaker = null;
        mLineSpot = null;
        mBubble.gameObject.SetActive(false);
    }

    #endregion

    #region Caption, Guide

    // seconds가 있으면 나타났다가 그만큼 뒤에 저절로 사라진다.
    public void ShowCaption(string text, float seconds = 0f) => ShowCaption(text, seconds, CAPTION_COLOR, 0f);

    // 나무가 하는 말. 말풍선 없이 금빛 글자가 천천히 나온다.
    public void ShowVoice(string text, float seconds) =>
        ShowCaption(text, text.Length / VOICE_LETTERS_PER_SECOND + seconds, VOICE_COLOR, VOICE_LETTERS_PER_SECOND);

    private void ShowCaption(string text, float seconds, Color color, float lettersPerSecond)
    {
        mTextCaption.SetTextEx(text);
        mTextCaption.color = color;
        mCaptionSeconds = seconds;
        mCaptionTime = 0f;
        mCaptionLettersPerSecond = lettersPerSecond;
        mCaption.SetActive(true);
        TickCaption(0f);
    }

    private void TickCaption(float dt)
    {
        mCaptionTime += dt;
        mTextCaption.maxVisibleCharacters = mCaptionLettersPerSecond > 0f ? Mathf.FloorToInt(mCaptionTime * mCaptionLettersPerSecond) : int.MaxValue;
        if (mCaptionSeconds <= 0f)
        {
            mTextCaption.alpha = 1f;
            return;
        }
        mTextCaption.alpha = Mathf.Clamp01(Mathf.Min(mCaptionTime * CAPTION_FADE_IN, (mCaptionSeconds - mCaptionTime) * CAPTION_FADE_OUT));
        if (mCaptionTime >= mCaptionSeconds)
            HideCaption();
    }

    public void HideCaption() => mCaption.SetActive(false);

    public void ShowGuide(params (string key, string label)[] items) => ShowGuide(false, items);

    // 화면 아래에 가리면 안 되는 것이 있을 때 위쪽에 띄운다.
    public void ShowGuideOnTop(params (string key, string label)[] items) => ShowGuide(true, items);

    private void ShowGuide(bool isOnTop, (string key, string label)[] items)
    {
        var rect = (RectTransform)mGuide.transform;
        float edge = isOnTop ? 1f : 0f;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, edge);
        rect.anchoredPosition = new Vector2(0f, isOnTop ? -GUIDE_TOP : mGuideBottom);

        for (int i = 0; i < mGuideItems.Length; i++)
        {
            bool isUsed = i < items.Length;
            mGuideItems[i].Root.SetActive(isUsed);
            if (!isUsed)
                continue;
            mGuideItems[i].Key.SetTextEx(items[i].key);
            mGuideItems[i].Label.SetTextEx(items[i].label);
        }
        mGuide.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
    }

    public void HideGuide() => mGuide.SetActive(false);

    #endregion

    #region Marker

    // position 위에 표시를 띄운다. action이 있으면(가까이 있으면) 키와 하는 일을, 없으면 화살표를 보여 준다.
    public void ShowMarker(Vector2 position, string action)
    {
        mMarker = position;
        bool isActionShown = !string.IsNullOrEmpty(action);
        if (isActionShown && (!mIsActionShown || mTextAction.text != action))
        {
            mTextAction.SetTextEx(action);
            mAction.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(mAction);
        }
        mIsActionShown = isActionShown;
        mAction.gameObject.SetActive(isActionShown);
        mArrow.gameObject.SetActive(!isActionShown);
    }

    public void HideMarker()
    {
        mMarker = null;
        mIsActionShown = false;
        mAction.gameObject.SetActive(false);
        mArrow.gameObject.SetActive(false);
    }

    public bool IsOnAction(Vector2 screenPosition) =>
        mIsActionShown && RectTransformUtility.RectangleContainsScreenPoint(mAction, screenPosition, null);

    #endregion

    #region Cup

    public void ShowCup(float level)
    {
        mCup.SetActive(true);
        mCoffee.fillAmount = level <= 0f ? 0f : Mathf.LerpUnclamped(mCoffeeRange.x, mCoffeeRange.y, level);
    }

    public void HideCup() => mCup.SetActive(false);

    #endregion

    // progress 0 = 모두 덮음, 1 = 모두 열림. 구멍은 world 위치에서 커진다.
    public void SetIris(float progress, Vector2 world)
    {
        mIris.gameObject.SetActive(progress < 1f);
        if (progress <= 0f || progress >= 1f)
        {
            mIris.SetHole(Vector2.zero, 0f);
            return;
        }
        mIris.SetHole(ToLocal(world), progress * mRect.rect.size.magnitude);
    }

    // 구멍의 반지름을 도트로 정한다.
    public void SetIrisRadius(float dots, Vector2 world)
    {
        var center = ToLocal(world);
        mIris.gameObject.SetActive(true);
        mIris.SetHole(center, dots * Vector2.Distance(center, ToLocal(world + Vector2.right)) / PIXELS_PER_UNIT);
    }

    public bool IsOnScreen(Vector2 world, float margin)
    {
        var area = mRect.rect;
        var local = ToLocal(world);
        return local.x >= area.xMin + margin && local.x <= area.xMax - margin && local.y >= area.yMin + margin && local.y <= area.yMax - margin;
    }

    public void Tick(float dt)
    {
        mTime += dt;
        if (mCaption.activeSelf)
            TickCaption(dt);
        if (mLineLeft > 0f)
        {
            mLineLeft -= dt;
            if (mLineLeft <= 0f)
                CloseLine();
        }
        if (IsLineOpen)
        {
            mLetters = Mathf.Min(mLetterCount, mLetters + LETTERS_PER_SECOND * dt);
            mTextLine.maxVisibleCharacters = Mathf.FloorToInt(mLetters);
            mNextMark.SetActive(mLineLeft <= 0f && mLetters >= mLetterCount && mTime % 0.8f < 0.5f);
            PlaceBubble();
        }
        if (mMarker.HasValue)
            PlaceMarker(ToLocal(mMarker.Value));
    }

    // 말하는 캐릭터의 머리 위. 옆에 선 나고의 얼굴을 덮게 되면 그 위로 올린다.
    // 나고 바로 아래에 서 있으면 나고가 말하는 것처럼 보이므로 발 아래에 놓고 꼬리를 위로 뒤집는다.
    private void PlaceBubble()
    {
        var spot = ToLocal(mSpeaker != null ? mSpeaker.HeadPosition : mLineSpot());
        var nago = ToLocal(mNago.HeadPosition);
        float distance = mSpeaker != null ? Mathf.Abs(spot.x - nago.x) : float.PositiveInfinity;
        bool isBelow = mIsLineBelow || mSpeaker != null && mSpeaker != mNago && distance < NAGO_HALF_WIDTH && mSpeaker.Position.y < mNago.Position.y;
        if (isBelow)
            spot.y = ToLocal(mSpeaker.Position).y - BUBBLE_GAP * 2f - mBubble.rect.height;
        else if (distance < mBubble.rect.width * 0.5f + NAGO_HALF_WIDTH)
            spot.y = Mathf.Max(spot.y, nago.y);
        Place(mBubble, spot + Vector2.up * BUBBLE_GAP);

        // 말풍선이 화면 안으로 밀려도 꼬리는 말하는 캐릭터를 가리킨다.
        float side = Mathf.Max(0f, mBubble.rect.width * 0.5f - TAIL_MARGIN);
        float edge = isBelow ? 1f : 0f;
        mTail.anchorMin = mTail.anchorMax = new Vector2(0.5f, edge);
        mTail.anchoredPosition = new Vector2(Mathf.Round(Mathf.Clamp(spot.x - mBubble.localPosition.x, -side, side)), isBelow ? -1f : 1f);
        mTail.localRotation = Quaternion.Euler(0f, 0f, isBelow ? 180f : 0f);
    }

    private void PlaceMarker(Vector2 local)
    {
        float lift = Mathf.Round(Mathf.Sin(mTime * 6f) * FLOAT_HEIGHT);
        if (mIsActionShown)
        {
            Place(mAction, local + Vector2.up * BUBBLE_GAP);
            return;
        }

        // 가리키는 곳 바로 위. 그 자리가 화면 밖이면 가장자리에서 네 방향 가운데 많이 벗어난 쪽을 가리킨다(그림은 아래를 가리킨다).
        var area = mRect.rect;
        var spot = local + Vector2.up * ARROW_GAP;
        var clamped = new Vector2(Mathf.Clamp(spot.x, area.xMin + ARROW_EDGE, area.xMax - ARROW_EDGE), Mathf.Clamp(spot.y, area.yMin + ARROW_EDGE, area.yMax - ARROW_EDGE));
        var outside = spot - clamped;
        float angle = 0f;
        if (outside != Vector2.zero)
            angle = Mathf.Abs(outside.x) > Mathf.Abs(outside.y) ? (outside.x > 0f ? 90f : -90f) : (outside.y > 0f ? 180f : 0f);
        mArrow.localRotation = Quaternion.Euler(0f, 0f, angle);
        mArrow.localPosition = Round(clamped + (Vector2)(mArrow.localRotation * Vector3.up) * lift);
    }

    // 아래 가운데가 local에 오게 놓고, 화면 밖으로 나가면 안쪽으로 민다.
    private void Place(RectTransform target, Vector2 local)
    {
        var area = mRect.rect;
        var size = target.rect.size;
        float x = Mathf.Clamp(local.x - size.x * 0.5f, area.xMin + EDGE, area.xMax - EDGE - size.x);
        float y = Mathf.Clamp(local.y, area.yMin + EDGE, area.yMax - EDGE - size.y);
        target.localPosition = Round(new Vector2(x + size.x * target.pivot.x, y + size.y * target.pivot.y));
    }

    private Vector2 ToLocal(Vector2 world)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(mRect, mCamera.WorldToScreenPoint(world), null, out var local);
        return local;
    }

    private static Vector3 Round(Vector2 position) => new Vector3(Mathf.Round(position.x), Mathf.Round(position.y), 0f);
}
