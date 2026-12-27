using UniRx;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 로비 포스트프로세싱 낮/밤 연동 + 비네트 액자 맞춤.
// 낮 Volume(Global, weight 1 고정)이 기본 색감·비네트·블룸을 깔고, 밤 Volume(Global, 더 높은 priority)의 weight를
// DayNightManager.NightAlpha(0=낮, 1=밤)로 맞춰 밤 프로필 값으로 섞는다(마을은 밤 그림이 따로 있어 섞지 않는다). 효과 수치는 각 Volume 프로필에서 조절한다.
// 비네트는 기본이 화면 정중앙 기준이라 대부분 액자 테두리에 가려진다. mFitVignetteToFrame을 켜면 런타임에 만든
// 최상위 priority Volume(비네트 center만 override)으로 중심을 액자 안쪽 가운데에 맞춘다(Play 중에도 켜고 끄며 비교 가능).
// UI 캔버스는 Screen Space - Overlay라 포스트프로세싱 영향을 받지 않는다.
// GameInstance.DayNight 의존이므로 GameModeLobby+FSM.OnEnterInit에서 Init()을 부른다. 액자는 UIRootLobby.Init이 넘겨준다.
public class LobbyPostProcessController : MonoBehaviour
{
    private const float VIGNETTE_FIT_PRIORITY = 100f;

    [SerializeField] private Volume mNightVolume;

    [Header("Vignette")]
    [Tooltip("켜면 비네트 중심을 액자 안쪽 가운데에 맞춘다. 끄면 화면 정중앙(프로필 값). Play 중에도 바꿔 가며 비교할 수 있다.")]
    [SerializeField] private bool mFitVignetteToFrame = true;

    private LobbyViewFrame mViewFrame;
    private Volume mVignetteFitVolume;
    private VolumeProfile mVignetteFitProfile;
    private Vignette mVignetteFit;

    private void OnDestroy()
    {
        if (mVignetteFitProfile == null)
            return;

        foreach (var component in mVignetteFitProfile.components)
            Destroy(component);
        Destroy(mVignetteFitProfile);
    }

    public void Init()
    {
        if (mNightVolume != null && GameInstance.DayNight != null)
        {
            GameInstance.DayNight.NightAlpha
                .CombineLatest(GameInstance.Model.Floor.ViewingFloor, (alpha, floor) => IsVillage(floor) ? 0f : Mathf.Clamp01(alpha))
                .Subscribe(weight => mNightVolume.weight = weight)
                .AddTo(this);
        }

        CreateVignetteFitVolume();

        // 액자 위치는 해상도·레이아웃에 따라 바뀔 수 있으니 매 프레임 끝에 맞춘다(값이 같으면 건드리지 않는다).
        Observable.EveryLateUpdate()
            .Subscribe(_ => UpdateVignetteFit())
            .AddTo(this);
    }

    public void SetViewFrame(LobbyViewFrame viewFrame)
    {
        mViewFrame = viewFrame;
    }

    private static bool IsVillage(int floor) => GameInstance.Model.Floor.GetFloorType(floor) == CTable.eFloorType.Village;

    private void CreateVignetteFitVolume()
    {
        if (mVignetteFitVolume != null)
            return;

        mVignetteFitProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        mVignetteFitProfile.name = "Runtime_VignetteFit";
        mVignetteFit = mVignetteFitProfile.Add<Vignette>();
        mVignetteFit.center.Override(new Vector2(0.5f, 0.5f));

        var go = new GameObject("Volume_VignetteFit");
        go.transform.SetParent(transform, false);
        mVignetteFitVolume = go.AddComponent<Volume>();
        mVignetteFitVolume.isGlobal = true;
        mVignetteFitVolume.priority = VIGNETTE_FIT_PRIORITY;
        mVignetteFitVolume.sharedProfile = mVignetteFitProfile;
        mVignetteFitVolume.weight = 0f;
    }

    private void UpdateVignetteFit()
    {
        if (mVignetteFitVolume == null)
            return;

        var center = new Vector2(0.5f, 0.5f);
        bool fit = mFitVignetteToFrame && mViewFrame != null && mViewFrame.TryGetInnerViewportCenter(out center);

        float weight = fit ? 1f : 0f;
        if (mVignetteFitVolume.weight != weight)
            mVignetteFitVolume.weight = weight;

        if (fit && mVignetteFit.center.value != center)
            mVignetteFit.center.value = center;
    }
}
