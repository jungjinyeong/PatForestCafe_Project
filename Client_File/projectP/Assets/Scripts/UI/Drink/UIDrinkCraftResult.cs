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
    [SerializeField] private RawImage mRawDrink;        // 구버전 레시피 연구소 컵 그림 자리(이제 mImgDrink + DrinkPortrait만 쓴다, 항상 숨김)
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

        mTextTitle.SetTextEx(success ? Localize.Format("Drink_Completed", GameInstance.Model.Drink.GetName(drink.DrinkTid)) : Localize.Get("Drink_FailedTitle"));
        mTextMessage.SetTextEx(message);
        mTextTags.SetTextEx(success && drink.Tags.Count > 0 ? LocalizeTag.JoinTags(drink.Tags) : Localize.Get("Drink_NoTags"));
        // 메뉴 아이콘, 없으면 테이블 재료 순서로 그린 컵 그림(레시피 연구소·도감과 같은 그림).
        DrinkPortrait.Apply(mImgDrink, success ? drink.DrinkTid : 0);

        if (mSuccessRoot != null) mSuccessRoot.SetActive(success);
        if (mFailedRoot != null) mFailedRoot.SetActive(!success);

        mBtnStore.interactable = canStore;
        if (mRawDrink != null) mRawDrink.gameObject.SetActive(false);
    }

    public void Hide()
    {
        Drink = null;
        Deative();
    }
}
