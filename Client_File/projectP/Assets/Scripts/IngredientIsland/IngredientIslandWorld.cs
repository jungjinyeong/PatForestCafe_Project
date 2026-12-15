using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UniRx;

// 가공섬 월드(계절별 클로버섬 프리팹 + 전용 카메라). UIRootIngredientIsland가 만들고 열기/닫기에 맞춰 Show/Hide를 부른다.
// - 로비 월드와 겹치지 않게 먼 좌표(WORLD_ORIGIN)에 둔다. 씬에 미리 배치하지 않는다.
// - 보이는 동안 메인(로비) 카메라를 끄고 전용 카메라(직교 Size 4.32 = 1536×864 아트, PPU 100)를 켠다.
//   메인 카메라가 꺼지면 Camera.main이 null이라 InputManager(손님·디저트 진열대 클릭)는 쉬고, 로비 휠 줌도 멈춘다.
// - 계절 프리팹 주소는 Season.csv IslandPrefab(Addressables). 일차가 바뀌어 계절이 바뀌면 보이는 중엔 바로, 아니면 다음 Show 때 교체한다.
//   주소가 비어 있으면 섬을 비운다(경고 로그).
// - 건물 클릭: Collider2D + IslandFacilityObject. 섬이 로비와 멀리 떨어져 있어 레이어 마스크 없이 OverlapPointAll로 찾고,
//   겹친 곳은 위에 그려진(sortingOrder가 큰) 건물을 고른다.
public class IngredientIslandWorld : MonoBehaviour
{
    private static readonly Vector3 WORLD_ORIGIN = new Vector3(0f, -1000f, 0f);
    private const float CAMERA_SIZE = 4.32f;
    private const float CAMERA_Z = -10f;

    private Camera mCamera;
    private Transform mContent;
    private Camera mHiddenMainCamera;
    private Action<IslandFacilityObject> mOnClickFacility;

    private GameObject mInstance;
    private string mLoadedAddress;               // 지금 화면에 있는 계절 프리팹 주소
    private string mWantedAddress;               // 마지막으로 요청된 계절 주소 (로딩이 끝났을 때 이것과 같아야 적용)
    private readonly HashSet<string> mPendingLoads = new HashSet<string>(); // 같은 주소를 두 번 로드하지 않게
    private bool mIsVisible;
    private bool mIsDaySubscribed;
    private readonly SerialDisposable mClickTick = new SerialDisposable();

    private void Awake()
    {
        mClickTick.AddTo(this);
    }

    private void OnDestroy()
    {
        RestoreMainCamera();
        mWantedAddress = null;
        UnloadCurrent();
    }

    public static IngredientIslandWorld Create(Action<IslandFacilityObject> onClickFacility)
    {
        var go = new GameObject("IngredientIslandWorld");
        go.transform.position = WORLD_ORIGIN;
        var world = go.AddComponent<IngredientIslandWorld>();
        world.Setup(onClickFacility);
        return world;
    }

    public void Show()
    {
        mIsVisible = true;

        var main = Camera.main;
        if (main != null && main != mCamera)
        {
            mHiddenMainCamera = main;
            mHiddenMainCamera.enabled = false;
        }
        mCamera.enabled = true;
        mContent.gameObject.SetActive(true);

        if (!mIsDaySubscribed)
        {
            mIsDaySubscribed = true;
            GameInstance.Model.Business.Day
                .Subscribe(_ => { if (mIsVisible) RefreshSeason(); })
                .AddTo(this);
        }
        RefreshSeason();

        mClickTick.Disposable = Observable.EveryUpdate().Subscribe(_ => CheckClick());
    }

    public void Hide()
    {
        mIsVisible = false;
        mClickTick.Disposable = null;

        if (mCamera != null)
            mCamera.enabled = false;
        if (mContent != null)
            mContent.gameObject.SetActive(false);
        RestoreMainCamera();
    }

