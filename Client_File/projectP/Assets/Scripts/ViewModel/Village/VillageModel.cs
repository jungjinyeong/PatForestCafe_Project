using System.Collections.Generic;
using System.Linq;
using CTable;
using UniRx;

// 소식지 한 쪽.
public class NewsPageData
{
    public string Title;
    public string Body;
    // 인기 음료 쪽이면 그 음료(아이콘 표시). 없으면 0.
    public int DrinkTid;
}

// 날씨와 마을 소식지. 하루에 한 번(다음 날 준비 때) 바뀐다. 날씨 효과는 아직 정해지지 않아 표시만 한다.
public class VillageModel : IModelBase
{
    public IReadOnlyReactiveProperty<int> WeatherToday => mWeatherToday;
    private readonly ReactiveProperty<int> mWeatherToday = new ReactiveProperty<int>(0);
    public IReadOnlyReactiveProperty<int> WeatherTomorrow => mWeatherTomorrow;
    private readonly ReactiveProperty<int> mWeatherTomorrow = new ReactiveProperty<int>(0);

    public void Init()
    {
        mWeatherToday.Value = RollWeather(1);
        mWeatherTomorrow.Value = RollWeather(2);
    }

    // BusinessModel.StartNextDay가 날짜를 올린 뒤 부른다.
    public void OnNextDay()
    {
        int day = GameInstance.Model.Business.Day.Value;
        mWeatherToday.Value = mWeatherTomorrow.Value;
        mWeatherTomorrow.Value = RollWeather(day + 1);
    }

    public static WeatherRow GetWeather(int tid) => GameInstance.Table.Get<WeatherRow>(tid);

    private static int RollWeather(int day)
    {
        var rows = GameInstance.Table.GetTable<WeatherRow>()?.All.Values.OrderBy(r => r.Tid).ToList();
        if (rows == null || rows.Count == 0)
            return 0;

        int season = GameInstance.Model?.Business != null ? GameInstance.Model.Business.GetSeason(day)?.Tid ?? 1 : 1;
        int roll = UnityEngine.Random.Range(0, rows.Sum(r => GetWeight(r, season)));
        foreach (var row in rows)
        {
            roll -= GetWeight(row, season);
            if (roll < 0)
                return row.Tid;
        }
        return rows[0].Tid;
    }

    private static int GetWeight(WeatherRow row, int season)
    {
        switch (season)
        {
            case 2: return row.SummerWeight;
            case 3: return row.AutumnWeight;
            case 4: return row.WinterWeight;
            default: return row.SpringWeight;
        }
    }

    #region 소식지

    // 1쪽 어제의 인기 음료, 2쪽 계절과 축제, 3쪽 마을 사람 이야기.
    public List<NewsPageData> GetNews()
    {
        var pages = new List<NewsPageData>();
        var rows = GameInstance.Table.GetTable<NewsRow>()?.All.Values.OrderBy(r => r.Tid).ToList();
        if (rows == null)
            return pages;

        var business = GameInstance.Model.Business;
        int season = business.CurrentSeason?.Tid ?? 1;

        int drinkTid = business.YesterdayTopDrinkTid;
        var popular = rows.Where(r => r.Type == eNewsType.PopularDrink).ToList();
        // 첫 줄은 음료 이름이 들어가는 문장, 둘째 줄은 아직 판 음료가 없을 때의 문장이다.
        var popularRow = drinkTid != 0 || popular.Count < 2 ? popular.FirstOrDefault() : popular[1];
        AddPage(pages, popularRow, drinkTid);

        AddPage(pages, rows.FirstOrDefault(r => r.Type == eNewsType.Season && (r.Season == season || r.Season == 0)));

        var villagers = rows.Where(r => r.Type == eNewsType.Villager && (r.Season == season || r.Season == 0)).ToList();
        if (villagers.Count > 0)
            AddPage(pages, villagers[(business.Day.Value - 1) % villagers.Count]);
        return pages;
    }

    private static void AddPage(List<NewsPageData> pages, NewsRow row, int drinkTid = 0)
    {
        if (row == null)
            return;
        string body = drinkTid != 0 ? string.Format(row.Body, GameInstance.Model.Drink.GetName(drinkTid)) : row.Body;
        pages.Add(new NewsPageData { Title = row.Title, Body = body, DrinkTid = drinkTid });
    }

    #endregion

    public void WriteSave(SaveData data)
    {
        data.WeatherToday = mWeatherToday.Value;
        data.WeatherTomorrow = mWeatherTomorrow.Value;
    }

    public void ReadSave(SaveData data)
    {
        if (GetWeather(data.WeatherToday) != null)
            mWeatherToday.Value = data.WeatherToday;
        if (GetWeather(data.WeatherTomorrow) != null)
            mWeatherTomorrow.Value = data.WeatherTomorrow;
    }

    public void Dispose()
    {
        mWeatherToday.Dispose();
        mWeatherTomorrow.Dispose();
    }
}
