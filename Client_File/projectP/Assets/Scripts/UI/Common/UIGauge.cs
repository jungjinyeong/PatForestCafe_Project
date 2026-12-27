using UnityEngine;

// 가로 막대. 채운 부분의 폭을 도트 단위로 바꾼다(Image Filled와 달리 테두리 그림이 잘리지 않는다).
public class UIGauge : MonoBehaviour
{
    [Tooltip("왼쪽에 붙은 채움 그림. 폭만 바뀐다.")]
    [SerializeField] private RectTransform mFill;
    [Tooltip("다 찼을 때의 폭.")]
    [SerializeField] private float mFullWidth = 100f;

    public void SetRatio(float ratio)
    {
        float width = Mathf.Round(mFullWidth * Mathf.Clamp01(ratio));
        mFill.gameObject.SetActive(width > 0f);
        mFill.sizeDelta = new Vector2(width, mFill.sizeDelta.y);
    }
}