    private void Setup(Action<IslandFacilityObject> onClickFacility)
    {
        mOnClickFacility = onClickFacility;

        var content = new GameObject("Content");
        mContent = content.transform;
        mContent.SetParent(transform, false);
        content.SetActive(false);

        var camGo = new GameObject("IslandCamera");
        camGo.transform.SetParent(transform, false);
        camGo.transform.localPosition = new Vector3(0f, 0f, CAMERA_Z);
        mCamera = camGo.AddComponent<Camera>();
        mCamera.orthographic = true;
        mCamera.orthographicSize = CAMERA_SIZE;
        mCamera.clearFlags = CameraClearFlags.SolidColor;
        mCamera.backgroundColor = Color.black;
        mCamera.nearClipPlane = 0.3f;
        mCamera.farClipPlane = 100f;
        mCamera.enabled = false;
        // 로비 낮/밤 Volume(색 보정)이 섬에 먹지 않게 한다.
        mCamera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
    }

    private void RestoreMainCamera()
    {
        if (mHiddenMainCamera != null)
            mHiddenMainCamera.enabled = true;
        mHiddenMainCamera = null;
    }

    private void RefreshSeason()
    {
        var season = GameInstance.Model.Business.CurrentSeason;
        string address = season?.IslandPrefab;
        mWantedAddress = address;

        if (string.IsNullOrEmpty(address))
        {
            Logger.Warning($"[IngredientIslandWorld] Season.csv IslandPrefab이 비어 있습니다 (계절 Tid {season?.Tid}). 섬을 비웁니다.");
            UnloadCurrent();
            return;
        }

        // 이미 떠 있거나 로딩 중인 주소면 새로 로드하지 않는다(로딩 중인 다른 계절은 끝날 때 mWantedAddress와 달라 버려진다).
        if (address == mLoadedAddress || mPendingLoads.Contains(address))
            return;

        LoadSeason(address);
    }

    private async void LoadSeason(string address)
    {
        mPendingLoads.Add(address);
        var prefab = await GameInstance.Resource.LoadAsync<GameObject>(address);
        mPendingLoads.Remove(address);

        // 로딩 중에 파괴됐거나 그 사이 다른 계절이 요청됐으면 이번 결과는 버린다.
        if (this == null || address != mWantedAddress)
        {
            if (prefab != null && GameInstance.Resource != null)
                GameInstance.Resource.Unload(address);
            return;
        }

        if (prefab == null)
        {
            Logger.Warning($"[IngredientIslandWorld] 섬 프리팹을 불러오지 못했습니다: {address}");
            return;
        }

        UnloadCurrent();
        mInstance = Instantiate(prefab, mContent, false);
        mLoadedAddress = address;
    }

    private void UnloadCurrent()
    {
        if (mInstance != null)
            Destroy(mInstance);
        mInstance = null;

        if (!string.IsNullOrEmpty(mLoadedAddress) && GameInstance.Resource != null)
            GameInstance.Resource.Unload(mLoadedAddress);
        mLoadedAddress = null;
    }

    private void CheckClick()
    {
        if (Pointer.current == null || !Pointer.current.press.wasPressedThisFrame)
            return;

        // 섬 위에 뜬 UI(버튼·팝업)를 누른 클릭이 뒤의 건물까지 누르지 않게 한다.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        Vector2 worldPos = mCamera.ScreenToWorldPoint(Pointer.current.position.ReadValue());
        IslandFacilityObject top = null;
        int topOrder = int.MinValue;
        foreach (var col in Physics2D.OverlapPointAll(worldPos))
        {
            var facility = col.GetComponentInParent<IslandFacilityObject>();
            if (facility == null)
                continue;

            var sr = facility.GetComponent<SpriteRenderer>();
            int order = sr != null ? sr.sortingOrder : 0;
            if (order > topOrder)
            {
                top = facility;
                topOrder = order;
            }
        }

        if (top != null)
            mOnClickFacility?.Invoke(top);
    }
}
