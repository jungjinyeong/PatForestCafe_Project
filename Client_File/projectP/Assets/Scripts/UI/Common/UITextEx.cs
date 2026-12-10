using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using TMPro;
using UniRx;
using UnityEngine;

// 로컬라이징 키를 넣으면 현재 언어의 텍스트를 TMP 텍스트에 표시한다. 언어가 바뀌면 자동으로 다시 그린다.
// 키가 비어 있으면 텍스트를 건드리지 않는다(코드에서 직접 SetTextEx로 쓰는 텍스트).
// 코드에서 바꿀 때: SetKey("Common_Confirm") / SetKey("Shop_BuyCount", count) — {0}, {1}…을 채운다.
[RequireComponent(typeof(TMP_Text))]
public class UITextEx : MonoBehaviour
{
    [SerializeField, LabelText("로컬라이징 키")]
    [ValueDropdown(nameof(GetKeyDropdown), DropdownTitle = "키 검색 (키 또는 한국어로 검색)", DropdownWidth = 600, SortDropdownItems = false)]
    [InlineButton(nameof(ClearKey), "지우기")]
    private string mKey;

    private TMP_Text mText;
    private object[] mArgs;
    private readonly CompositeDisposable mEnableDisposables = new CompositeDisposable();

    public string Key => mKey;

    private void Awake()
    {
        mText = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        // Localize는 GameInstance와 무관한 정적 클래스라 여기서 써도 된다(처음 쓸 때 스스로 로드).
        Localize.OnChanged
            .Subscribe(_ => Refresh())
            .AddTo(mEnableDisposables);
        Refresh();
    }

    private void OnDisable()
    {
        mEnableDisposables.Clear(); // 켜질 때마다 다시 구독하므로 Dispose가 아니라 Clear
    }

    public void SetKey(string key, params object[] args)
    {
        mKey = key;
        mArgs = args != null && args.Length > 0 ? args : null;
        Refresh();
    }

    public void Refresh()
    {
        if (string.IsNullOrEmpty(mKey) || mText == null)
            return; // Awake 전(꺼진 채 SetKey)이면 켜질 때 OnEnable에서 그린다

        mText.text = mArgs != null ? Localize.Format(mKey, mArgs) : Localize.Get(mKey);
    }

    private void ClearKey() => mKey = string.Empty;

#if UNITY_EDITOR
    [ShowInInspector, ReadOnly, LabelText("한국어"), ShowIf(nameof(HasKey))]
    private string PreviewKorean
    {
        get
        {
            foreach (var pair in GetSourceKeysCached())
            {
                if (pair.Key == mKey)
                    return pair.Value;
            }
            return "(키 없음 — 로컬라이징 추출을 했는지 확인)";
        }
    }

    private bool HasKey() => !string.IsNullOrEmpty(mKey);

    private static List<KeyValuePair<string, string>> sSourceKeys;
    private static DateTime sSourceKeysTime;

    // 인스펙터가 매 프레임 그려도 파일을 매번 읽지 않도록 ko 파일이 바뀔 때만 다시 읽는다.
    private static List<KeyValuePair<string, string>> GetSourceKeysCached()
    {
        string path = $"{Localize.FOLDER}/{Localize.GetFileName(Localize.SOURCE_LANGUAGE)}.csv";
        DateTime time = System.IO.File.Exists(path) ? System.IO.File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
        if (sSourceKeys == null || time != sSourceKeysTime)
        {
            sSourceKeys = LoadSourceKeysForEditor();
            sSourceKeysTime = time;
        }
        return sSourceKeys;
    }

    // 런타임 어셈블리에서 에디터 툴을 직접 참조할 수 없어 리플렉션으로 부른다.
    private static List<KeyValuePair<string, string>> LoadSourceKeysForEditor()
    {
        var tool = Type.GetType("LocalizationExtractTool, Assembly-CSharp-Editor");
        var method = tool?.GetMethod("LoadSourceKeys");
        return method?.Invoke(null, null) as List<KeyValuePair<string, string>> ?? new List<KeyValuePair<string, string>>();
    }

    private IEnumerable<ValueDropdownItem<string>> GetKeyDropdown()
    {
        foreach (var pair in GetSourceKeysCached())
        {
            string korean = pair.Value.Replace("\n", " ");
            if (korean.Length > 40)
                korean = korean.Substring(0, 40) + "…";
            // 표시 문자열에 키와 한국어가 다 들어가 둘 다 검색된다. 키의 /는 드롭다운에서 폴더로 묶인다.
            yield return new ValueDropdownItem<string>($"{pair.Key}  ·  {korean}", pair.Key);
        }
    }
#else
    private IEnumerable<ValueDropdownItem<string>> GetKeyDropdown() { yield break; }
#endif
}
