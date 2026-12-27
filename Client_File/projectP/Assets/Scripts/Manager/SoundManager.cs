
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Audio;

// 버튼·카드·획득에 붙는 짧은 효과음(Datas/Sound/Sfx/UI, 주소 UISound/{이름}).
// 뒤에 있을수록 먼저 들려야 하는 소리다. 한 번 눌러 여러 일이 함께 일어나면 가장 뒤의 것 하나만 난다.
public enum eUISound
{
    None,
    Tap,        // 누름
    Close,      // 카드·메뉴·창을 닫음
    Open,       // 카드·메뉴·창을 엶
    Get,        // 재료를 얻거나 일을 맡김
    Coin,       // 골드를 씀
    Refuse,     // 할 수 없음
    Done,       // 정산, 배달 보냄, 다음 날
    Ring,       // 리뷰 도착
}

// 축음기로 고르는 배경음악(Datas/Sound, 주소 Bgm/{이름}). 고른 값을 숫자로 저장하므로 새 곡은 뒤에 더한다.
public enum eBgm
{
    None,
    AdorableAdventures,
    DreamyDandelion,
    SunnySymphony,
    TreasureIsland,
    WaddlinAway,
}

[RequireComponent(typeof(AudioSource))]
public class SoundManager : MonoBehaviour, IManager
{
    private const string PREF_KEY_BGM_VOLUME = "Option_BgmVolume";
    private const string PREF_KEY_SFX_VOLUME = "Option_SfxVolume";
    private const string PREF_KEY_BGM = "Option_Bgm";

    // 고를 수 있는 곡(None 제외).
    public static readonly eBgm[] BgmList = ((eBgm[])Enum.GetValues(typeof(eBgm))).Where(b => b != eBgm.None).ToArray();
    public static eBgm FirstBgm => BgmList[0];

    [SerializeField] private List<AudioClip> mPlaylist = new List<AudioClip>();

    private AudioSource mAudioSource = null;
    // 효과음 전용 소스. BGM 소스(RequireComponent)와 GetComponent가 헷갈리지 않도록 자식 오브젝트에 둔다.
    private AudioSource mSfxSource = null;
    private readonly Dictionary<eUISound, AudioClip> mUIClips = new Dictionary<eUISound, AudioClip>();
    // 이번 프레임에 낼 UI 효과음.
    private eUISound mUISound;
    // 놓여 있는 축음기 수. 하나도 없으면 음악이 멈추고, 다시 놓으면 고른 곡이 이어진다.
    private int mBgmPlayerCount;

    public float BgmVolume { get; private set; } = 1f;
    public float SfxVolume { get; private set; } = 1f;
    // 고른 배경음악. None이면 꺼 둔 것이다.
    public eBgm Bgm { get; private set; }

    public void Init()
    {
        mAudioSource = gameObject.GetComponent<AudioSource>();

        if (mSfxSource == null)
        {
            var sfxObject = new GameObject("SfxSource");
            sfxObject.transform.SetParent(transform, false);
            mSfxSource = sfxObject.AddComponent<AudioSource>();
            mSfxSource.playOnAwake = false;
            mSfxSource.loop = false;
        }

        BgmVolume = PlayerPrefs.GetFloat(PREF_KEY_BGM_VOLUME, 1f);
        SfxVolume = PlayerPrefs.GetFloat(PREF_KEY_SFX_VOLUME, 1f);

        mAudioSource.volume = BgmVolume;
        mAudioSource.playOnAwake = false;
        mAudioSource.loop = true;

        var bgm = (eBgm)PlayerPrefs.GetInt(PREF_KEY_BGM, (int)eBgm.None);
        Bgm = Enum.IsDefined(typeof(eBgm), bgm) ? bgm : eBgm.None;
    }

    private void LateUpdate()
    {
        if (mUISound == eUISound.None)
            return;

        PlaySfx(GetUIClip(mUISound));
        mUISound = eUISound.None;
    }

    public void SetBgmVolume(float volume)
    {
        BgmVolume = Mathf.Clamp01(volume);
        mAudioSource.volume = BgmVolume;

        PlayerPrefs.SetFloat(PREF_KEY_BGM_VOLUME, BgmVolume);
    }

    public void SetSfxVolume(float volume)
    {
        SfxVolume = Mathf.Clamp01(volume);

        PlayerPrefs.SetFloat(PREF_KEY_SFX_VOLUME, SfxVolume);
    }

    public void SelectBgm(eBgm bgm)
    {
        Bgm = bgm;
        PlayerPrefs.SetInt(PREF_KEY_BGM, (int)bgm);
        RefreshBgm();
    }

    // 축음기를 놓거나 치웠을 때.
    public void ChangeBgmPlayerCount(int delta)
    {
        mBgmPlayerCount += delta;
        RefreshBgm();
    }

    private void RefreshBgm()
    {
        var clip = mBgmPlayerCount > 0 && Bgm != eBgm.None ? GameInstance.Resource.LoadSync<AudioClip>($"Bgm/{Bgm}") : null;
        if (mAudioSource.clip == clip)
            return;

        mAudioSource.Stop();
        mAudioSource.clip = clip;
        if (clip != null)
            mAudioSource.Play();
    }

    public void Subscribe()
    {

    }

    public void Clear()
    {
        mPlaylist?.Clear();
    }

    public void Destory()
    {
        if(mPlaylist != null)
        {
            mPlaylist.Clear();
            mPlaylist = null;
        }
    }

    public void PlayEffect(AudioClip audioClip)
    {
        mPlaylist.Add(audioClip);
    }

    // 효과음 1회 재생(겹쳐 재생 가능). 옵션의 효과음 볼륨이 곱해진다.
    public void PlaySfx(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null || mSfxSource == null)
            return;

        mSfxSource.PlayOneShot(clip, SfxVolume * volumeScale);
    }

    // 프레임 끝에 가장 중요한 것 하나만 낸다.
    public void PlayUI(eUISound sound)
    {
        if (sound > mUISound)
            mUISound = sound;
    }

    private AudioClip GetUIClip(eUISound sound)
    {
        if (!mUIClips.TryGetValue(sound, out var clip))
            mUIClips[sound] = clip = GameInstance.Resource.LoadSync<AudioClip>($"UISound/{sound}");
        return clip;
    }
}
