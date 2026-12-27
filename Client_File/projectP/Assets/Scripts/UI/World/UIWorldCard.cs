using Extension;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 시설·가구·밭 칸을 눌렀을 때 옆에 뜨는 카드. 내용은 대상이 채우고(IWorldTarget.BuildCard) 이 화면은 그리기만 한다.
// 대상 오른쪽에 붙이고, 게임 화면을 넘으면 왼쪽, 그래도 넘으면 위쪽에 놓는다.
public class UIWorldCard : MonoBehaviour
{
    private const float REFRESH_SECONDS = 0.2f;
    // 대상 그림과 카드 사이, 카드와 게임 화면 가장자리 사이 간격.
    private const float TARGET_GAP = 6f;
    private const float EDGE_GAP = 4f;

    [SerializeField] private UIButtonEx mBtnClose;
    [SerializeField] private TextMeshProUGUI mTextTitle;
    [SerializeField] private TextMeshProUGUI mTextStatus;
    [SerializeField] private UIGauge mGauge;
    [SerializeField] private UIInfoRow mLineTemplate;

    [Header("Buttons")]
    [SerializeField] private UIActionButton mMainTemplate;
    [SerializeField] private UIActionButton mNormalTemplate;
    [SerializeField] private UIButtonEx mBtnCustom;

    [Header("Expand")]
    [SerializeField] private GameObject mOptionRoot;
    [SerializeField] private UIWorldCardOption mOptionTemplate;
    [SerializeField] private GameObject mStepperRoot;
    [SerializeField] private TextMeshProUGUI mTextStepper;
    [SerializeField] private UIButtonEx mBtnDecrease;
    [SerializeField] private UIButtonEx mBtnIncrease;

    private readonly WorldCardContent mContent = new WorldCardContent();
    private UITemplateList<UIInfoRow> mLines;
    private UITemplateList<UIActionButton> mMainButtons;
    private UITemplateList<UIActionButton> mNormalButtons;
    private UITemplateList<UIWorldCardOption> mOptions;

    private RectTransform mRect;
    private RectTransform mArea;
    private Camera mCamera;
    private IWorldTarget mTarget;
    // 열릴 때 아래에서 올라오는 동안 제자리에서 벗어난 높이.
    private readonly SerialDisposable mRising = new SerialDisposable();
    private float mOffsetY;

    public bool IsOpen => gameObject.activeSelf;
    public bool IsShowing(IWorldTarget target) => IsOpen && mTarget == target;

    // area: 카드가 넘지 않아야 하는 게임 화면 영역.
    public void Init(RectTransform area, Camera worldCamera)
    {
        mArea = area;
        mCamera = worldCamera;
        mRect = (RectTransform)transform;
        mLines = new UITemplateList<UIInfoRow>(mLineTemplate);
        mMainButtons = new UITemplateList<UIActionButton>(mMainTemplate);
        mNormalButtons = new UITemplateList<UIActionButton>(mNormalTemplate);
        mOptions = new UITemplateList<UIWorldCardOption>(mOptionTemplate);

        mBtnClose.OnSubscribeOnClick(OnClickClose).AddTo(this);
        mBtnCustom.OnSubscribeOnClick(() => mContent.OnCustom?.Invoke()).AddTo(this);
        mBtnDecrease.OnSubscribeOnClick(() => Step(false)).AddTo(this);
        mBtnIncrease.OnSubscribeOnClick(() => Step(true)).AddTo(this);
        this.RepeatWhileActive(REFRESH_SECONDS, Refresh);
        mRising.AddTo(this);
        Close();
    }

    // 카드가 없는 대상이면 false.
    public bool Open(IWorldTarget target)
    {
        // 이미 열려 있는 대상을 다시 누르면 내용만 다시 그린다.
        bool isSame = IsTargetAlive && mTarget.TargetTransform == target.TargetTransform;
        mTarget = target;
        if (!Build())
        {
            Close();
            return false;
        }

        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        if (!isSame)
        {
            GameInstance.Sound.PlayUI(eUISound.Open);
            mRising.Disposable = UIMotion.RiseCard(offset => mOffsetY = offset).Subscribe();
        }
        Draw();
        return true;
    }

    public void Close()
    {
        mTarget = null;
        gameObject.SetActive(false);
    }

    private void OnClickClose()
    {
        GameInstance.Sound.PlayUI(eUISound.Close);
        Close();
    }

