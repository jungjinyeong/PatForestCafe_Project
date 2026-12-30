using TMPro;
using UnityEngine;

// 말풍선의 아이콘 옆에 붙는 표시.
public enum eBadgeMark
{
    None,
    Bang,   // 느낌표: 멈춰서 할 일이 있다
    Star,   // 별: 눌러서 한 번 더 받는다
}

// 월드 오브젝트 위에 뜨는 작은 아이콘 말풍선(물음표, 부족한 재료와 느낌표, 편지, 수확할 재료 …).
// 프리팹(Datas/Graphic/World/Common/WorldBadge)을 Addressables로 불러 대상의 자식으로 붙인다.
public class WorldBadge : MonoBehaviour
{
    private const string ADDRESS = "World/WorldBadge";
    private const float PIXEL = 1f / 32f;
    // 말풍선 안쪽 여백(테두리 포함)과 아이콘 사이 간격, 꼬리 높이.
    private const float PADDING = 4f * PIXEL;
    private const float GAP = 1f * PIXEL;
    private const float TAIL = 3f * PIXEL;
    // 할 일이 있을 때의 노란 말풍선. 흰 그림에 이 색을 곱한다.
    private static readonly Color YELLOW = new Color32(0xFF, 0xDC, 0x72, 0xFF);

    [Tooltip("9칸으로 늘어나는 몸통.")]
    [SerializeField] private SpriteRenderer mBubble;
    [Tooltip("몸통 아래 가운데에 붙는 꼬리.")]
    [SerializeField] private SpriteRenderer mTail;
    [SerializeField] private SpriteRenderer mIcon;
    [SerializeField] private SpriteRenderer mMark;
    [SerializeField] private TextMeshPro mText;
    [Tooltip("말풍선을 눌러도 그 대상을 누른 것이 되도록 몸통과 같은 크기로 맞춘다(WorldPicker가 찾는다).")]
    [SerializeField] private BoxCollider2D mHitArea;

    private (Sprite icon, bool isYellow, eBadgeMark mark, string text) mShown;
    // 제자리(부모 기준). 여기서 위아래로 조금씩 떠다닌다.
    private Vector3 mPosition;

    public static WorldBadge Create(Transform parent, Vector3 offset)
    {
        var prefab = GameInstance.Resource.LoadSync<GameObject>(ADDRESS);
        if (prefab == null)
            return null;

        var badge = Instantiate(prefab, parent).GetComponent<WorldBadge>();
        badge.SetPosition(offset);
        badge.gameObject.SetActive(false);
        return badge;
    }

    // 대상이 Update에서 움직인 뒤에 자리를 맞춘다.
    private void LateUpdate() => ApplyPosition();

    public void SetPosition(Vector3 localPosition)
    {
        mPosition = localPosition;
        ApplyPosition();
    }

    // isYellow = 할 일이 있을 때의 노란 말풍선. text = 아이콘 옆 짧은 글자("+2").
    public void Show(Sprite icon, bool isYellow = false, eBadgeMark mark = eBadgeMark.None, string text = null)
    {
        if (!gameObject.activeSelf)
            gameObject.SetActive(true);
        // 매 프레임 불린다. 튜플의 Equals는 enum을 박싱하므로 하나씩 비교한다.
        if (mShown.icon == icon && mShown.isYellow == isYellow && mShown.mark == mark && mShown.text == text)
            return;
        mShown = (icon, isYellow, mark, text);

        mBubble.color = isYellow ? YELLOW : Color.white;
        mTail.color = mBubble.color;
        mIcon.sprite = icon;
        mMark.gameObject.SetActive(mark != eBadgeMark.None);
        mMark.sprite = mark == eBadgeMark.None ? null : GameIcons.Get(mark == eBadgeMark.Star ? "icon_star" : "world_bang");
        mText.gameObject.SetActive(!string.IsNullOrEmpty(text));
        mText.text = text;

        // 왼쪽부터 아이콘 → 표시 → 글자 순서로 늘어놓고 말풍선을 그 폭에 맞춘다.
        float iconWidth = icon != null ? icon.bounds.size.x : 0f;
        float markWidth = mMark.sprite != null ? mMark.sprite.bounds.size.x + GAP : 0f;
        float textWidth = mText.gameObject.activeSelf ? mText.GetPreferredValues(text).x + GAP : 0f;
        float height = Mathf.Max(icon != null ? icon.bounds.size.y : 0f, mMark.sprite != null ? mMark.sprite.bounds.size.y : 0f);
        float width = iconWidth + markWidth + textWidth;

        var size = new Vector2(Snap(width + PADDING * 2f), Snap(height + PADDING * 2f));
        mBubble.size = size;
        // 폭이 홀수 칸이면 중심이 아니라 왼쪽 끝을 도트에 맞춰야 테두리가 깨지지 않는다.
        float bubbleLeft = SnapDown(-size.x * 0.5f);
        mBubble.transform.localPosition = new Vector3(bubbleLeft + size.x * 0.5f, TAIL + size.y * 0.5f, 0f);
        float tailWidth = mTail.sprite.bounds.size.x;
        mTail.transform.localPosition = new Vector3(SnapDown(-tailWidth * 0.5f) + tailWidth * 0.5f, mTail.transform.localPosition.y, 0f);
        mHitArea.size = new Vector2(size.x, size.y + TAIL);
        mHitArea.offset = new Vector2(bubbleLeft + size.x * 0.5f, mHitArea.size.y * 0.5f);

        float left = bubbleLeft + PADDING;
        float centerY = TAIL + PADDING + height * 0.5f;
        PlaceSprite(mIcon, left, centerY);
        PlaceSprite(mMark, left + iconWidth + GAP, centerY);
        mText.transform.localPosition = new Vector3(SnapDown(left + iconWidth + markWidth + GAP) + (textWidth - GAP) * 0.5f, Snap(centerY), 0f);
    }

    public void Hide()
    {
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }

    // 프리팹마다 띄우는 높이가 다르고 캐릭터는 도트 사이로도 움직이므로, 월드 자리를 도트 격자에 맞춘다.
    private void ApplyPosition()
    {
        var parent = transform.parent;
        var position = parent != null ? parent.TransformPoint(mPosition) : mPosition;
        transform.position = new Vector3(Snap(position.x), Snap(position.y) + WorldMotion.Float(), position.z);
    }

    // 그림의 왼쪽 아래 모서리를 도트 격자에 맞춰 놓는다.
    private static void PlaceSprite(SpriteRenderer renderer, float left, float centerY)
    {
        if (renderer.sprite == null)
            return;
        var bounds = renderer.sprite.bounds;
        renderer.transform.localPosition = new Vector3(SnapDown(left) - bounds.min.x, SnapDown(centerY - bounds.size.y * 0.5f) - bounds.min.y, 0f);
    }

    private static float SnapDown(float value) => Mathf.Floor(value / PIXEL + 0.001f) * PIXEL;
    private static float Snap(float value) => Mathf.Round(value / PIXEL) * PIXEL;
}
