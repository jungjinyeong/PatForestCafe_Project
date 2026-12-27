using System;
using Extension;
using UniRx;
using UnityEngine;

// 층 이동 패널의 조리실·밭·목장 버튼. 멈춘 곳이 있으면 느낌표, 지금 있는 곳은 흰 칸이다.
public class UIPlaceButton : MonoBehaviour
{
    [SerializeField] private UIButtonEx mButton;
    [SerializeField] private GameObject mCurrentMark;
    [SerializeField] private GameObject mBangMark;

    public void Init(Action onClick) => mButton.OnSubscribeOnClick(onClick).AddTo(this);

    public void Set(bool isCurrent, bool isStopped)
    {
        mCurrentMark.SetActive(isCurrent);
        mBangMark.SetActive(isStopped);
    }
}
