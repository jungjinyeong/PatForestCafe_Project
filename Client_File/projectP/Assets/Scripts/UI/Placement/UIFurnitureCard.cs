using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UniRx;
using Extension;

// 배치 화면 아래 트레이(UIPlacementTray)의 가구 카드 한 칸(프리팹 UI_FurnitureCard).
// 그림·이름·수량(보관 ×N / 이미 산 타일·벽지 "보유" / 그 밖에는 가격). 들고 있는 가구는 체크, 살 수 없으면(골드 부족) 잠금.
public class UIFurnitureCard : UIScrollRow<UIScrollFurnitureData>
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private Image mIcon;
    [SerializeField] private TextMeshProUGUI mName;
    [SerializeField] private TextMeshProUGUI mCount;
    [Tooltip("선택(들고 있는) 표시: 테두리·체크")]
    [SerializeField] private GameObject mSelectedMark;
    [Tooltip("잠금 표시: 어두운 덮개·자물쇠")]
    [SerializeField] private GameObject mLockedMark;

    public UIScrollFurnitureData CurrentData { get; private set; }

    private void Awake()
    {
        mButton.OnSubscribeOnClick(Select).AddTo(this);
    }

    protected override void OnSetData(UIScrollFurnitureData data)
    {
        CurrentData = data;
        if (data == null) return;

        var icon = GameInstance.Model.Placement.GetFurnitureIcon(data.Tid, data.IsSub);
        mIcon.sprite = icon;
        mIcon.preserveAspect = true;
        mIcon.enabled = icon != null;

        mName.SetTextEx(data.Name);
        if (data.IsUnlimitedUnlocked)
            mCount.SetTextEx("보유");
        else
            mCount.SetTextEx(data.StoredCount > 0 ? $"×{data.StoredCount}" : $"{data.Price:N0}G");

        var selected = GameInstance.Model.Placement.Selected.Value;
        if (mSelectedMark != null)
            mSelectedMark.SetActive(selected.IsValid && selected.Tid == data.Tid && selected.IsSub == data.IsSub);
        if (mLockedMark != null)
            mLockedMark.SetActive(data.IsLocked);
    }
}
