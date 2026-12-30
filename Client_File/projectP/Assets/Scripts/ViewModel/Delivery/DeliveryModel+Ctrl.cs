using System.Collections.Generic;
using System.Linq;
using CTable;
using Extension;
using UniRx;
using UnityEngine;

public partial class DeliveryModel
{
    // 추가 재료가 0·1·2·3·4가지 붙을 확률(%). 한 잔에 넣을 수 있는 수(Balance.DeliveryExtraMax)를 넘지 않는다.
    private static readonly int[] EXTRA_KIND_WEIGHTS = { 30, 35, 20, 10, 5 };

    public IEnumerable<DeliveryOrderData> NewOrders => mOrders.Where(o => !o.IsAccepted);
    public IEnumerable<DeliveryOrderData> AcceptedOrders => mOrders.Where(o => o.IsAccepted);
    public int NewOrderCount => mOrders.Count(o => !o.IsAccepted);
    // 보냈지만 아직 리뷰가 오지 않은 배달 수.
    public int DeliveringCount => mReviewQueue.Count;
    public bool IsCupFull => mCups.Count >= Balance.CupMax;

    public static List<DeliveryExtraRow> GetExtras()
    {
        var table = GameInstance.Table?.GetTable<DeliveryExtraRow>();
        return table == null ? new List<DeliveryExtraRow>() : table.All.Values.OrderBy(r => r.Tid).ToList();
    }

    // 그 음료의 재료에 맞는 세기 항목(원두 → 탬핑, 우유 → 거품 …).
    public static List<DrinkStrengthRow> GetStrengths(int drinkTid)
    {
        var table = GameInstance.Table?.GetTable<DrinkStrengthRow>();
        if (table == null || drinkTid == 0)
            return new List<DrinkStrengthRow>();
        var tids = GameInstance.Model.Drink.GetBaseIngredientTids(drinkTid);
        return table.All.Values.Where(r => r.Ingredients.Any(tids.Contains)).OrderBy(r => r.Tid).ToList();
    }

    #region 요청

    // 배운 음료 중 하나로 요청을 만든다. 새 요청과 진행 중을 더해 최대 건수면 오지 않는다.
    public bool TryAddRequest()
    {
        if (mOrders.Count >= Balance.OrderMax)
            return false;

        var drinks = GameInstance.Model.RecipeBook.GetDiscoveredTids().Where(tid => GameInstance.Model.Drink.Get(tid) != null).ToList();
        if (drinks.Count == 0)
            return false;

        int drinkTid = drinks[Random.Range(0, drinks.Count)];
        var order = new DeliveryOrderData
        {
            OrderNo = mNextOrderNo++,
            DrinkTid = GameInstance.Model.Drink.GetGroupTid(drinkTid),
            Temp = GameInstance.Model.Drink.Get(drinkTid).Row.DrinkTempType,
        };
        foreach (var strength in GetStrengths(order.DrinkTid))
            order.Strengths[strength.Tid] = Random.Range(1, LEVEL_COUNT + 1);

        // 아직 구할 수 없는 재료는 주문에 나오지 않는다.
        var extras = GetExtras();
        for (int i = 0; i < extras.Count; i++)
            order.Extras.Add(0);
        int kinds = Mathf.Min(PickIndex(EXTRA_KIND_WEIGHTS), Balance.DeliveryExtraMax);
        foreach (int index in Enumerable.Range(0, extras.Count)
            .Where(i => extras[i].IngredientTid == 0 || GameInstance.Model.Storage.IsIngredientFound(extras[i].IngredientTid)).OrderBy(_ => Random.value).Take(kinds))
            order.Extras[index] = Random.Range(1, 3);

        mOrders.Add(order);
        mOrderArrived.OnNext(order);
        mChanged.OnNext(Unit.Default);
        return true;
    }

    public void Accept(DeliveryOrderData order)
    {
        if (order == null || order.IsAccepted || !mOrders.Contains(order))
            return;

        // 수락한 순서대로 보이도록 맨 뒤로 옮긴다.
        order.IsAccepted = true;
        mOrders.Remove(order);
        mOrders.Add(order);
        mOrderAccepted.OnNext(order);
        mChanged.OnNext(Unit.Default);
        GameInstance.Save.RequestSave();
    }

    private static int PickIndex(int[] weights)
    {
        int roll = Random.Range(0, weights.Sum());
        for (int i = 0; i < weights.Length; i++)
        {
            roll -= weights[i];
            if (roll < 0)
                return i;
        }
        return 0;
    }

    #endregion

    #region 만들기

