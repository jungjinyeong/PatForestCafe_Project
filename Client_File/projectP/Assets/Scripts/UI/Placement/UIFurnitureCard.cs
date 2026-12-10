using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UniRx;
using Extension;

// 배치 화면 아래 트레이(UIPlacementTray)의 가구 카드 한 칸(프리팹 UI_FurnitureCard).
// 그림(색별)·이름·수량(보관 ×N / 이미 산 타일·벽지 "보유")·색 스와치(색 목록이 있는 가구만). 들고 있는 가구는 체크.
// 가구 구매는 상점가에서만 하므로 가격·잠금 표시는 없다.
public class UIFurnitureCard : UIScrollRow<UIScrollFurnitureData>
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private Image mIcon;
    [SerializeField] private TextMeshProUGUI mName;
    [SerializeField] private TextMeshProUGUI mCount;
    [Tooltip("선택(들고 있는) 표시: 테두리·체크")]
    [SerializeField] private GameObject mSelectedMark;
    [Tooltip("색 스와치 점(선택). 색 목록이 있는 가구만 보인다.")]
    [SerializeField] private Image mColorSwatch;

    public UIScrollFurnitureData CurrentData { get; private set; }

    private void Awake()
    {
        mButton.OnSubscribeOnClick(Select).AddTo(this);
    }

    protected override void OnSetData(UIScrollFurnitureData data)
    {
        CurrentData = data;
        if (data == null) return;

        var placement = GameInstance.Model.Placement;
        var icon = placement.GetFurnitureIcon(data.Tid, data.IsSub, data.ColorIndex);
        mIcon.sprite = icon;
        mIcon.preserveAspect = true;
        mIcon.enabled = icon != null;

        mName.SetTextEx(data.Name);
        mCount.SetTextEx(data.IsUnlimitedUnlocked ? Localize.Get("Placement_Owned") : $"×{data.StoredCount}");

        if (mColorSwatch != null)
        {
            var visual = placement.GetFurnitureVisual(data.Tid, data.IsSub);
            bool hasColors = visual != null && visual.HasColorVariants;
            mColorSwatch.gameObject.SetActive(hasColors);
            if (hasColors)
                mColorSwatch.color = visual.GetSwatch(data.ColorIndex);
        }

        var selected = placement.Selected.Value;
        if (mSelectedMark != null)
            mSelectedMark.SetActive(selected.IsValid && selected.Tid == data.Tid && selected.IsSub == data.IsSub && selected.ColorIndex == data.ColorIndex);
    }
}
