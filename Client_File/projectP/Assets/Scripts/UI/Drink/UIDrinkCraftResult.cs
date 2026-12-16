using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UniRx;
using Extension;

// 커피머신 제작 결과 팝업(UI_Popup_SpecialDrinkProduction 내부 패널). [픽업대로 이동] / [폐기].
public class UIDrinkCraftResult : UIBase
{
    [SerializeField] private TextMeshProUGUI mTextTitle;
    [SerializeField] private TextMeshProUGUI mTextMessage;
    [SerializeField] private TextMeshProUGUI mTextTags;
    [SerializeField] private Image mImgDrink;
    [SerializeField] private RawImage mRawDrink;        // 선택: 레시피 연구소의 컵 그림(UIRecipeCupPainter)으로 음료를 보여 줄 때
    [SerializeField] private GameObject mSuccessRoot;
    [SerializeField] private GameObject mFailedRoot;
    [SerializeField] private UIButtonEx mBtnStore;
    [SerializeField] private UIButtonEx mBtnDiscard;

    public PickupDrinkData Drink { get; private set; }

    public void Init(Action onStore, Action onDiscard)
    {
        mBtnStore.OnSubscribeOnClick(onStore).AddTo(this);
        mBtnDiscard.OnSubscribeOnClick(onDiscard).AddTo(this);

        Deative();
    }

    public void Show(PickupDrinkData drink, string message, bool canStore)
    {
        Drink = drink;
        Active();

        bool success = !drink.IsFailed;
        var menuRow = success ? GameInstance.Table.Get<CTable.MenuItemRow>(drink.DrinkTid) : null;

        mTextTitle.SetTextEx(success ? Localize.Format("Drink_Completed", GameInstance.Model.Drink.GetName(drink.DrinkTid)) : Localize.Get("Drink_FailedTitle"));
        mTextMessage.SetTextEx(message);
        mTextTags.SetTextEx(success && drink.Tags.Count > 0 ? LocalizeTag.JoinTags(drink.Tags) : Localize.Get("Drink_NoTags"));
        mImgDrink.SetSpriteEx(menuRow?.Atlas, menuRow?.Icon);

        if (mSuccessRoot != null) mSuccessRoot.SetActive(success);
        if (mFailedRoot != null) mFailedRoot.SetActive(!success);

        mBtnStore.interactable = canStore;
        SetPaintedDrink(null);
    }

    // 메뉴 아이콘 대신 그려 둔 음료 텍스처를 보여 준다(null이면 메뉴 아이콘으로 되돌림). Show 다음에 호출한다.
    public void SetPaintedDrink(Texture texture)
    {
        if (mRawDrink == null)
            return;

        bool painted = texture != null;
        mRawDrink.texture = texture;
        mRawDrink.gameObject.SetActive(painted);
        if (painted)
            mImgDrink.enabled = false;
    }

    public void Hide()
    {
        Drink = null;
        Deative();
    }
}
