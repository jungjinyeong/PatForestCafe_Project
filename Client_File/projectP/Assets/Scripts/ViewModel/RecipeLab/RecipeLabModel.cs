using System.Collections.Generic;
using CTable;

// 레시피 연구 화면에서 고르고 있는 것(저장하지 않음): 온도와 담은 재료. 만들기 전에는 창고가 줄지 않는다.
public partial class RecipeLabModel
{
    // 한 번에 담는 수. 레시피의 재료는 얼음을 빼고 많아야 4개다.
    public const int MAX_INPUT_COUNT = 6;
    // 같은 재료를 담는 수.
    public const int MAX_SAME_COUNT = 2;
    // 컵에 크림을 얹고 노트 그림에 휘핑을 더하는 재료.
    public const int WHIPPED_CREAM_TID = 100022;

    public eDrinkTempType Temp { get; private set; } = eDrinkTempType.Hot;

    // 담은 재료 Tid(순서·중복 보존). 컵의 층과 노트 줄의 순서다.
    private readonly List<int> mSequence = new List<int>();
    public IReadOnlyList<int> Sequence => mSequence;
}

// 재료를 눌렀을 때 일어난 일.
public enum eRecipeLabInput
{
    Added,
    Removed,
    Full,       // 컵이 가득 참
    NoStock,    // 창고에 없음
}

// 노트에 적히는 한 줄.
public enum eRecipeLabNote
{
    Empty,
    New,        // 처음 해 보는 조합
    Tried,      // 전에 해 본 조합
    Known,      // 이미 아는 음료
}

public class RecipeLabResult
{
    // 새로 찾은 음료. 0이면 빗나감.
    public int DrinkTid;
    // 빗나갔을 때의 힌트 한 줄과 돌려받은 재료.
    public string Hint;
    public readonly List<int> ReturnedTids = new List<int>();
}
