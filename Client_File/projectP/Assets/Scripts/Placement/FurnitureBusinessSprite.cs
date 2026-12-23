using UniRx;
using UnityEngine;

// 영업 상태에 따라 그림이 바뀌는 가구(키오스크 켜짐/꺼짐, 출입구 열림/닫힘). PlaceableObject와 같은 오브젝트에 붙인다.
// 그림은 PlaceableObject가 칠한다 — 방향·색 변경으로 그림을 다시 칠해도 현재 상태 그림이 유지되도록 CurrentSprite를 먼저 본다.
// GameInstance가 준비된 뒤 가구 생성 경로(PlacementModel / 가구 테스트 모드)에서 Init()을 부른다.
[RequireComponent(typeof(PlaceableObject))]
public class FurnitureBusinessSprite : MonoBehaviour, IFurnitureStateSprite
{
    [SerializeField] private Sprite mOpenSprite;
    [SerializeField] private Sprite mClosedSprite;

    private PlaceableObject mPlaceable;
    private bool mIsInitialized;
    private bool mIsOpen;

    // 아직 Init 전이면 null → PlaceableObject는 아트 설정(FurnitureVisualData) 그림을 그대로 쓴다.
    public Sprite CurrentSprite => mIsInitialized ? (mIsOpen ? mOpenSprite : mClosedSprite) : null;

    private void Awake()
    {
        mPlaceable = GetComponent<PlaceableObject>();
    }

    public void Init()
    {
        if (mIsInitialized)
            return;

        mIsInitialized = true;
        GameInstance.Model.Business.State
            .Subscribe(state =>
            {
                mIsOpen = state == eBusinessState.Open;
                mPlaceable?.RefreshOrientationSprite();
            })
            .AddTo(this);
    }
}
