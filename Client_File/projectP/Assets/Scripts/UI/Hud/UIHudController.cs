using UnityEngine;
using UniRx;
using Extension;
using UnityEngine.Serialization;

public class UIHudController : MonoBehaviour
{
    [SerializeField] private UITopbarInfo mTopbarInfo;
    // 건축(배치) 모드 조작 안내. 배치 모드일 때만 스스로 켜진다.
    [SerializeField] private UIPlacementControlGuide mPlacementControlGuide;
    // 배치 화면 위쪽 버튼 줄(되돌리기·배치 초기화·배치 완료·배치 수). 배치 모드일 때만 보인다.
    [SerializeField] private UIPlacementActionBar mPlacementActionBar;


    private bool mIsInitialized;
    
    public void Init()
    {
        if (mIsInitialized)
            return;

        mIsInitialized = true;

        mTopbarInfo.Init();

        if (mPlacementControlGuide != null)
            mPlacementControlGuide.Init();

        if (mPlacementActionBar != null)
            mPlacementActionBar.Init();
    }
}
