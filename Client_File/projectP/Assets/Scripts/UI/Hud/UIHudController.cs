using UniRx;
using UnityEngine;

// 모든 화면 위에 남는 것(프리팹 UI_HudController): 상단 바, 배치 모드 버튼 줄, 안내 문구, 배달 리뷰 알림.
public class UIHudController : MonoBehaviour
{
    [SerializeField] private UITopbarInfo mTopbarInfo;
    // 상단 바의 배치 모드 버튼 줄(배치 수·되돌리기·초기화·배치 완료). 배치 모드일 때만 보인다.
    [SerializeField] private UIPlacementActionBar mPlacementActionBar;
    [SerializeField] private UIToast mToast;
    [SerializeField] private UIReviewNotice mReviewNotice;

    private bool mIsInitialized;

    public UITopbarInfo Topbar => mTopbarInfo;

    public void Init()
    {
        if (mIsInitialized)
            return;
        mIsInitialized = true;

        mTopbarInfo.Init();
        mPlacementActionBar.Init();
        mToast.Init();
        mReviewNotice.Init();
    }

    // 연구·커피머신·정산처럼 화면 전체를 쓰는 창이 떠 있는 동안 상단 바를 숨긴다. 안내 문구와 리뷰 알림은 그대로 뜬다.
    public void SetTopbarVisible(bool isVisible) => mTopbarInfo.gameObject.SetActive(isVisible);
}
