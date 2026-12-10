using System.Collections.Generic;
using System.Linq;

// 테이블의 맛·속성 태그와 빵 재료 분류는 데이터 비교에 쓰여 한국어 값 그대로 둔다.
// 화면에 보여 줄 때만 여기서 로컬라이징 키(Tag_*, IngredientCategory_*)로 바꾼다. 키가 없는 값은 원문을 그대로 보여 준다.
public static class LocalizeTag
{
    private const string TAG_PREFIX = "Tag_";
    private const string CATEGORY_PREFIX = "IngredientCategory_";

    private static readonly Dictionary<string, string> TAG_IDS = new Dictionary<string, string>
    {
        { "고소함", "Nutty" }, { "기본", "Basic" }, { "깔끔함", "Clean" }, { "달콤함", "Sweet" },
        { "담백함", "Mild" }, { "든든함", "Filling" }, { "바삭함", "Crispy" }, { "부드러움", "Soft" },
        { "상큼함", "Zesty" }, { "식감", "Texture" }, { "신선함", "Fresh" }, { "쌉쌀함", "Bittersweet" },
        { "영양", "Nutritious" }, { "진한 단맛", "RichSweet" }, { "진함", "Rich" }, { "짭짤함", "Salty" },
        { "풍미", "Flavorful" }, { "향긋함", "Fragrant" }, { "떫은맛", "Astringent" }, { "시원함", "Cool" },
        { "쓴맛", "Bitter" }, { "진한 맛", "RichTaste" }, { "쫀득함", "Chewy" }, { "청량함", "Refreshing" },
        { "쫄깃함", "Springy" },
    };

    private static readonly Dictionary<string, string> CATEGORY_IDS = new Dictionary<string, string>
    {
        { "건포도", "Raisin" }, { "계란", "Egg" }, { "마늘", "Garlic" }, { "밀가루", "Flour" },
        { "버터", "Butter" }, { "설탕", "Sugar" }, { "소금", "Salt" }, { "시나몬", "Cinnamon" },
        { "우유", "Milk" }, { "초콜릿", "Chocolate" }, { "치즈", "Cheese" }, { "크림치즈", "CreamCheese" },
        { "팥앙금", "RedBean" },
    };

    public static string GetTagName(string tag) => Get(TAG_IDS, TAG_PREFIX, tag);

    public static string GetCategoryName(string category) => Get(CATEGORY_IDS, CATEGORY_PREFIX, category);

    // 태그 목록을 표시 이름으로 바꿔 구분자로 잇는다.
    public static string JoinTags(IEnumerable<string> tags, string separator = ", ")
    {
        return tags == null ? string.Empty : string.Join(separator, tags.Select(GetTagName));
    }

    private static string Get(Dictionary<string, string> ids, string prefix, string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        string id;
        return ids.TryGetValue(value, out id) ? Localize.Get(prefix + id, value) : value;
    }
}
