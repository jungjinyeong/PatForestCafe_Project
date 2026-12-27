using UnityEngine;
using UnityEngine.UI;

// 크기가 제각각인 도트 그림을 칸 안에 맞춰 보여 주는 Image. 정수 배로만 키우고, 칸보다 크면 1/2, 1/3로 줄여 도트가 뭉개지지 않게 한다.
[RequireComponent(typeof(Image))]
public class UIPixelIcon : MonoBehaviour
{
    // 아직 찾지 못했거나 없는 물건은 그림자로 보인다.
    private static readonly Color SHADOW = new Color32(0x4A, 0x33, 0x26, 0xFF);

    [SerializeField] private Image mImage;
    [Tooltip("그림이 들어갈 칸의 크기(캔버스 단위).")]
    [SerializeField] private Vector2 mBox = new Vector2(32f, 32f);
    [SerializeField] private int mMaxScale = 1;

    public void Set(Sprite sprite, bool isShadow = false)
    {
        mImage.sprite = sprite;
        mImage.enabled = sprite != null;
        if (sprite == null)
            return;

        mImage.color = isShadow ? SHADOW : Color.white;
        var size = sprite.rect.size;
        float fit = Mathf.Min(mBox.x / size.x, mBox.y / size.y);
        float scale = fit >= 1f ? Mathf.Min(Mathf.Floor(fit), mMaxScale) : 1f / Mathf.Ceil(1f / fit);
        mImage.rectTransform.sizeDelta = size * scale;
    }
}
