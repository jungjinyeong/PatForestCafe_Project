using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Extension;
using UniRx;

public class UIScrollDrinkIngredientData
{
    public int Tid;
    public string Name;
    // 보유 수량 - 이미 슬롯에 넣어 예약된 수량.
    public int RemainCount;
    // 무한 재료(DrinkIngredientRow.IsInfinite — 물·원두 등)는 보유 수량과 무관하게 고를 수 있고 소모되지 않는다.
    public bool IsInfinite;

    public bool CanPick => IsInfinite || RemainCount > 0;
}

// 커피머신 재료 선택 모달(UIDrinkIngredientPicker)의 재료 1칸.
public class UIScrollDrinkIngredient : UIScrollRow<UIScrollDrinkIngredientData>
{
    [SerializeField] private TextMeshProUGUI mName;
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private Image mImgIcon;
    [SerializeField] private TextMeshProUGUI mTextCount;
    [SerializeField] private TextMeshProUGUI mTextDesc;
    [SerializeField] private TextMeshProUGUI mTextTags;

    public UIScrollDrinkIngredientData CurrentData { get; private set; }

    private void Awake()
    {
        mButton.OnSubscribeOnClick(Select).AddTo(this);
    }

    protected override void OnSetData(UIScrollDrinkIngredientData data)
    {
        CurrentData = data;
        if (data == null) return;

        var row = GameInstance.Table.Get<CTable.DrinkIngredientRow>(data.Tid);

        mButton.interactable = data.CanPick;
        mImgIcon.SetSpriteEx(row?.Atlas, row?.Icon);

        string countText = data.IsInfinite
            ? Localize.Get("Common_Unlimited")
            : Localize.Format("Common_CountPiece", data.RemainCount);

        // mTextCount가 연결되지 않은 기존 행 프리팹은 이름 옆에 수량을 붙여 보여준다.
        if (mTextCount != null)
        {
            mName.SetTextEx(data.Name);
            mTextCount.SetTextEx(countText);
        }
        else
        {
            mName.SetTextEx($"{data.Name} ({countText})");
        }

        mTextDesc.SetTextEx(row?.Desc ?? string.Empty);
        mTextTags.SetTextEx(row != null ? LocalizeTag.JoinTags(row.GetTags()) : string.Empty);
    }
}
