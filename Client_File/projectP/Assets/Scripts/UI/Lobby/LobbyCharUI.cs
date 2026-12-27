using UnityEngine;

// 손님 몸에 붙는 표시: 머리 위 아이콘(고른 빵·주문한 음료), 손에 든 빵과 음료, 결제할 때 튀는 동전.
public class LobbyCharUI : MonoBehaviour
{
    [Header("Head Icon")]
    [SerializeField] private Vector3 mHeadIconOffset = new Vector3(0f, 1.1f, 0f);

    [Header("Hands")]
    [SerializeField] private SpriteRenderer mBreadRenderer;
    [SerializeField] private SpriteRenderer mDrinkRenderer;

    [Header("Coin")]
    [SerializeField] private SpriteRenderer mCoinRenderer;
    [SerializeField] private float mCoinSeconds = 0.6f;
    [SerializeField] private float mCoinRise = 0.5f;

    private WorldBadge mHeadIcon;
    private Vector3 mCoinStart;
    private float mCoinElapsed = -1f;

    private void Awake()
    {
        mCoinStart = mCoinRenderer.transform.localPosition;
        ClearAll();
    }

    private void Update()
    {
        if (mCoinElapsed < 0f)
            return;

        mCoinElapsed += Time.deltaTime;
        if (mCoinElapsed >= mCoinSeconds)
        {
            StopPaymentEffect();
            return;
        }
        float ratio = mCoinElapsed / mCoinSeconds;
        mCoinRenderer.transform.localPosition = mCoinStart + new Vector3(0f, mCoinRise * ratio * (2f - ratio), 0f);
    }

    public void SetHeadIcon(Sprite icon)
    {
        mHeadIcon ??= WorldBadge.Create(transform, mHeadIconOffset);
        mHeadIcon?.Show(icon);
    }

    public void ClearHeadIcon() => mHeadIcon?.Hide();

    public void SetBreadSprite(Sprite sprite) => SetHand(mBreadRenderer, sprite);

    public void SetDrinkSprite(Sprite sprite) => SetHand(mDrinkRenderer, sprite);

    // 결제한 순간 동전이 머리 옆에서 튀어 오른다.
    public void PlayCoin()
    {
        mCoinElapsed = 0f;
        mCoinRenderer.transform.localPosition = mCoinStart;
        mCoinRenderer.gameObject.SetActive(true);
    }

    public void StopPaymentEffect()
    {
        mCoinElapsed = -1f;
        mCoinRenderer.gameObject.SetActive(false);
    }

    public void ClearAll()
    {
        ClearHeadIcon();
        SetBreadSprite(null);
        SetDrinkSprite(null);
        StopPaymentEffect();
    }

    private static void SetHand(SpriteRenderer renderer, Sprite sprite)
    {
        renderer.sprite = sprite;
        renderer.gameObject.SetActive(sprite != null);
    }
}
