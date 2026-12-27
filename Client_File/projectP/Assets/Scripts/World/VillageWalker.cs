using UnityEngine;

// 마을 돌길을 오가는 친구. 길 끝에 닿으면 돌아선다. 그림은 오른쪽을 보고 있다.
// 영업 시계가 멈춰도 계속 걷도록 실제 시간을 쓴다.
public class VillageWalker : MonoBehaviour
{
    private const float FRAME_SECONDS = 0.12f;

    [SerializeField] private SpriteRenderer mRenderer;
    [SerializeField] private Sprite[] mFrames;
    [Tooltip("왼쪽부터 순서대로 적은 길의 꺾이는 점(부모 기준 좌표).")]
    [SerializeField] private Vector2[] mPath;
    [Tooltip("초당 가로로 가는 거리(월드 단위).")]
    [SerializeField] private float mSpeed = 0.75f;
    [Tooltip("여럿이 같은 자리에서 걷지 않게 하는 시작 시간 차이(초).")]
    [SerializeField] private float mPhase;

    private bool mIsReady;

    public void Init() => mIsReady = true;

    public void SetTint(Color tint) => mRenderer.color = tint;

    private void Update()
    {
        if (!mIsReady)
            return;

        float time = Time.unscaledTime + mPhase;
        float length = mPath[mPath.Length - 1].x - mPath[0].x;
        float walked = Mathf.Repeat(time * mSpeed, length * 2f);
        bool isReturning = walked > length;
        float x = mPath[0].x + (isReturning ? length * 2f - walked : walked);

        mRenderer.sprite = mFrames[(int)(time / FRAME_SECONDS) % mFrames.Length];
        mRenderer.flipX = isReturning;
        transform.localPosition = new Vector3(Snap(x), Snap(GetPathY(x)), 0f);
    }

    // 꺾이는 점 사이를 부드럽게 잇는다.
    private float GetPathY(float x)
    {
        for (int i = 1; i < mPath.Length; i++)
        {
            if (x <= mPath[i].x)
                return Mathf.SmoothStep(mPath[i - 1].y, mPath[i].y, Mathf.InverseLerp(mPath[i - 1].x, mPath[i].x, x));
        }
        return mPath[mPath.Length - 1].y;
    }

    // 도트 한 칸에 맞춘다.
    private static float Snap(float value) => Mathf.Round(value / WorldMotion.DOT) * WorldMotion.DOT;
}
