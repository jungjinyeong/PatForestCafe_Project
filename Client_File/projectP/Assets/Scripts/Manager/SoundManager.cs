
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(AudioSource))]
public class SoundManager : MonoBehaviour, IManager
{
    private const string PREF_KEY_BGM_VOLUME = "Option_BgmVolume";
    private const string PREF_KEY_SFX_VOLUME = "Option_SfxVolume";

    [SerializeField] private List<AudioClip> mPlaylist = new List<AudioClip>();

    private AudioSource mAudioSource = null;
    // 효과음 전용 소스. BGM 소스(RequireComponent)와 GetComponent가 헷갈리지 않도록 자식 오브젝트에 둔다.
    private AudioSource mSfxSource = null;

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
}