    // 만드는 데 드는 재료(음료 레시피 + 추가 재료, 무한 재료 제외). 추가 재료 소금은 재료가 없어 빠진다.
    public static Dictionary<int, int> GetNeededIngredients(DrinkCraftData craft)
    {
        var counts = GameInstance.Model.Drink.GetConsumableIngredientCounts(craft.ResultTid);
        var extras = GetExtras();
        for (int i = 0; i < extras.Count; i++)
        {
            int amount = GetExtraCount(extras[i], craft.GetExtra(i));
            if (extras[i].IngredientTid == 0 || amount <= 0)
                continue;
            counts.TryGetValue(extras[i].IngredientTid, out int count);
            counts[extras[i].IngredientTid] = count + amount;
        }
        return counts;
    }

    public static Sprite GetExtraIcon(DeliveryExtraRow extra) => extra.IngredientTid != 0
        ? GameInstance.Model.Storage.GetIcon(extra.IngredientTid) : ExtensionUI.GetAtlasSprite("IngredientAtlas", extra.Icon);

    // 창고에 그만큼 있는지. 재료를 세지 않는 것(소금)은 늘 있다.
    public static bool HasExtra(DeliveryExtraRow extra, int level) =>
        extra.IngredientTid == 0 || GameInstance.Model.Storage.HasEnough(extra.IngredientTid, GetExtraCount(extra, level));

    public static int GetExtraCount(DeliveryExtraRow extra, int level) => level == 1 ? extra.SmallCount : level >= 2 ? extra.LargeCount : 0;

    // 모자란 재료. 비어 있으면 만들 수 있다.
    public static List<int> GetLackingIngredients(DrinkCraftData craft) => GetNeededIngredients(craft)
        .Where(p => !GameInstance.Model.Storage.HasEnough(p.Key, p.Value)).Select(p => p.Key).ToList();

    public bool TryMake(DeliveryCupData cup)
    {
        if (cup == null || IsCupFull || GameInstance.Model.Drink.Get(cup.DrinkTid) == null)
            return false;
        if (!GameInstance.Model.Storage.TryConsume(GetNeededIngredients(cup)))
            return false;

        mCups.Add(cup);
        mChanged.OnNext(Unit.Default);
        return true;
    }

    public void Discard(DeliveryCupData cup)
    {
        if (mCups.Remove(cup))
            mChanged.OnNext(Unit.Default);
    }

    #endregion

    #region 보내기·리뷰

    // 조건이 달라도 보낼 수 있다. 리뷰와 보상은 잠시 뒤 도착한다.
    public bool Send(DeliveryCupData cup, DeliveryOrderData order)
    {
        if (cup == null || order == null || !order.IsAccepted || !mCups.Contains(cup) || !mOrders.Contains(order))
            return false;

        int stars = Evaluate(cup, order, out string reasonKey);
        int price = GameInstance.Model.Business.GetSalePrice(order.ResultTid);
        mReviewQueue.Add(new DeliveryReviewData
        {
            OrderNo = order.OrderNo,
            DrinkTid = order.DrinkTid,
            Stars = stars,
            ReasonKey = reasonKey,
            Gold = Mathf.RoundToInt(price * stars * Balance.DeliveryRewardRate),
            ArriveAt = GameInstance.Time.PlayTime + Balance.ReviewDelay,
        });

        mCups.Remove(cup);
        mOrders.Remove(order);
        mOrderSent.OnNext(order);
        mChanged.OnNext(Unit.Default);
        GameInstance.Save.RequestSave();
        return true;
    }

    // ★1 = 보냄(다른 음료도 1개), ★2 = 그 음료의 세기 항목이 모두 맞음, ★3 = 온도와 추가 재료의 종류·양까지 같음.
    public static int Evaluate(DrinkCraftData cup, DrinkCraftData order, out string reasonKey)
    {
        if (cup.DrinkTid != order.DrinkTid)
        {
            reasonKey = "Delivery_ReviewWrongDrink";
            return 1;
        }
        var wrongs = GetStrengths(order.DrinkTid).Where(s => cup.GetStrength(s.Tid) != order.GetStrength(s.Tid)).ToList();
        if (wrongs.Count > 0)
        {
            reasonKey = wrongs.Count > 1 ? "Delivery_ReviewBoth" : wrongs[0].ReviewKey;
            return 1;
        }
        if (cup.Temp != order.Temp || !cup.IsSameExtras(order))
        {
            reasonKey = cup.Temp != order.Temp ? "Delivery_ReviewTemp" : "Delivery_ReviewExtra";
            return 2;
        }
        reasonKey = "Delivery_ReviewPerfect";
        return 3;
    }

    // 도착할 때가 된 리뷰를 받는다.
    public void Tick() => ReceiveReviews(GameInstance.Time.PlayTime);

    // 정산하기 전에 부른다. 보내 둔 배달의 리뷰를 모두 받아 오늘 매출에 넣고, 보내지 않은 음료는 버린다.
    public void FinishDay()
    {
        ReceiveReviews(double.MaxValue);
        mCups.Clear();
        mChanged.OnNext(Unit.Default);
    }

