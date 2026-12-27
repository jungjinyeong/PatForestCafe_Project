using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using CTable;
using TMPro;
using UnityEngine;
using Extension;

// 연구 결과를 적는 그림일기(rlab_diary, 430×496). 위쪽에 컵과 재료를 그리고, 아래 칸에 한 글자씩 적은 뒤 도장을 찍는다.
// 언제 무엇을 그릴지는 UIRecipeLabStage가 정한다.
public class UIRecipeDiary : MonoBehaviour
{
    // 글자 칸: 한 줄 13칸, 칸 하나 30.08. 한글은 한 칸, 영문·숫자·문장 부호는 반 칸을 쓴다.
    private const int HALF_CELLS = 26;
    private const float HALF_CELL_WIDTH = 15.04f;
    private const float PENCIL_ZIGZAG = 9f;

    [SerializeField] private RectTransform mPanel;
    [SerializeField] private TextMeshProUGUI mTextDate;

    [Header("Picture")]
    [Tooltip("컵을 위에서부터 드러내는 마스크.")]
    [SerializeField] private RectTransform mCupMask;
    [SerializeField] private UIRecipeCupPainter mCup;
    [SerializeField] private UIPixelIcon[] mIngredients;

    [Header("Text")]
    [Tooltip("글자 칸 한 줄에 하나씩.")]
    [SerializeField] private TextMeshProUGUI[] mRows;
    [SerializeField] private RectTransform mPencil;

    [Header("Stamp")]
    [SerializeField] private RectTransform mStampGood;
    [SerializeField] private RectTransform mStampRetry;

    private readonly List<int> mRowLengths = new List<int>();
    private float mCupHeight;
    private Vector2 mHome;
    private int mIngredientCount;

    // 적을 글자 수(빈칸 포함).
    public int TextLength => mRowLengths.Sum();

    public void Init()
    {
        mCupHeight = mCupMask.sizeDelta.y;
        mHome = mPanel.anchoredPosition;
    }

    // 빈 일기장에 이번 연구를 준비한다. drinkTid가 0이면 빗나간 연구다.
    public void Prepare(eDrinkTempType temp, IReadOnlyList<int> sequence, int drinkTid)
    {
        mTextDate.SetTextEx(GameInstance.Model.Business.GetDateText());
        mCup.Draw(temp == eDrinkTempType.Hot, sequence, isFinal: true);

        var tids = sequence.Distinct().ToList();
        mIngredientCount = Mathf.Min(tids.Count, mIngredients.Length);
        for (int i = 0; i < mIngredientCount; i++)
            mIngredients[i].Set(RecipeLabIcons.GetMedium(tids[i]));

        string names = string.Join(", ", tids.Select(tid => RecipeLabModel.GetShortName(GameInstance.Table.Get<IngredientRow>(tid))));
        WriteRows(drinkTid != 0
            ? Localize.Format("RecipeLab_DiaryFound", names, GameInstance.Model.Drink.GetName(drinkTid))
            : Localize.Format("RecipeLab_DiaryMiss", names));

        mStampGood.gameObject.SetActive(false);
        mStampRetry.gameObject.SetActive(false);
        DrawPicture(0f);
        DrawText(0f);
        mPencil.gameObject.SetActive(false);
    }

    // 화면 아래에서 올라온다.
    public void SetEntrance(float progress)
    {
        float left = (1f - progress) * (1f - progress);
        mPanel.anchoredPosition = mHome + Vector2.down * Mathf.Round(left * Screen.height);
    }

    public void DrawPicture(float progress)
    {
        float height = Mathf.Round(mCupHeight * progress);
        mCupMask.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        for (int i = 0; i < mIngredients.Length; i++)
            mIngredients[i].gameObject.SetActive(i < mIngredientCount && progress >= (i + 1f) / (mIngredientCount + 1f));

        float x = mCupMask.anchoredPosition.x + mCupMask.sizeDelta.x * (0.5f + 0.4f * Mathf.Sin(progress * Mathf.PI * PENCIL_ZIGZAG));
        ShowPencil(new Vector2(x, mCupMask.anchoredPosition.y - height), progress < 1f);
    }

    public void DrawText(float progress)
    {
        int visible = Mathf.FloorToInt(TextLength * progress);
        for (int i = 0; i < mRows.Length; i++)
        {
            int length = i < mRowLengths.Count ? mRowLengths[i] : 0;
            int shown = Mathf.Clamp(visible, 0, length);
            mRows[i].maxVisibleCharacters = shown;
            if (visible >= 0 && visible < length)
            {
                var row = mRows[i].rectTransform;
                float x = shown < mRows[i].textInfo.characterCount ? mRows[i].textInfo.characterInfo[shown].origin - row.rect.xMin : 0f;
                ShowPencil(row.anchoredPosition + new Vector2(x + 10f, -row.sizeDelta.y + 6f), true);
            }
            visible -= length;
        }
        if (progress >= 1f)
            mPencil.gameObject.SetActive(false);
    }

    public void ShowStamp(bool isFound, float punch)
    {
        var stamp = isFound ? mStampGood : mStampRetry;
        stamp.gameObject.SetActive(true);
        stamp.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, punch);
    }

    private void ShowPencil(Vector2 point, bool isVisible)
    {
        mPencil.gameObject.SetActive(isVisible);
        mPencil.anchoredPosition = new Vector2(Mathf.Round(point.x), Mathf.Round(point.y));
    }

    #region 글자 칸

    // 원고지처럼 칸에 맞춰 줄을 나눈다. 영어 단어는 줄 끝에서 자르지 않는다.
    private void WriteRows(string text)
    {
        mRowLengths.Clear();
        var row = new StringBuilder();
        int used = 0, length = 0;

        void EndRow()
        {
            if (mRowLengths.Count < mRows.Length)
            {
                mRows[mRowLengths.Count].text = row.ToString();
                mRowLengths.Add(length);
            }
            row.Clear();
            used = length = 0;
        }

        void Append(char c, int width)
        {
            row.Append("<mspace=").Append((width * HALF_CELL_WIDTH).ToString("0.##", CultureInfo.InvariantCulture)).Append('>').Append(c).Append("</mspace>");
            used += width;
            length++;
        }

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == ' ' && used == 0)
                continue;
            int width = GetWidth(c);
            // 한글은 칸의 가운데에 오도록 반 칸이 남으면 비운다.
            if (width == 2 && used % 2 == 1)
                Append(' ', 1);

            // 앞 글자에 붙은 문장 부호는 줄 첫머리로 넘기지 않고 줄 끝에 걸친다.
            bool isHanging = char.IsPunctuation(c) && i > 0 && text[i - 1] != ' ';
            bool isWordStart = width == 1 && c != ' ' && (i == 0 || text[i - 1] == ' ');
            if (!isHanging && used > 0 && used + (isWordStart ? Mathf.Min(HALF_CELLS, GetWordWidth(text, i)) : width) > HALF_CELLS)
                EndRow();
            if (c != ' ' || used > 0)
                Append(c, width);
        }
        if (length > 0)
            EndRow();

        for (int i = 0; i < mRows.Length; i++)
        {
            if (i >= mRowLengths.Count)
                mRows[i].text = string.Empty;
            mRows[i].ForceMeshUpdate(true);
        }
    }

    private static int GetWidth(char c) => c < 0x1100 ? 1 : 2;

    private static int GetWordWidth(string text, int start)
    {
        int end = start;
        while (end < text.Length && text[end] != ' ' && GetWidth(text[end]) == 1)
            end++;
        return end - start;
    }

    #endregion
}
