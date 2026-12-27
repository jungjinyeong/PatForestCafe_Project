using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 상단 바의 단계·날짜·영업 상태·골드를 누르면 바로 아래에 펼쳐지는 카드. 같은 곳을 다시 누르거나 다른 곳을 누르면 닫힌다.
public class UITopbarCard : MonoBehaviour
{
    private const float REFRESH_SECONDS = 0.5f;

    [SerializeField] private TextMeshProUGUI mTextTitle;
    [SerializeField] private TextMeshProUGUI mTextStatus;
    [SerializeField] private UIInfoRow mLineTemplate;

    private readonly WorldCardContent mContent = new WorldCardContent();
    private UITemplateList<UIInfoRow> mLines;
    private Action<WorldCardContent> mBuild;
    private readonly SerialDisposable mRising = new SerialDisposable();

    // 다 올라왔을 때의 높이.
    private float mTop;

    public bool IsOpen => gameObject.activeSelf;

    public void Init()
    {
        mLines = new UITemplateList<UIInfoRow>(mLineTemplate);
        this.RepeatWhileActive(REFRESH_SECONDS, Refresh);
        mRising.AddTo(this);
        mTop = transform.localPosition.y;
        Close();
    }

    // anchor: 누른 자리. 카드의 왼쪽 끝을 여기에 맞추고, 화면 밖으로 나가면 안쪽으로 당긴다.
    public void Toggle(RectTransform anchor, Action<WorldCardContent> build)
    {
        if (gameObject.activeSelf && mBuild == build)
        {
            GameInstance.Sound.PlayUI(eUISound.Close);
            Close();
            return;
        }

        GameInstance.Sound.PlayUI(eUISound.Open);
        mBuild = build;
        gameObject.SetActive(true);
        Refresh();

        var rect = (RectTransform)transform;
        var area = (RectTransform)rect.parent;
        float left = area.InverseTransformPoint(anchor.TransformPoint(anchor.rect.min)).x;
        left = Mathf.Min(left, area.rect.xMax - rect.rect.width);
        float x = Mathf.Round(left + rect.rect.width * rect.pivot.x);
        mRising.Disposable = UIMotion.RiseCard(offset => rect.localPosition = new Vector3(x, mTop + offset, 0f)).Subscribe();
    }

    public void Close()
    {
        mBuild = null;
        gameObject.SetActive(false);
    }

    private void Refresh()
    {
        if (mBuild == null)
            return;
        mContent.Clear();
        mBuild(mContent);
        mTextTitle.SetTextEx(mContent.Title);
        mTextStatus.SetTextEx(mContent.Status);
        mTextStatus.color = mContent.IsWarning ? UIColors.ORANGE : UIColors.MUTED;
        mTextStatus.gameObject.SetActive(!string.IsNullOrEmpty(mContent.Status));
        mLines.Show(mContent.Lines, (row, line) => row.Set(line.Label, line.Value, line.OnClick));
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
    }
}
