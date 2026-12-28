using System;
using System.Collections.Generic;
using UnityEngine;

// 상점 한 칸에 보여 줄 상품. 가게가 지금 상태에 맞춰 만들어 준다.
public class ShopGoods
{
    public Sprite Icon;
    // 그림 대신 크게 쓰는 글자(층 해금의 "T2").
    public string IconText;
    public string Name;
    // 아직 배우지 않은 레시피는 그림자로 보인다.
    public bool IsShadow;
    // 0이면 가격 줄을 숨긴다(이미 산 것).
    public long Price;
    public string StateLabel;
    public string StateValue;
    // 가게 주인의 한마디.
    public string Comment;
    public string ButtonText;
    // 지금 살 수 없는 까닭. null이면 살 수 있다.
    public string LockReason;
    // 사기 전에 묻는 말. null이면 묻지 않는다.
    public string ConfirmMessage;
    public Action OnBuy;
    // 수량을 골라 사는 상품(가구). null이면 버튼 하나(ButtonText, OnBuy)만 보인다.
    public ShopCountBuy CountBuy;
}

// 수량을 고르고 [구매만 하기]와 [배치 하기] 중 하나를 누르는 상품.
public class ShopCountBuy
{
    // 지금 골드로 살 수 있는 만큼(적어도 1).
    public int MaxCount;
    public Action<int> OnBuy;
    public Action<int> OnPlace;
    // 살 수는 있지만 지금 놓을 수 없는 까닭. 없으면 null.
    public string PlaceLockReason;
}

// 가게 하나가 파는 것. 상품은 번호로 구분한다(번호의 뜻은 가게마다 다르다).
public interface IShopCatalog
{
    int TabCount { get; }
    string GetTabName(int tab);
    // 탭 아래에 붙는 분류 버튼 수. 없으면 0.
    int GetCategoryCount(int tab);
    string GetCategoryName(int tab, int category);
    List<int> GetIds(int tab, int category);
    ShopGoods Create(int tab, int id);
}