    private void LateUpdate()
    {
        if (IsTargetAlive)
            Place();
        else
            Close();
    }

    // 놓은 가구가 치워지거나 층이 꺼지면 카드도 닫힌다.
    private bool IsTargetAlive => mTarget != null && mTarget.TargetTransform != null && mTarget.TargetTransform.gameObject.activeInHierarchy;

    private void Refresh()
    {
        if (!IsTargetAlive || !Build())
            Close();
        else
            Draw();
    }

    private bool Build()
    {
        mContent.Clear();
        return IsTargetAlive && mTarget.BuildCard(mContent);
    }

    private void Draw()
    {
        mTextTitle.SetTextEx(mContent.Title);
        mTextStatus.SetTextEx(mContent.Status);
        mTextStatus.color = mContent.IsWarning ? UIColors.WARN : UIColors.MUTED;
        mTextStatus.gameObject.SetActive(!string.IsNullOrEmpty(mContent.Status));
        mGauge.gameObject.SetActive(mContent.Progress >= 0f);
        mGauge.SetRatio(mContent.Progress);
        mLines.Show(mContent.Lines, (row, line) => row.Set(line.Label, line.Value, line.OnClick));

        // 할 일이 있는 첫 버튼은 진한 바탕으로 한 줄을 다 쓰고, 나머지는 밝은 바탕으로 두 개씩 놓인다. [커스텀]이 맨 뒤다.
        mMainButtons.Show(mContent.Buttons.FindAll(b => b.Style == eCardButtonStyle.Main), SetButton);
        mNormalButtons.Show(mContent.Buttons.FindAll(b => b.Style != eCardButtonStyle.Main), SetButton);
        mBtnCustom.gameObject.SetActive(mContent.OnCustom != null);
        mBtnCustom.transform.SetAsLastSibling();

        mOptionRoot.SetActive(mContent.Options.Count > 0);
        mOptions.Show(mContent.Options, (row, option) => row.Set(option, () => Click(option.OnClick)));
        mStepperRoot.SetActive(mContent.Stepper != null);
        mTextStepper.SetTextEx(mContent.Stepper?.Text);

        LayoutRebuilder.ForceRebuildLayoutImmediate(mRect);
        Place();
    }

    private void SetButton(UIActionButton button, WorldCardButton data) =>
        button.Set(data.Text, () => Click(data.OnClick), data.DisabledReason);

    private void Step(bool isIncrease) => Click(isIncrease ? mContent.Stepper?.OnIncrease : mContent.Stepper?.OnDecrease);

    // 버튼을 누른 결과가 바로 카드에 보이게 한다. 다른 화면으로 옮겨 갔으면 카드는 이미 닫혀 있다.
    private void Click(System.Action onClick)
    {
        onClick?.Invoke();
        if (IsOpen)
            Refresh();
    }

    private void Place()
    {
        var bounds = mTarget.TargetBounds;
        Vector2 min = ToArea(bounds.min);
        Vector2 max = ToArea(bounds.max);
        Vector2 size = mRect.rect.size;
        Rect area = mArea.rect;
        float centerY = (min.y + max.y) * 0.5f;

        Vector2 position;
        if (max.x + TARGET_GAP + size.x <= area.xMax - EDGE_GAP)
            position = new Vector2(max.x + TARGET_GAP, centerY - size.y * 0.5f);
        else if (min.x - TARGET_GAP - size.x >= area.xMin + EDGE_GAP)
            position = new Vector2(min.x - TARGET_GAP - size.x, centerY - size.y * 0.5f);
        else
            position = new Vector2((min.x + max.x - size.x) * 0.5f, max.y + TARGET_GAP);

        position.x = Mathf.Clamp(position.x, area.xMin + EDGE_GAP, Mathf.Max(area.xMin + EDGE_GAP, area.xMax - EDGE_GAP - size.x));
        position.y = Mathf.Clamp(position.y, area.yMin + EDGE_GAP, Mathf.Max(area.yMin + EDGE_GAP, area.yMax - EDGE_GAP - size.y));
        mRect.localPosition = new Vector3(Mathf.Round(position.x + size.x * mRect.pivot.x), Mathf.Round(position.y + size.y * mRect.pivot.y) + mOffsetY, 0f);
    }

    private Vector2 ToArea(Vector3 worldPosition)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(mArea, mCamera.WorldToScreenPoint(worldPosition), null, out var local);
        return local;
    }
}
