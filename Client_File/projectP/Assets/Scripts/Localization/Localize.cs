using System;
using System.Collections.Generic;
using UnityEngine;
using UniRx;
#if !UNITY_EDITOR
using UnityEngine.AddressableAssets;
#endif

public enum eLanguage
{
    Korean,
    English,
    Japanese,
}

// 로컬라이징 텍스트 조회. 언어별 파일 Assets/Localization/Localize_{코드}.csv(Key,Text,…)를 읽는다.
// 파일은 Tools/Localization/로컬라이징 추출로 만든다(키 = {CSV파일명}/{컬럼}/{Tid} 또는 Common_·Shop_ 같은 공용키).
// 현재 언어에 번역이 비어 있으면 한국어, 한국어에도 키가 없으면 키 문자열을 그대로 돌려준다.
// GameInstance.Init에서 테이블 다음에 Load()를 부른다. 그 전에 Get이 불리면 그때 로드한다.
public static class Localize
{
    public const string FOLDER = "Assets/Localization";
    public const string FILE_PREFIX = "Localize_";
    public const string ADDRESS_PREFIX = "Localization/";
    public const eLanguage SOURCE_LANGUAGE = eLanguage.Korean;

    private const string PREF_KEY_LANGUAGE = "Language";

    private static readonly Dictionary<string, string> mSourceTexts = new Dictionary<string, string>();
    private static readonly Dictionary<string, string> mTexts = new Dictionary<string, string>();
    private static readonly HashSet<string> mWarnedKeys = new HashSet<string>();
    private static readonly ReactiveProperty<eLanguage> mLanguage = new ReactiveProperty<eLanguage>(SOURCE_LANGUAGE);
    private static readonly Subject<Unit> mOnChanged = new Subject<Unit>();

    public static IReadOnlyReactiveProperty<eLanguage> Language => mLanguage;

    // 텍스트가 다시 로드되면(처음 Load·언어 변경) 알린다. UITextEx 등이 구독해 다시 그린다.
    public static IObservable<Unit> OnChanged => mOnChanged;

    public static bool IsLoaded { get; private set; }

    // 테이블 Row의 <string> 컬럼에서 쓰는 키. 예: Drink/Name/10001
    public static string MakeTableKey(string tableName, string column, string tid) => $"{tableName}/{column}/{tid}";

    public static string GetLanguageCode(eLanguage language)
    {
        switch (language)
        {
            case eLanguage.English: return "en";
            case eLanguage.Japanese: return "ja";
            default: return "ko";
        }
    }

    // 언어 선택 목록에 쓰는 이름. 번역하지 않고 각 언어로 적는다.
    public static string GetLanguageName(eLanguage language)
    {
        switch (language)
        {
            case eLanguage.English: return "English";
            case eLanguage.Japanese: return "日本語";
            default: return "한국어";
        }
    }

    public static string GetFileName(eLanguage language) => FILE_PREFIX + GetLanguageCode(language);

    // 저장된 언어(없으면 시스템 언어)로 로드한다.
    public static void Load()
    {
        eLanguage language = PlayerPrefs.HasKey(PREF_KEY_LANGUAGE)
            ? (eLanguage)PlayerPrefs.GetInt(PREF_KEY_LANGUAGE)
            : GetSystemLanguage();
        if (!Enum.IsDefined(typeof(eLanguage), language))
            language = SOURCE_LANGUAGE;

        LoadInto(mSourceTexts, SOURCE_LANGUAGE);
        ApplyLanguage(language);
    }

    public static void SetLanguage(eLanguage language)
    {
        PlayerPrefs.SetInt(PREF_KEY_LANGUAGE, (int)language);
        PlayerPrefs.Save();
        if (!IsLoaded)
        {
            Load(); // 한국어 원문까지 같이 읽는다(방금 저장한 언어로)
            return;
        }
        if (mLanguage.Value == language)
            return;
        ApplyLanguage(language);
    }

    public static bool HasKey(string key) => !string.IsNullOrEmpty(key) && (mTexts.ContainsKey(key) || mSourceTexts.ContainsKey(key));

    public static string Get(string key) => Get(key, null);

    // source: 한국어 원문을 직접 가진 경우 넘긴다(테이블 Row의 CSV 원문). 한국어이거나 번역이 비었으면 이 값을 쓰므로
    // CSV를 고치고 추출을 안 해도 한국어는 바로 바뀐다.
    public static string Get(string key, string source)
    {
        if (string.IsNullOrEmpty(key))
            return source ?? string.Empty;

        // 에디터 툴(플레이 전)이나 GameInstance.Init 전에 불려도 텍스트가 나오도록 처음 쓸 때 로드한다.
        if (!IsLoaded)
            Load();

        bool isSource = mLanguage.Value == SOURCE_LANGUAGE;
        if (!isSource && mTexts.TryGetValue(key, out string text) && !string.IsNullOrEmpty(text))
            return text;
        if (source != null)
            return source;
        if (isSource && mTexts.TryGetValue(key, out string sourceText))
            return sourceText;
        if (mSourceTexts.TryGetValue(key, out string korean))
            return korean; // 번역이 비었으면 한국어 (원문도 빈 칸이면 빈 문자열)

        if (mWarnedKeys.Add(key))
            Logger.Warning($"[Localize] 키가 없습니다: {key}");
        return key;
    }

