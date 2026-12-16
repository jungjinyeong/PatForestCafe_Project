using System;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;
using Extension;

// 레시피 연구소 하단 재료 버튼 1칸(아이콘 + 이름 + 투입 수량 뱃지). 누르면 바로 컵에 투입한다.
public class UIRecipeLabIngredientButton : MonoBehaviour
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private Image mIcon;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private GameObject mBadge;
    [SerializeField] private TextMeshProUGUI mTextBadge;

    public int Tid { get; private set; }

    public void Init(int ingredientTid, Action<int> onClick)
    {
        Tid = ingredientTid;
        mButton.OnSubscribeOnClick(() => onClick?.Invoke(Tid)).AddTo(this);

        var row = GameInstance.Table.Get<CTable.DrinkIngredientRow>(ingredientTid);
        mIcon.SetSpriteEx(row?.Atlas, row?.Icon);
        RefreshName();
    }

    public void RefreshName()
    {
        mTextName.SetTextEx(GameInstance.Table.Get<CTable.DrinkIngredientRow>(Tid)?.Name ?? Tid.ToString());
    }

    public void Refresh(int selectedCount, bool interactable)
    {
        mBadge.SetActive(selectedCount > 0);
        mTextBadge.SetTextEx(selectedCount.ToString());
        mButton.interactable = interactable;
    }
}
