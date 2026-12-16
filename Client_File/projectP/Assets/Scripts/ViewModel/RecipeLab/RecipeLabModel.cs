using System.Collections.Generic;

// 레시피 연구소 한 번의 연구 세션 상태(저장하지 않음). 온도 + 투입 순서(중복 포함).
// 발견 여부·소모는 RecipeBookModel / ItemModel / IngredientModel이 담당하고, 여기는 연구 화면의 입력만 들고 있는다.
public partial class RecipeLabModel
{
    public const int MAX_INPUT_COUNT = 9;

    // 휘핑크림(생크림). 컵에 크림을 얹고 노트 스케치에 휘핑 획을 추가하는 재료.
    public const int WHIPPED_CREAM_TID = 100022;

    public CTable.eDrinkTempType Temp { get; private set; } = CTable.eDrinkTempType.Hot;

    // 투입한 재료 Tid(순서·중복 보존). 투입 다시 보기와 컵 층 순서에 쓴다.
    private readonly List<int> mSequence = new();
    public IReadOnlyList<int> Sequence => mSequence;
}

public enum eRecipeLabOutcome
{
    None,
    Discovered,     // 아직 발견하지 않은 레시피와 일치
    AlreadyKnown,   // 이미 발견한 레시피와 일치
    NotFound,       // 일치하는 레시피 없음
}
