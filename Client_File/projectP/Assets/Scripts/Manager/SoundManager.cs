
using System;
using System.Collections.Generic;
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

[RequireComponent(typeof(AudioSource))]
public class SoundManager : MonoBehaviour, IManager
{
    private const string PREF_KEY_BGM_VOLUME = "Option_BgmVolume";
    private const string PREF_KEY_SFX_VOLUME = "Option_SfxVolume";

    [SerializeField] private List<AudioClip> mPlaylist = new List<AudioClip>();

    private AudioSource mAudioSource = null;
    // 효과음 전용 소스. BGM 소스(RequireComponent)와 GetComponent가 헷갈리지 않도록 자식 오브젝트에 둔다.
    private AudioSource mSfxSource = null;
    private readonly Dictionary<eUISound, AudioClip> mUIClips = new Dictionary<eUISound, AudioClip>();
    // 이번 프레임에 낼 UI 효과음.
    private eUISound mUISound;

    public float BgmVolume { get; private set; } = 1f;
    public float SfxVolume { get; private set; } = 1f;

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
