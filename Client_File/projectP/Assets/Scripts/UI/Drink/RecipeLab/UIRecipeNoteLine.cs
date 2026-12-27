using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Extension;

// 연구 노트 재료 한 줄: 아이콘 + 이름 + ×수량. 글씨는 RectMask2D 폭을 늘려 왼쪽부터 써 내려가듯 드러낸다.
// 중복 투입 시 기존 숫자(mOldCount)를 지우고 새 숫자를 다시 쓴다.
public class UIRecipeNoteLine : MonoBehaviour
{
    [SerializeField] private Image mIcon;
    [SerializeField] private RectTransform mNameMask;
    [SerializeField] private TextMeshProUGUI mName;
    [SerializeField] private RectTransform mCountMask;
    [SerializeField] private TextMeshProUGUI mCount;
    [SerializeField] private TextMeshProUGUI mOldCount;

    private RectTransform mRect;
    private float mNameWidth;
    private float mCountWidth;
    private int mShownCount = -1;

    public RectTransform Rect => mRect != null ? mRect : (mRect = (RectTransform)transform);

    // 노트 원점(좌상단) 기준 줄 위치(웹 좌표: x, 기준선 y).
    public void Place(float x, float baselineY)
    {
        Rect.anchoredPosition = new Vector2(x, -baselineY);
    }

    public void SetIngredient(int ingredientTid)
    {
        var row = GameInstance.Table.Get<CTable.IngredientRow>(ingredientTid);
        mIcon.SetSpriteEx(row?.Atlas, row?.Icon);
        mName.SetTextEx(row != null ? RecipeLabModel.GetShortName(row) : ingredientTid.ToString());
        mNameWidth = mName.GetPreferredValues(mName.text).x;
    }

    // nameReveal/countReveal: 0~1 글씨 노출, oldCount>0이면 그 숫자를 oldAlpha로 겹쳐 그린다(지우는 중).
    public void SetState(float nameReveal, int count, float countReveal, int oldCount, float oldAlpha)
    {
        SetMaskWidth(mNameMask, mNameWidth * Mathf.Clamp01(nameReveal));

        if (mShownCount != count)
        {
            mShownCount = count;
            string countText = "×" + count;
            mCount.SetTextEx(countText);
            mCountWidth = mCount.GetPreferredValues(countText).x;
        }
        SetMaskWidth(mCountMask, mCountWidth * Mathf.Clamp01(countReveal));

        bool showOld = oldCount > 0 && oldAlpha > 0f;
        mOldCount.gameObject.SetActive(showOld);
        if (showOld)
        {
            mOldCount.SetTextEx("×" + oldCount);
            mOldCount.alpha = oldAlpha;
        }
    }

    // 연필 끝 위치(노트 좌표 x): 이름 또는 숫자를 쓰고 있는 끝.
    public float GetNameEndX(float nameReveal) => Rect.anchoredPosition.x + mNameMask.anchoredPosition.x + mNameWidth * Mathf.Clamp01(nameReveal);
    public float GetCountEndX(float countReveal) => Rect.anchoredPosition.x + mCountMask.anchoredPosition.x + mCountWidth * Mathf.Clamp01(countReveal);

    private static void SetMaskWidth(RectTransform mask, float width)
    {
        mask.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(0f, width) + (width > 0f ? 2f : 0f));
    }
}