    // until까지 도착하는 리뷰를 차례로 알리고 보상을 준다.
    private void ReceiveReviews(double until)
    {
        while (mReviewQueue.Count > 0 && mReviewQueue[0].ArriveAt <= until)
        {
            var review = mReviewQueue[0];
            mReviewQueue.RemoveAt(0);

            GameInstance.Model.Business.RecordDelivery(review.Gold);
            GameInstance.Model.Cafe.AddExp(review.Stars * Balance.ExpPerStar);
            AddStamps(review.Stars);
            mReviewArrived.OnNext(review);
            GameInstance.Save.RequestSave();
        }
    }

    private void AddStamps(int count)
    {
        int total = mStamps.Value + count;
        int need = Mathf.Max(1, Balance.StampPerReward);
        while (total >= need)
        {
            total -= need;
            GameInstance.Model.Item.Add(ItemModel.TICKET_TID, Balance.StampRewardTicket);
        }
        mStamps.Value = total;
    }

    #endregion

    #region 저장

    public void WriteSave(SaveData data)
    {
        data.NextOrderNo = mNextOrderNo;
        data.DeliveryStamps = mStamps.Value;
        foreach (var order in mOrders)
        {
            var entry = Write(new DeliveryOrderSaveEntry { OrderNo = order.OrderNo, IsAccepted = order.IsAccepted }, order);
            data.DeliveryOrders.Add(entry);
        }
        foreach (var cup in mCups)
            data.DeliveryCups.Add(Write(new DeliveryOrderSaveEntry(), cup));
        foreach (var review in mReviewQueue)
        {
            data.DeliveryReviews.Add(new DeliveryReviewSaveEntry
            {
                OrderNo = review.OrderNo,
                DrinkTid = review.DrinkTid,
                Stars = review.Stars,
                ReasonKey = review.ReasonKey,
                Gold = review.Gold,
                ArriveAt = review.ArriveAt,
            });
        }
    }

    public void ReadSave(SaveData data)
    {
        mNextOrderNo = Mathf.Max(1, data.NextOrderNo);
        mStamps.Value = Mathf.Max(0, data.DeliveryStamps);
        foreach (var entry in data.DeliveryOrders)
        {
            var order = new DeliveryOrderData { OrderNo = entry.OrderNo, IsAccepted = entry.IsAccepted };
            if (Read(entry, order) && mOrders.Count < Balance.OrderMax)
                mOrders.Add(order);
        }
        foreach (var entry in data.DeliveryCups)
        {
            var cup = new DeliveryCupData();
            if (Read(entry, cup) && !IsCupFull)
                mCups.Add(cup);
        }
        foreach (var entry in data.DeliveryReviews)
        {
            mReviewQueue.Add(new DeliveryReviewData
            {
                OrderNo = entry.OrderNo,
                DrinkTid = entry.DrinkTid,
                Stars = Mathf.Clamp(entry.Stars, 1, 3),
                ReasonKey = entry.ReasonKey,
                Gold = entry.Gold,
                ArriveAt = entry.ArriveAt,
            });
        }
    }

    private static DeliveryOrderSaveEntry Write(DeliveryOrderSaveEntry entry, DrinkCraftData craft)
    {
        entry.DrinkTid = craft.DrinkTid;
        entry.Temp = craft.Temp;
        entry.Strengths = GetStrengths(craft.DrinkTid).Select(r => new DrinkStrengthSaveEntry { Tid = r.Tid, Level = craft.GetStrength(r.Tid) }).ToList();
        entry.Extras = new List<int>(craft.Extras);
        return entry;
    }

    // 세기를 읽을 수 없는 옛 형식이나 표에 없는 음료면 버린다.
    private static bool Read(DeliveryOrderSaveEntry entry, DrinkCraftData craft)
    {
        bool isOld = entry.Strengths.Count == 0;
        if (GameInstance.Model.Drink.Get(entry.DrinkTid) == null || isOld && (entry.Blend < 1 || entry.Tamp < 1))
            return false;

        craft.DrinkTid = GameInstance.Model.Drink.GetGroupTid(entry.DrinkTid);
        craft.Temp = entry.Temp;
        // 블렌더·탬핑으로 저장된 것은 원두 항목에 탬핑을, 나머지 항목에 블렌더 단계를 옮긴다.
        if (isOld)
        {
            foreach (var strength in GetStrengths(craft.DrinkTid))
                craft.Strengths[strength.Tid] = Mathf.Clamp(strength.Tid == TAMPING_TID ? entry.Tamp : entry.Blend, 1, LEVEL_COUNT);
        }
        foreach (var strength in entry.Strengths)
            craft.Strengths[strength.Tid] = Mathf.Clamp(strength.Level, 1, LEVEL_COUNT);
        craft.Extras.AddRange(entry.Extras.Select(e => Mathf.Clamp(e, 0, 2)));
        return true;
    }

    #endregion
}
