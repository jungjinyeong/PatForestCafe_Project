using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Extension;

// 레시피 연구 노트(웹 시안 page/study의 그림 부분). 모든 좌표는 원본 400×460 노트 좌표(좌상단 원점, y-아래).
// mPage는 400×460, 자식은 좌상단 앵커로 배치한다. 시퀀스(언제 무엇을 그릴지)는 UIRecipeLabStage가 정한다.
public class UIRecipeNote : MonoBehaviour
{
    private const int MAX_LINES = RecipeLabModel.MAX_INPUT_COUNT;
    private const float LINE_X = 28f;
    private const float LINE_COLUMN_GAP = 182f;
    private const float LINE_FIRST_Y = 90f;
    private const float LINE_GAP = 34f;

    // 화살표 시작점은 재료 줄 수만큼 34씩 내려간다(원본 경로는 첫 줄 기준).
    private const float ARROW_ROW_STEP = 34f;

    private const float PEN_ANGLE_RAD = 0.55f;
    private const float PEN_BOB = 4f;

    // 모이는 연출: 재료 아이콘이 노트 중앙으로(웹 study).
    private static readonly Vector2 GATHER_TARGET = new(174f, 325f);
    private const float GATHER_DELAY = 0.049f;

    // 튀어나오는 음료/연기·반짝임(웹 study).
    private static readonly Vector2 BURST_CENTER = new(200f, 339f);
    private const float BURST_DRINK_SIZE = 245f;
    private const int BURST_PARTICLES = 14;

    private static readonly Color HOT_LABEL_COLOR = new Color32(0xB5, 0x4C, 0x32, 0xFF);
    private static readonly Color ICE_LABEL_COLOR = new Color32(0x33, 0x7B, 0x91, 0xFF);
    private static readonly Color MARK_STROKE_COLOR = new Color32(0xB5, 0x52, 0x3C, 0xFF);
    private static readonly Color SKETCH_STROKE_COLOR = new Color32(0x5E, 0x52, 0x4B, 0xFF);

    [SerializeField] private RectTransform mPage;

    [Header("Page")]
    [SerializeField] private TextMeshProUGUI mTextTemp;
    [SerializeField] private GameObject mEmptyRoot;          // "오늘의 재료를 골라 보세요"
    [SerializeField] private GameObject mQuestionRoot;       // 아래쪽 한 줄 자리(연구 중에는 숨김)
    [SerializeField] private TextMeshProUGUI mTextQuestion;  // "어떤 맛일까…" / "전에 해 봤어요" / 이미 아는 음료 이름
    [SerializeField] private UIRecipeNoteLine mLineTemplate;
    [SerializeField] private RectTransform mLineRoot;
    [SerializeField] private RectTransform mPencil;

    [Header("Sketch (원본 400×460 좌표 SVG 경로)")]
    [SerializeField] private UISketchStroke mStrokeTemplate;
    [SerializeField, TextArea] private string mPathCircle = "M171 77 C180 111 22 120 24 86 S167 58 172 82";
    [SerializeField, TextArea] private string mPathArrow = "M110 99 Q91 292 144 303 l-12 -16 m12 16 l-22 1";
    [SerializeField, TextArea] private string mPathHotCup = "M131 314 Q195 294 255 314 Q207 336 131 314 L141 396 Q197 421 246 396 L255 314 M254 330 C315 306 296 390 249 378 M169 295 q-15 -11 1 -25 M207 290 q-16 -12 1 -26";
    [SerializeField, TextArea] private string mPathIceCup = "M147 279 Q205 263 251 279 Q207 297 147 279 L160 422 Q205 438 238 422 L251 279 M165 303 l26 -4 4 25 -24 5 Z M215 300 l23 8 -9 22 -22 -7 Z";
    [SerializeField, TextArea] private string mPathDetails = "M154 348 Q205 363 244 345 M161 385 Q192 397 239 385 M273 280 l10 -21 M288 292 l21 -9";
    [SerializeField, TextArea] private string mPathWhip = "M147 290 Q121 273 166 264 Q159 249 196 239 Q196 255 224 258 Q256 265 247 284";