    // 문장 안의 {0}, {1}…을 채운다. 어순이 언어마다 달라 문자열을 이어 붙이지 말고 이걸 쓴다.
    public static string Format(string key, params object[] args)
    {
        string format = Get(key);
        if (args == null || args.Length == 0)
            return format;
        try
        {
            return ApplyParticles(string.Format(format, args));
        }
        catch (FormatException)
        {
            Logger.Warning($"[Localize] 형식이 맞지 않습니다: {key} = {format}");
            return format;
        }
    }

    // 앞 글자의 받침에 맞춰 조사를 고른다. 원문에 "을(를)", "은(는)", "이(가)", "과(와)", "으로(로)"라고 적어 두면 된다.
    // 번역문에는 이 표기가 없으므로 다른 언어는 그대로 지나간다.
    private static readonly System.Text.RegularExpressions.Regex PARTICLE_PATTERN =
        new System.Text.RegularExpressions.Regex(@"(.)(을\(를\)|은\(는\)|이\(가\)|과\(와\)|으로\(로\))", System.Text.RegularExpressions.RegexOptions.Compiled);

    private static string ApplyParticles(string text)
    {
        if (text.IndexOf('(') < 0)
            return text;

        return PARTICLE_PATTERN.Replace(text, match =>
        {
            char last = match.Groups[1].Value[0];
            string particle = match.Groups[2].Value;
            int open = particle.IndexOf('(');
            string withFinal = particle.Substring(0, open);
            string withoutFinal = particle.Substring(open + 1, particle.Length - open - 2);

            int final = last >= '가' && last <= '힣' ? (last - '가') % 28 : 0;
            // "으로"는 ㄹ 받침(8) 뒤에서 "로"가 된다.
            bool useFinal = final != 0 && !(withFinal == "으로" && final == 8);
            return last + (useFinal ? withFinal : withoutFinal);
        });
    }

    private static void ApplyLanguage(eLanguage language)
    {
        if (language == SOURCE_LANGUAGE)
        {
            mTexts.Clear();
            foreach (var pair in mSourceTexts)
                mTexts[pair.Key] = pair.Value;
        }
        else
        {
            LoadInto(mTexts, language);
        }

        IsLoaded = true;
        mWarnedKeys.Clear();
        mLanguage.Value = language;
        mOnChanged.OnNext(Unit.Default);
    }

    private static void LoadInto(Dictionary<string, string> target, eLanguage language)
    {
        target.Clear();
        string text = ReadFile(GetFileName(language));
        if (text == null)
        {
            Logger.Warning($"[Localize] {GetFileName(language)} 파일을 찾을 수 없습니다.");
            return;
        }

        var rows = CsvUtil.Parse(text);
        if (rows.Count == 0)
            return;

        int keyCol = Array.IndexOf(rows[0], "Key");
        int textCol = Array.IndexOf(rows[0], "Text");
        if (keyCol < 0 || textCol < 0)
        {
            Logger.Error($"[Localize] {GetFileName(language)}: 첫 줄에 Key, Text 컬럼이 필요합니다.");
            return;
        }

        for (int i = 1; i < rows.Count; i++)
        {
            string[] row = rows[i];
            if (keyCol >= row.Length || string.IsNullOrEmpty(row[keyCol]))
                continue;
            // 표의 줄바꿈은 \r\n이다. \r은 글자로 남으므로 뺀다.
            target[row[keyCol]] = textCol < row.Length ? row[textCol].Replace("\r", string.Empty) : string.Empty;
        }
    }

    private static string ReadFile(string fileName)
    {
#if UNITY_EDITOR
        string path = System.IO.Path.Combine(FOLDER, fileName + ".csv");
        return System.IO.File.Exists(path) ? System.IO.File.ReadAllText(path) : null;
#else
        var handle = Addressables.LoadAssetAsync<TextAsset>(ADDRESS_PREFIX + fileName);
        TextAsset asset = handle.WaitForCompletion();
        string text = asset != null ? asset.text : null;
        Addressables.Release(handle);
        return text;
#endif
    }

    private static eLanguage GetSystemLanguage()
    {
        switch (Application.systemLanguage)
        {
            case SystemLanguage.Korean: return eLanguage.Korean;
            case SystemLanguage.Japanese: return eLanguage.Japanese;
            default: return eLanguage.English;
        }
    }
}
