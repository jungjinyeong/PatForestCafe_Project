using System.Collections.Generic;
using CTable;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Extension;

// 연구 노트(rlab_note, 292×264). 담은 재료를 괘선마다 한 줄씩 연필로 적는다. 좌표는 노트 왼쪽 위에서 잰 값(y-아래)이다.
// 언제 무엇을 그릴지는 UIRecipeLabStage가 정한다. 연구를 시작하면 UIRecipeDiary가 이어받는다.
public class UIRecipeNote : MonoBehaviour
{
    // 괘선 6줄이 한 번에 담는 재료 수와 같다.
    private const int MAX_LINES = RecipeLabModel.MAX_INPUT_COUNT;
    private const float LINE_X = 28f;
    private const float LINE_FIRST_Y = 68f;
    private const float LINE_GAP = 29f;
    // 낙서(4째 줄 아래)와 겹치지 않는 줄 수.
    private const int DOODLE_MAX_LINES = 4;

    private const float PEN_BOB = 2f;
    private const float PEN_BOB_SPEED = 40f;
    // 같은 재료를 한 번 더 넣을 때 앞의 숫자를 지우는 구간.
    private const float ERASE_UNTIL = 0.35f;

    private static readonly Color HOT_LABEL_COLOR = new Color32(0xB5, 0x4C, 0x32, 0xFF);
    private static readonly Color ICE_LABEL_COLOR = new Color32(0x33, 0x7B, 0x91, 0xFF);

    [SerializeField] private Image mPaper;
    [SerializeField] private TextMeshProUGUI mTextTemp;
    [Tooltip("아직 고르지 않았을 때의 안내.")]
    [SerializeField] private GameObject mEmptyRoot;
    [SerializeField] private GameObject mDoodle;
    [Tooltip("전에 해 본 조합이면 찍는 도장.")]
    [SerializeField] private GameObject mTriedStamp;
    [Tooltip("맨 아래 한 줄.")]
    [SerializeField] private TextMeshProUGUI mTextMessage;
    [SerializeField] private UIRecipeNoteLine mLineTemplate;
    [SerializeField] private RectTransform mPencil;
    [SerializeField] private RectTransform mEraser;

    private readonly List<UIRecipeNoteLine> mLines = new();
    private readonly List<int> mDistinct = new();
    private readonly Dictionary<int, int> mCounts = new();
    private readonly int[] mLineTids = new int[MAX_LINES];

    public void Init()
    {
        mLineTemplate.gameObject.SetActive(false);
        for (int i = 0; i < MAX_LINES; i++)
        {
            var line = Instantiate(mLineTemplate, mLineTemplate.transform.parent);
            line.name = $"Line_{i}";
            line.Place(LINE_X, LINE_FIRST_Y + LINE_GAP * i);
            mLines.Add(line);
        }
        mTriedStamp.SetActive(false);
        HidePens();
    }

    public void SetTint(Color tint) => mPaper.color = tint;

    // pour = 마지막 재료 기록 진행률(1 = 정지 상태). 기록 중이면 연필을 글씨 끝에 둔다.
    public void DrawPage(eDrinkTempType temp, IReadOnlyList<int> sequence, float pour)
    {
        bool isHot = temp == eDrinkTempType.Hot;
        mTextTemp.SetTextEx(isHot ? "HOT" : "ICE");
        mTextTemp.color = isHot ? HOT_LABEL_COLOR : ICE_LABEL_COLOR;

        mDistinct.Clear();
        mCounts.Clear();
        foreach (int tid in sequence)
        {
            if (!mCounts.TryGetValue(tid, out int count))
                mDistinct.Add(tid);
            mCounts[tid] = count + 1;
        }
        int last = sequence.Count > 0 ? sequence[sequence.Count - 1] : 0;

        mEmptyRoot.SetActive(mDistinct.Count == 0);
        mDoodle.SetActive(mDistinct.Count < DOODLE_MAX_LINES);
        HidePens();
        for (int i = 0; i < mLines.Count; i++)
            DrawLine(i, i < mDistinct.Count ? mDistinct[i] : 0, last, pour);
    }

    public void SetMessage(string message, bool isTried)
    {
        mTextMessage.SetTextEx(message);
        mTriedStamp.SetActive(isTried);
    }

    // 다음 DrawPage에서 모든 줄의 재료 이름을 다시 설정한다(언어 변경용).
    public void InvalidateLines() => System.Array.Clear(mLineTids, 0, mLineTids.Length);

    private void DrawLine(int index, int tid, int last, float pour)
    {
        var line = mLines[index];
        line.gameObject.SetActive(tid != 0);
        if (mLineTids[index] != tid)
        {
            mLineTids[index] = tid;
            if (tid != 0)
                line.SetIngredient(tid);
        }
        if (tid == 0)
            return;

        int count = mCounts[tid];
        float progress = tid == last ? pour : 1f;
        bool isRepeat = count > 1;
        bool isErasing = isRepeat && progress < ERASE_UNTIL;
        float nameReveal = isRepeat ? 1f : Mathf.Min(1f, progress * 1.45f);
        float countReveal = isRepeat ? Mathf.Max(0f, (progress - ERASE_UNTIL) / (1f - ERASE_UNTIL)) : Mathf.Max(0f, (progress - 0.69f) / 0.31f);
        line.SetState(nameReveal, count, countReveal, isErasing ? count - 1 : 0, isErasing ? 1f - progress / ERASE_UNTIL : 0f);
        if (progress >= 1f)
            return;

        float x = isErasing ? line.GetCountEndX(1f) : isRepeat || countReveal > 0f ? line.GetCountEndX(countReveal) : line.GetNameEndX(nameReveal);
        ShowPen(isErasing ? mEraser : mPencil, new Vector2(x, LINE_FIRST_Y + LINE_GAP * index - 4f));
    }

    private static void ShowPen(RectTransform pen, Vector2 point)
    {
        pen.gameObject.SetActive(true);
        float bob = Mathf.Sin(Time.unscaledTime * PEN_BOB_SPEED) * PEN_BOB;
        pen.anchoredPosition = new Vector2(Mathf.Round(point.x + bob), Mathf.Round(-point.y + bob));
    }

    private void HidePens()
    {
        mPencil.gameObject.SetActive(false);
        mEraser.gameObject.SetActive(false);
    }
}
