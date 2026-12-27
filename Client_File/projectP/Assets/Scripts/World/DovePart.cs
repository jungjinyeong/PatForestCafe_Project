using UnityEngine;
using UnityEngine.UI;

// 둘기 연출에 쓰는 그림 한 장(몸, 짐, 깃털, 하트 …). 월드에서는 SpriteRenderer, 화면에서는 Image로 그린다.
// 그림은 GameIconAtlas의 dove_ 그림이고, 자리는 부모 기준으로 한 칸 단위에 맞춘다.
public class DovePart : MonoBehaviour
{
    private SpriteRenderer mRenderer;
    private Image mImage;
    private float mUnit;

    // unit: 도트 한 칸의 크기(월드 1/32, 화면 1). 부모가 RectTransform이면 화면용으로 만든다.
    public static DovePart Create(Transform parent, string partName, float unit, int sortingOrder)
    {
        bool isUI = parent is RectTransform;
        var go = isUI ? new GameObject(partName, typeof(RectTransform)) : new GameObject(partName);
        go.transform.SetParent(parent, false);
        go.layer = parent.gameObject.layer;

        var part = go.AddComponent<DovePart>();
        part.mUnit = unit;
        if (isUI)
        {
            part.mImage = go.AddComponent<Image>();
            part.mImage.raycastTarget = false;
        }
        else
        {
            part.mRenderer = go.AddComponent<SpriteRenderer>();
            part.mRenderer.sortingOrder = sortingOrder;
        }
        go.SetActive(false);
        return part;
    }

    // 화면에서는 null.
    public SpriteRenderer Renderer => mRenderer;

    public void Show(string spriteName, Vector2 center, bool isFlipped = false) => Show(GameIcons.Get(spriteName), center, isFlipped);

    public void Show(Sprite sprite, Vector2 center, bool isFlipped = false)
    {
        if (sprite == null)
        {
            Hide();
            return;
        }

        if (mImage != null)
        {
            mImage.sprite = sprite;
            mImage.rectTransform.sizeDelta = sprite.rect.size;
        }
        else
        {
            mRenderer.sprite = sprite;
        }
        transform.localScale = new Vector3(isFlipped ? -1f : 1f, 1f, 1f);
        transform.localPosition = new Vector3(Snap(center.x), Snap(center.y), 0f);
        if (!gameObject.activeSelf)
            gameObject.SetActive(true);
    }

    public void Hide()
    {
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }

    private float Snap(float value) => Mathf.Round(value / mUnit) * mUnit;
}