    [Header("Gather / Burst / Stamp")]
    [SerializeField] private Image mGatherTemplate;
    [SerializeField] private RawImage mBurstDrink;
    [SerializeField] private Image mPuffTemplate;
    [SerializeField] private Sprite mPuffSprite;
    [SerializeField] private Sprite mSparkSprite;
    [SerializeField] private RectTransform mStamp;
    [SerializeField] private Image mStampFrame;
    [SerializeField] private TextMeshProUGUI mTextStamp;
    [SerializeField] private Color mStampSuccessColor = new Color32(0xB5, 0x41, 0x30, 0xFF);
    [SerializeField] private Color mStampFailColor = new Color32(0x6B, 0x5A, 0x52, 0xFF);

    private readonly List<UIRecipeNoteLine> mLines = new();
    private readonly List<UISketchStroke> mStrokes = new();
    private readonly List<SvgPathPolyline> mSketchPaths = new();
    private readonly List<Image> mGatherItems = new();
    private readonly List<Image> mPuffs = new();
    private readonly List<int> mDistinct = new();
    private readonly Dictionary<int, int> mCounts = new();
    private readonly int[] mLineTids = new int[MAX_LINES];

    private bool mIsInit;

    public RectTransform Page => mPage;
    public int SketchStrokeCount => mSketchPaths.Count;

    public void Init()
    {
        if (mIsInit) return;
        mIsInit = true;

        mLineTemplate.gameObject.SetActive(false);
        for (int i = 0; i < MAX_LINES; i++)
        {
            var line = Instantiate(mLineTemplate, mLineRoot);
            line.name = $"Line_{i}";
            line.Place(LINE_X + (i % 2) * LINE_COLUMN_GAP, LINE_FIRST_Y + LINE_GAP * (i / 2));
            line.gameObject.SetActive(false);
            mLines.Add(line);
        }

        mStrokeTemplate.gameObject.SetActive(false);
        mGatherTemplate.gameObject.SetActive(false);
        mPuffTemplate.gameObject.SetActive(false);
        for (int i = 0; i < BURST_PARTICLES; i++)
        {
            var puff = Instantiate(mPuffTemplate, mPuffTemplate.transform.parent);
            puff.sprite = i % 3 == 0 ? mSparkSprite : mPuffSprite;
            puff.gameObject.SetActive(false);
            mPuffs.Add(puff);
        }

        ClearStudy();
    }

    #region Page

    // 노트 한 장(웹 page(p)). pour = 마지막 재료 기록 진행률(1 = 정지 상태). 기록 중이면 연필을 끝에 둔다.
    public void DrawPage(CTable.eDrinkTempType temp, IReadOnlyList<int> sequence, float pour, bool studying)
    {
        bool hot = temp == CTable.eDrinkTempType.Hot;
        mTextTemp.SetTextEx(hot ? "HOT" : "ICE");
        mTextTemp.color = hot ? HOT_LABEL_COLOR : ICE_LABEL_COLOR;

        mDistinct.Clear();
        mCounts.Clear();
        int last = 0;
        if (sequence != null)
        {
            foreach (int tid in sequence)
            {
                if (!mCounts.ContainsKey(tid)) mDistinct.Add(tid);
                mCounts.TryGetValue(tid, out int c);
                mCounts[tid] = c + 1;
            }
            if (sequence.Count > 0) last = sequence[sequence.Count - 1];
        }

        mEmptyRoot.SetActive(mDistinct.Count == 0);
        mQuestionRoot.SetActive(!studying);

        Vector2? tip = null;
        for (int i = 0; i < mLines.Count; i++)
        {
            var line = mLines[i];
            if (i >= mDistinct.Count)
            {
                line.gameObject.SetActive(false);
                mLineTids[i] = 0;
                continue;
            }

            int id = mDistinct[i];
            int n = mCounts[id];
            float k = id == last ? pour : 1f;

            if (!line.gameObject.activeSelf || mLineTids[i] != id)
            {
                mLineTids[i] = id;
                line.SetIngredient(id);
                line.gameObject.SetActive(true);
            }

            float nameReveal = n > 1 ? 1f : Mathf.Min(1f, k * 1.45f);
            float countReveal = n > 1 ? Mathf.Max(0f, (k - 0.35f) / 0.65f) : Mathf.Max(0f, (k - 0.69f) / 0.31f);
            bool erasing = n > 1 && k < 0.35f;
            line.SetState(nameReveal, n, countReveal, erasing ? n - 1 : 0, erasing ? 1f - k / 0.35f : 0f);

            if (k < 1f)
            {
                float baseline = LINE_FIRST_Y + LINE_GAP * (i / 2);
                float x = n > 1 || countReveal > 0f ? line.GetCountEndX(countReveal) : line.GetNameEndX(nameReveal);
                tip = new Vector2(x, baseline);
            }
        }

        if (tip.HasValue) ShowPencil(tip.Value);
        else HidePencil();
    }

