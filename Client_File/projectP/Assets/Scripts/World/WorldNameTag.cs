using TMPro;
using UnityEngine;

// 월드 오브젝트 아래에 늘 붙어 있는 작은 이름표("1번 젖소"). 누르는 것은 막지 않는다.
// 프리팹(Datas/Graphic/World/Common/WorldNameTag)을 Addressables로 불러 대상의 자식으로 붙인다.
public class WorldNameTag : MonoBehaviour
{
    private const string ADDRESS = "World/WorldNameTag";
    // 글자 좌우 여백과 이름표 높이(테두리 포함).
    private const float PADDING = 5f * WorldMotion.DOT;
    private const float HEIGHT = 16f * WorldMotion.DOT;

    [Tooltip("9칸으로 늘어나는 바탕.")]
    [SerializeField] private SpriteRenderer mPlate;
    [SerializeField] private TextMeshPro mText;

    public static WorldNameTag Create(Transform parent)
    {
        var prefab = GameInstance.Resource.LoadSync<GameObject>(ADDRESS);
        return prefab != null ? Instantiate(prefab, parent).GetComponent<WorldNameTag>() : null;
    }

    // 글자 폭에 맞춰 바탕을 늘린다. 폭은 짝수 칸으로 맞춰야 양쪽 테두리가 도트에 맞는다.
    public void SetText(string text)
    {
        mText.text = text;
        float width = mText.GetPreferredValues(text).x + PADDING * 2f;
        mPlate.size = new Vector2(Mathf.Ceil(width / (WorldMotion.DOT * 2f)) * WorldMotion.DOT * 2f, HEIGHT);
    }

    // 밭은 아랫줄 말풍선과의 사이가 좁아 그림에 바로 붙인다. bottom: 이름표를 달 그림의 아래 끝 가운데(부모 기준).
    public void SetPosition(Vector3 bottom)
    {
        float y = Mathf.Round((bottom.y - HEIGHT * 0.5f) / WorldMotion.DOT) * WorldMotion.DOT;
        transform.localPosition = new Vector3(Mathf.Round(bottom.x / WorldMotion.DOT) * WorldMotion.DOT, y, 0f);
    }
}
