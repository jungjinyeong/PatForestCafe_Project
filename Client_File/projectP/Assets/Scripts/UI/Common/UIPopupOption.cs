using System;
using Extension;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UniRx;

// 설정 팝업(프리팹 UI_Popup_Option). 로비 오른쪽 패널 [설정]에서 연다.
// 언어: 버튼(eLanguage 순서)으로 고르면 확인 팝업을 띄우고, 확인하면 언어를 저장한 뒤 게임을 다시 시작한다(GameInstance.Restart).
// 볼륨: 슬라이더가 프리팹에 연결돼 있을 때만 쓴다.
public class UIPopupOption : UIWndBase, IUIParam<Param>
{
    [Header("Volume")]
    [SerializeField] private Slider mSliderBgmVolume;
    [SerializeField] private Slider mSliderSfxVolume;

    [Header("Language")]
    [SerializeField] private UIButtonEx[] mBtnLanguages;       // 인덱스 = eLanguage
    [SerializeField] private TextMeshProUGUI[] mTextLanguages; // 인덱스 = eLanguage
    [SerializeField] private UITextEx mTextLanguageNotice;      // 언어 변경 안내(영업 중에는 변경 불가 안내로 바뀜)

    private const string SELECTED_MARK = "● ";

    public override eUIType GetUIType() => eUIType.PopupOption;

    public override void Init()
    {
        base.Init();

        if (mSliderBgmVolume != null)
        {
            mSliderBgmVolume.OnValueChangedAsObservable()
                .Subscribe(OnChangeBgmVolume)
                .AddTo(this);
        }

        if (mSliderSfxVolume != null)
        {
            mSliderSfxVolume.OnValueChangedAsObservable()
                .Subscribe(OnChangeSfxVolume)
                .AddTo(this);
        }

        for (int i = 0; i < mBtnLanguages.Length; i++)
        {
            var language = (eLanguage)i;
            if (mBtnLanguages[i] != null && Enum.IsDefined(typeof(eLanguage), language))
                mBtnLanguages[i].OnSubscribeOnClick(() => OnClickLanguage(language)).AddTo(this);
        }
    }

    public void Set(Param param)
    {
    }

    public override void Open()
    {
        base.Open();

        if (mSliderBgmVolume != null)
            mSliderBgmVolume.SetValueWithoutNotify(GameInstance.Sound.BgmVolume);
        if (mSliderSfxVolume != null)
            mSliderSfxVolume.SetValueWithoutNotify(GameInstance.Sound.SfxVolume);

        RefreshLanguageButtons();
    }

    // 재시작하면 하루 중 시계·마감 중 상태가 저장되지 않아 영업이 꼬이므로, 가구 배치와 같이 영업 준비 중·영업 종료일 때만 바꾼다.
    private static bool CanChangeLanguage => GameInstance.Model.Business.CanEditLayout;

    private void OnChangeBgmVolume(float value)
    {
        GameInstance.Sound.SetBgmVolume(value);
    }

    private void OnChangeSfxVolume(float value)
    {
        GameInstance.Sound.SetSfxVolume(value);
    }

    private void OnClickLanguage(eLanguage language)
    {
        if (language == Localize.Language.Value || !CanChangeLanguage)
            return;

        GameInstance.UI.Open<UIPopupConfirm, UIPopupConfirm.Param>(eUIType.PopupConfirm, new UIPopupConfirm.Param
        {
            Title = Localize.Get("Option_LanguageChangeTitle"),
            Message = Localize.Format("Option_LanguageChangeMessage", Localize.GetLanguageName(language)),
            OkText = Localize.Get("Option_Restart"),
            CancelText = Localize.Get("Common_Cancel"),
            OnOk = () => ChangeLanguageAndRestart(language),
        });
    }

    private void ChangeLanguageAndRestart(eLanguage language)
    {
        // 확인 팝업을 띄운 사이 영업이 시작됐을 수 있다.
        if (!CanChangeLanguage)
        {
            RefreshLanguageButtons();
            return;
        }

        Localize.SetLanguage(language);
        GameInstance.Instance.Restart();
    }

    // 언어 이름은 번역하지 않고 각 언어로 적고, 지금 언어에는 표시를 붙인다.
    private void RefreshLanguageButtons()
    {
        bool canChange = CanChangeLanguage;
        for (int i = 0; i < mBtnLanguages.Length; i++)
        {
            if (mBtnLanguages[i] != null)
                mBtnLanguages[i].interactable = canChange;
        }
        if (mTextLanguageNotice != null)
            mTextLanguageNotice.SetKey(canChange ? "Option_LanguageNotice" : "Option_LanguageLocked");

        for (int i = 0; i < mTextLanguages.Length; i++)
        {
            var language = (eLanguage)i;
            if (mTextLanguages[i] == null || !Enum.IsDefined(typeof(eLanguage), language))
                continue;

            string name = Localize.GetLanguageName(language);
            mTextLanguages[i].SetTextEx(language == Localize.Language.Value ? SELECTED_MARK + name : name);
        }
    }
}