    public void SetMessage(string message) => mTextQuestion.SetTextEx(message);

    // 다음 DrawPage에서 모든 줄의 재료 이름을 다시 설정한다(언어 변경용).
    public void InvalidateLines()
    {
        System.Array.Clear(mLineTids, 0, mLineTids.Length);
    }

    public void ShowPencil(Vector2 notePoint)
    {
        mPencil.gameObject.SetActive(true);
        // 웹: rotate(.55) 후 펜 축 방향으로 사인 흔들림. 노트 좌표(y-아래) → 로컬(y-위).
        float bob = Mathf.Sin(Time.unscaledTime * 1000f / 16f) * PEN_BOB;
        var offset = new Vector2(-Mathf.Sin(PEN_ANGLE_RAD) * bob, Mathf.Cos(PEN_ANGLE_RAD) * bob);
        mPencil.anchoredPosition = ToLocal(notePoint + offset);
        mPencil.localRotation = Quaternion.Euler(0f, 0f, -PEN_ANGLE_RAD * Mathf.Rad2Deg);
    }

    public void HidePencil()
    {
        mPencil.gameObject.SetActive(false);
    }

    #endregion

    #region Study

    public void ClearStudy()
    {
        foreach (var stroke in mStrokes) stroke.gameObject.SetActive(false);
        foreach (var item in mGatherItems) item.gameObject.SetActive(false);
        foreach (var puff in mPuffs) puff.gameObject.SetActive(false);
        mBurstDrink.gameObject.SetActive(false);
        mStamp.gameObject.SetActive(false);
    }

    // 동그라미 → 화살표 → 컵 본체 → 디테일 → (휘핑). 화살표 시작점은 재료 줄 수에 맞춘다.
    public void PrepareSketch(bool hot, int distinctCount, bool hasWhip)
    {
        mSketchPaths.Clear();
        mSketchPaths.Add(SvgPathPolyline.Parse(mPathCircle));
        mSketchPaths.Add(SvgPathPolyline.Parse(ShiftFirstPoint(mPathArrow, ARROW_ROW_STEP * Mathf.Max(0, (distinctCount - 1) / 2))));
        mSketchPaths.Add(SvgPathPolyline.Parse(hot ? mPathHotCup : mPathIceCup));
        mSketchPaths.Add(SvgPathPolyline.Parse(mPathDetails));
        if (hasWhip) mSketchPaths.Add(SvgPathPolyline.Parse(mPathWhip));

        while (mStrokes.Count < mSketchPaths.Count)
            mStrokes.Add(Instantiate(mStrokeTemplate, mStrokeTemplate.transform.parent));

        for (int i = 0; i < mStrokes.Count; i++)
        {
            bool used = i < mSketchPaths.Count;
            mStrokes[i].gameObject.SetActive(used);
            if (used) mStrokes[i].Set(mSketchPaths[i], i < 2 ? MARK_STROKE_COLOR : SKETCH_STROKE_COLOR, 0f);
        }
    }

    // index번째 획을 progress만큼 그리고 연필을 그 끝에 둔다.
    public void DrawSketch(int index, float progress)
    {
        if (index < 0 || index >= mSketchPaths.Count) return;

        mStrokes[index].SetProgress(progress);
        ShowPencil(mSketchPaths[index].GetPoint(progress));
    }

