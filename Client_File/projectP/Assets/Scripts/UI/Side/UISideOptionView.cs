using System;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// 설정 패널: 소리, 언어, 화면, 저장. 바꾸면 바로 적용된다.
public class UISideOptionView : UISideView
{
    [Header("Volume")]
    [FormerlySerializedAs("mSliderBgm")]
    [SerializeField] private Slider mSliderMaster;
    [SerializeField] private Slider mSliderSfx;

    [Header("Language (eLanguage 순서)")]
    [SerializeField] private UIActionButton[] mBtnLanguages;
    [SerializeField] private TextMeshProUGUI mTextLanguageNotice;

    [Header("Screen")]
    [SerializeField] private UIActionButton mBtnScreen;

    [Header("Save")]
    [SerializeField] private UIInfoRow mRowSave;
    [SerializeField] private UIActionButton mBtnSave;

    // 다시 시작하면 하던 영업이 끊기므로 영업 준비 중이거나 정산이 끝났을 때만 언어를 바꾼다.
    private static bool CanChangeLanguage => GameInstance.Model.Business.IsOffHours;

    public override void Init()
    {
        base.Init();
        mSliderMaster.OnValueChangedAsObservable().Skip(1).Subscribe(GameInstance.Sound.SetMasterVolume).AddTo(this);
        mSliderSfx.OnValueChangedAsObservable().Skip(1).Subscribe(GameInstance.Sound.SetSfxVolume).AddTo(this);
    }

    public override void Open()
    {
        mSliderMaster.SetValueWithoutNotify(GameInstance.Sound.MasterVolume);
        mSliderSfx.SetValueWithoutNotify(GameInstance.Sound.SfxVolume);
        base.Open();
    }

    protected override void Refresh()
    {
        for (int i = 0; i < mBtnLanguages.Length; i++)
        {
            var language = (eLanguage)i;
            bool isCurrent = language == Localize.Language.Value;
            mBtnLanguages[i].Set(Localize.GetLanguageName(language), isCurrent ? (Action)null : () => OnClickLanguage(language),
                isCurrent || CanChangeLanguage ? null : Localize.Get("Option_LanguageLocked"));
        }
        mTextLanguageNotice.SetTextEx(Localize.Get(CanChangeLanguage ? "Option_LanguageNotice" : "Option_LanguageLocked"));

        mBtnScreen.Set(Localize.Get(Screen.fullScreen ? "Option_ScreenWindow" : "Option_ScreenFull"), ToggleFullScreen);
        mRowSave.Set(Localize.Get("Option_Save"), Localize.Format("Option_SaveAuto", Mathf.RoundToInt(Balance.AutoSaveInterval)));
        mBtnSave.Set(Localize.Get("Option_BtnSave"), SaveNow);
    }

    private static void ToggleFullScreen()
    {
        if (Screen.fullScreen)
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        else
            Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
    }

    private static void SaveNow()
    {
        GameInstance.Save.Save();
        GameInstance.Model.Alert.ShowToast(Localize.Get("Option_SaveDone"));
    }

    private static void OnClickLanguage(eLanguage language)
    {
        LobbyNavigator.Confirm(Localize.Format("Option_LanguageChangeMessage", Localize.GetLanguageName(language)), () =>
        {
            // 확인 창을 띄운 사이 영업이 시작됐을 수 있다.
            if (!CanChangeLanguage)
                return;
            Localize.SetLanguage(language);
            GameInstance.Instance.Restart();
        });
    }
}
