using System.Collections.Generic;
using System.Linq;
using CTable;

// 음료를 만드는 조건(주문서와 완성한 컵이 같은 모양). 추가 재료는 DeliveryExtra.csv 순서대로 0(없음) 1(조금) 2(많이).
public class DrinkCraftData
{
    // 음료(온도 짝의 대표 Tid — DrinkModel.GetGroupTid)와 온도.
    public int DrinkTid;
    public eDrinkTempType Temp;
    // 블렌더 세기·탬핑 1~3.
    public int Blend = 1;
    public int Tamp = 1;
    public readonly List<int> Extras = new List<int>();

    // 이 조건에 해당하는 실제 음료 행(그 온도가 없는 음료면 대표 행).
    public int ResultTid => GameInstance.Model.Drink.GetVariant(DrinkTid, Temp);
    public string DrinkName => GameInstance.Model.Drink.GetBaseName(DrinkTid);

    public int GetExtra(int index) => index >= 0 && index < Extras.Count ? Extras[index] : 0;

    public bool IsSameExtras(DrinkCraftData other)
    {
        int count = System.Math.Max(Extras.Count, other.Extras.Count);
        return Enumerable.Range(0, count).All(i => GetExtra(i) == other.GetExtra(i));
    }
}

// 배달 요청 한 건. 받지 않아도 사라지지 않고, 보내면 지운다.
public class DeliveryOrderData : DrinkCraftData
{
    public int OrderNo;
    public bool IsAccepted;
}

// 커피머신 픽업대에 놓인 완성 음료.
public class DeliveryCupData : DrinkCraftData
{
}

// 도착했거나 도착할 리뷰.
public class DeliveryReviewData
{
    public int OrderNo;
    // 주문한 음료(대표 Tid).
    public int DrinkTid;
    public int Stars;
    // 별점의 이유(LocalizeCommon 키).
    public string ReasonKey;
    public int Gold;
    // 도착하는 누적 실행 시각(TimeManager.PlayTime).
    public double ArriveAt;
}