    // 재료 아이콘을 줄 위치에서 노트 중앙으로 모은다(투입 순서대로 조금씩 늦게 출발).
    public void DrawGather(IReadOnlyList<int> sequence, float p)
    {
        HidePencil();
        while (mGatherItems.Count < sequence.Count)
            mGatherItems.Add(Instantiate(mGatherTemplate, mGatherTemplate.transform.parent));

        for (int i = 0; i < mGatherItems.Count; i++)
        {
            var item = mGatherItems[i];
            if (i >= sequence.Count)
            {
                item.gameObject.SetActive(false);
                continue;
            }

            float k = Mathf.Max(0f, (p - i * GATHER_DELAY) / (1f - i * GATHER_DELAY));
            if (k >= 1f)
            {
                item.gameObject.SetActive(false);
                continue;
            }

            if (!item.gameObject.activeSelf)
            {
                var row = GameInstance.Table.Get<CTable.IngredientRow>(sequence[i]);
                item.SetSpriteEx(row?.Atlas, row?.Icon);
                item.gameObject.SetActive(item.sprite != null);
            }

            // 웹: x = (30 + i%2*280)(1-k) + 174k, y = 55 + 270k² (아이콘 좌상단 기준).
            float x = (30f + (i % 2) * 280f) * (1f - k) + GATHER_TARGET.x * k;
            float y = 55f + (GATHER_TARGET.y - 55f) * k * k;
            item.rectTransform.anchoredPosition = ToLocal(new Vector2(x, y));
        }
    }

    // 완성 음료(DrinkPortrait 그림)가 오버슈트하며 커지고 연기·반짝임이 퍼진다. drink == null이면 연기만(빗나감).
    public void DrawBurst(Sprite drink, float p)
    {
        foreach (var item in mGatherItems) item.gameObject.SetActive(false);

        bool showDrink = drink != null;
        mBurstDrink.gameObject.SetActive(showDrink);
        if (showDrink)
        {
            mBurstDrink.SetSpriteEx(drink);
            float w = BURST_DRINK_SIZE * Mathf.Min(1f, p * 3f) * (1f + 0.18f * Mathf.Sin(p * 8f) * (1f - p));
            mBurstDrink.rectTransform.sizeDelta = new Vector2(w, w);
            mBurstDrink.rectTransform.anchoredPosition = ToLocal(BURST_CENTER);
        }

        for (int i = 0; i < mPuffs.Count; i++)
        {
            var puff = mPuffs[i];
            float size = 78f * (1f - p);
            puff.gameObject.SetActive(size > 0.5f);
            float a = i * 2.4f;
            var center = new Vector2(BURST_CENTER.x + 155f * p * Mathf.Cos(a), BURST_CENTER.y - 4f + 108f * p * Mathf.Sin(a));
            puff.rectTransform.anchoredPosition = ToLocal(center);
            puff.rectTransform.sizeDelta = new Vector2(size, size);
        }
    }

    public void ShowStamp(bool success, float punch)
    {
        foreach (var puff in mPuffs) puff.gameObject.SetActive(false);

        mStamp.gameObject.SetActive(true);
        var color = success ? mStampSuccessColor : mStampFailColor;
        mStampFrame.color = color;
        mTextStamp.color = color;
        mTextStamp.SetTextEx(Localize.Get(success ? "RecipeLab_StampSuccess" : "RecipeLab_StampFail"));
        mStamp.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, punch);
    }

    #endregion

    // 원본 노트 좌표 → mPage 로컬(좌상단 앵커 자식의 anchoredPosition).
    public static Vector2 ToLocal(Vector2 notePoint) => new(notePoint.x, -notePoint.y);

    // "M110 99 ..."의 첫 좌표 y만 dy만큼 옮긴다.
    private static string ShiftFirstPoint(string path, float dy)
    {
        if (dy == 0f || string.IsNullOrEmpty(path)) return path;

        var parts = path.Split(new[] { ' ' }, 3);
        if (parts.Length < 3 || !float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y))
            return path;

        return parts[0] + " " + (y + dy).ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + parts[2];
    }
}
