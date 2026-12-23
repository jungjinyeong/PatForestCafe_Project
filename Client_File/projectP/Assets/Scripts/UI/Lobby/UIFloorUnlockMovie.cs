using Cysharp.Threading.Tasks;
using Extension;
using UniRx;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// 층 해금 연출 영상. 지상층(테라스 T2/T3) 해금 → forest_tree_cafe_v7, 지하층(매장 B1/B2) 해금 → forest_tree_cafe_basement_v3.
// 원본 GIF(Datas/Graphic/UI/Movie)는 Unity가 첫 프레임만 읽으므로, 같은 이름의 MP4(VideoClip, 960x540 12.5fps)로 바꿔
// Addressables 주소 Movie/{파일명}으로 등록해 두었다. GIF를 교체하면 MP4도 다시 만들어야 한다.
// 프리팹 없이 UIRootLobby가 런타임에 붙인다. 모든 UI 위를 덮는 오버레이 캔버스를 스스로 만들고, 화면을 클릭하면 건너뛴다.
public class UIFloorUnlockMovie : MonoBehaviour
{
    private const string ADDRESS_ABOVE_GROUND = "Movie/forest_tree_cafe_v7";
    private const string ADDRESS_BASEMENT = "Movie/forest_tree_cafe_basement_v3";
    private const int SORTING_ORDER = 30000;
    private const int VIDEO_WIDTH = 960;
    private const int VIDEO_HEIGHT = 540;

    private GameObject mRoot;
    private RawImage mScreen;
    private VideoPlayer mPlayer;
    private RenderTexture mRenderTexture;
    private string mLoadedAddress;
    private int mPlayToken;

    public bool IsPlaying => mRoot != null && mRoot.activeSelf;

    private void OnDestroy()
    {
        Stop();

        if (mRoot != null)
            Destroy(mRoot);
        if (mRenderTexture != null)
        {
            mRenderTexture.Release();
            Destroy(mRenderTexture);
        }
    }

    public void Init()
    {
        GameInstance.Model.Floor.FloorUnlocked
            .Subscribe(OnFloorUnlocked)
            .AddTo(this);
    }

    private void OnFloorUnlocked(int floor)
    {
        string address = GetAddress(GameInstance.Model.Floor.GetFloorType(floor));
        if (address != null)
            PlayAsync(address).Forget();
    }

    private static string GetAddress(CTable.eFloorType type)
    {
        switch (type)
        {
            case CTable.eFloorType.Terrace: return ADDRESS_ABOVE_GROUND;
            case CTable.eFloorType.Store: return ADDRESS_BASEMENT;   // 1F는 처음부터 열려 있어 해금되는 매장층은 지하뿐
            default: return null;
        }
    }

    private async UniTaskVoid PlayAsync(string address)
    {
        int token = ++mPlayToken;
        Stop();

        var clip = await GameInstance.Resource.LoadAsync<VideoClip>(address);
        if (clip == null)
            return;

        // 불러오는 동안 이 컴포넌트가 사라졌거나 다른 해금 연출이 시작됐으면 버린다.
        if (this == null || token != mPlayToken)
        {
            GameInstance.Resource.Unload(address);
            return;
        }

        EnsureOverlay();

        mLoadedAddress = address;
        mScreen.enabled = false;    // 첫 프레임이 나오기 전 빈 RenderTexture가 비치지 않도록 검은 배경만 보인다
        mRoot.SetActive(true);
        mPlayer.clip = clip;
        mPlayer.Play();
    }

    private void Stop()
    {
        if (mPlayer != null)
        {
            mPlayer.Stop();
            mPlayer.clip = null;
        }
        if (mRoot != null)
            mRoot.SetActive(false);

        if (mLoadedAddress != null)
        {
            GameInstance.Resource?.Unload(mLoadedAddress);
            mLoadedAddress = null;
        }
    }

    private void EnsureOverlay()
    {
        if (mRoot != null)
            return;

        mRenderTexture = new RenderTexture(VIDEO_WIDTH, VIDEO_HEIGHT, 0, RenderTextureFormat.ARGB32) { name = "FloorUnlockMovie" };
        mRenderTexture.Create();

        // VideoPlayer는 꺼지지 않는 이 오브젝트에 둔다(오버레이를 껐다 켜도 재생 상태가 끊기지 않게).
        mPlayer = gameObject.AddComponent<VideoPlayer>();
        mPlayer.playOnAwake = false;
        mPlayer.isLooping = false;
        mPlayer.skipOnDrop = true;
        mPlayer.audioOutputMode = VideoAudioOutputMode.None;
        mPlayer.renderMode = VideoRenderMode.RenderTexture;
        mPlayer.targetTexture = mRenderTexture;
        mPlayer.started += _ => { if (mScreen != null) mScreen.enabled = true; };
        mPlayer.loopPointReached += _ => Stop();
        mPlayer.errorReceived += (_, message) =>
        {
            Logger.Error($"[UIFloorUnlockMovie] 영상 재생 실패: {message}");
            Stop();
        };

        // UIManager 캔버스와 섞이지 않는 독립 오버레이 캔버스(모든 UI 위).
        mRoot = new GameObject("FloorUnlockMovie", typeof(RectTransform));
        var canvas = mRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SORTING_ORDER;
        var scaler = mRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(VIDEO_WIDTH, VIDEO_HEIGHT);
        scaler.matchWidthOrHeight = 0.5f;
        mRoot.AddComponent<GraphicRaycaster>();

        // 검은 배경 = 화면 전체 입력 차단 + 클릭하면 건너뛰기.
        var bg = CreateChild("Bg", mRoot.transform).AddComponent<Image>();
        bg.color = Color.black;
        var skip = bg.gameObject.AddComponent<Button>();
        skip.transition = Selectable.Transition.None;
        skip.OnSubscribeOnClick(Stop).AddTo(this);

        // 영상은 화면 비율이 달라도 잘리지 않게 16:9로 맞춰 넣는다.
        var screenGo = CreateChild("Screen", mRoot.transform);
        mScreen = screenGo.AddComponent<RawImage>();
        mScreen.texture = mRenderTexture;
        mScreen.raycastTarget = false;
        var fitter = screenGo.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = (float)VIDEO_WIDTH / VIDEO_HEIGHT;

        mRoot.SetActive(false);
    }

    private static GameObject CreateChild(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return go;
    }
}
