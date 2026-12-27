using System.Collections.Generic;
using CTable;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 알림 패널(기본 화면): 날씨 → 할 일 최대 5줄 → 마을 소식지 3쪽 → 오늘 판매.
public class UISideAlertView : UISideView
{
    [Header("Weather")]
    [SerializeField] private UIButtonEx mBtnWeather;
    [SerializeField] private UIPixelIcon mIconToday;
    [SerializeField] private TextMeshProUGUI mTextToday;
    [SerializeField] private TextMeshProUGUI mTextDate;
    [SerializeField] private UIPixelIcon mIconTomorrow;

    [Header("Alerts")]
    [SerializeField] private UIAlertRow mAlertTemplate;
    [SerializeField] private GameObject mEmptyAlert;

    [Header("News")]
    [SerializeField] private TextMeshProUGUI mTextNewsDate;
    [SerializeField] private UIPixelIcon mIconNews;
    [Tooltip("쪽마다 보이는 그림(인기 음료는 음료 그림을 쓰므로 1번은 비워 둔다).")]
    [SerializeField] private Sprite[] mNewsSprites;
    [SerializeField] private TextMeshProUGUI mTextNewsTitle;
    [SerializeField] private TextMeshProUGUI mTextNewsBody;
    [SerializeField] private TextMeshProUGUI mTextNewsPage;
    [SerializeField] private UIButtonEx mBtnNewsPrev;
    [SerializeField] private UIButtonEx mBtnNewsNext;

    [Header("Sales")]
    [SerializeField] private UIButtonEx mBtnSales;
    [SerializeField] private UIInfoRow mRowSold;
    [SerializeField] private UIInfoRow mRowGold;

    private UITemplateList<UIAlertRow> mAlertList;
    private List<NewsPageData> mNews;
    private int mPage;

    public override void Init()
    {
        base.Init();
        mAlertList = new UITemplateList<UIAlertRow>(mAlertTemplate);
        mBtnWeather.OnSubscribeOnClick(ShowWeatherInfo).AddTo(this);
        mBtnNewsPrev.OnSubscribeOnClick(() => TurnPage(-1)).AddTo(this);
        mBtnNewsNext.OnSubscribeOnClick(() => TurnPage(1)).AddTo(this);
        mBtnSales.OnSubscribeOnClick(() => GameInstance.UI.HudController.Topbar.ShowGoldCard()).AddTo(this);

        // 영업 준비가 시작되면 새 소식지가 첫 쪽으로 온다.
        GameInstance.Model.Business.Day.Subscribe(_ => ResetNews()).AddTo(this);
        Localize.OnChanged.Subscribe(_ => ResetNews()).AddTo(this);
    }

    protected override void Refresh()
    {
        var model = GameInstance.Model;
        var weather = VillageModel.GetWeather(model.Village.WeatherToday.Value);
        var tomorrow = VillageModel.GetWeather(model.Village.WeatherTomorrow.Value);
        mIconToday.Set(GetIcon(weather));
        mTextToday.SetTextEx(Localize.Format("Weather_Today", weather?.Name));
        mTextDate.SetTextEx(model.Business.GetDateText());
        mIconTomorrow.Set(GetIcon(tomorrow));

        mAlertList.Show(model.Alert.Alerts, (row, alert) => row.Set(alert, alert.Icon != null ? alert.Icon : GetDefaultIcon(alert.Type), () => LobbyNavigator.OpenAlert(alert)));
        mEmptyAlert.SetActive(model.Alert.Alerts.Count == 0);

        mRowSold.Set(Localize.Get("Alert_TodaySold"), Localize.Format("Alert_TodaySoldValue", model.Business.Today.DrinkSold, model.Business.Today.DessertSold));
        mRowGold.Set(Localize.Get("Card_TodayGold"), TextFormat.Gold(model.Business.Today.Gold));
    }

    private void ResetNews()
    {
        mNews = GameInstance.Model.Village.GetNews();
        mPage = 0;
        RefreshNews();
    }

    private void TurnPage(int step)
    {
        if (mNews.Count == 0)
            return;
        mPage = (mPage + step + mNews.Count) % mNews.Count;
        RefreshNews();
    }

    private void RefreshNews()
    {
        mTextNewsDate.SetTextEx(GameInstance.Model.Business.GetDateText());
        mTextNewsPage.SetTextEx($"{mPage + 1} / {mNews.Count}");
        if (mPage >= mNews.Count)
            return;

        var page = mNews[mPage];
        mTextNewsTitle.SetTextEx(page.Title);
        mTextNewsBody.SetTextEx(page.Body);
        mIconNews.Set(page.DrinkTid != 0 ? GameInstance.Model.Drink.GetIcon(page.DrinkTid) : mNewsSprites[Mathf.Min(mPage, mNewsSprites.Length - 1)]);
    }

    // 날씨 효과는 아직 정해지지 않아 한 줄 설명만 보여 준다.
    private static void ShowWeatherInfo()
    {
        var weather = VillageModel.GetWeather(GameInstance.Model.Village.WeatherToday.Value);
        if (weather != null)
            GameInstance.Model.Alert.ShowToast(weather.Desc);
    }

    private static Sprite GetIcon(WeatherRow weather) => weather != null ? GameIcons.Get(weather.Icon) : null;

    private static Sprite GetDefaultIcon(eAlertType type)
    {
        switch (type)
        {
            case eAlertType.NoStaff: return GameIcons.Get("world_staff");
            case eAlertType.NewOrder:
            case eAlertType.Review: return GameIcons.Get("world_letter");
            default: return GameIcons.Get("world_box");
        }
    }
}
