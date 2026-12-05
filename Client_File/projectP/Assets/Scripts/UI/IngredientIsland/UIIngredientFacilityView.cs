using System;
using UnityEngine;
using UniRx;
using Extension;

// 가공섬 지도 위 시설 1개(목장·유제품 공방·농장·차 재배·커피 농장·양봉장 …).
// 시설 그림 오브젝트에 붙이고, IngredientFacility.csv의 Tid를 지정한다.
public class UIIngredientFacilityView : MonoBehaviour
{
    [Tooltip("IngredientFacility.csv Tid")]
    [SerializeField] private int mFacilityTid;
    [SerializeField] private UIButtonEx mButton;

    public int FacilityTid => mFacilityTid;

    public void Init(Action<UIIngredientFacilityView> onClick)
    {
        if (mButton == null)
        {
            Logger.Warning($"[UIIngredientFacilityView] {name}: 버튼이 연결되지 않았습니다.");
            return;
        }

        mButton.OnSubscribeOnClick(() => onClick?.Invoke(this)).AddTo(this);
    }
}
