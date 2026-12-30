using CTable;
using TMPro;
using UnityEngine;

// 밭·목장의 칸 하나. 심은 것을 그리고, 할 일이 있을 때만 말풍선(더하기·수확할 재료·상자·직원·돌보기)을 띄운다. 열린 칸의 이름표("1번 젖소")는 그림 아래에 늘 보인다.
// 칸 테두리와 진행 막대는 없다. 진행은 카드에서 본다. 동물은 칸 둘레를 돌아다니고, 콜라이더·말풍선·카드가 함께 따라간다.
public class FarmSlotView : MonoBehaviour, IWorldTarget
{
    // 칸마다 움직임이 어긋나게 하는 시간 차이(초).
    private const float MOTION_PHASE = 0.37f;
    // 누를 수 있는 범위가 그림보다 사방으로 넓은 정도.
    private const float PICK_PADDING = 0.25f;

    [Tooltip("칸 번호(1~6).")]
    [SerializeField] private int mIndex = 1;
    [SerializeField] private SpriteRenderer mBody;
    [SerializeField] private CropVisualTable mVisuals;
    [Tooltip("잠긴 칸의 팻말에 적히는 여는 비용. 다음에 열 칸에만 보인다.")]
    [SerializeField] private TextMeshPro mCostText;
    [Tooltip("직원이 수확하러 와서 서는 자리.")]
    [SerializeField] private Transform mWorkPoint;

    private AnimalWander mWander;
    private BoxCollider2D mCollider;
    private WorldBadge mBadge;
    private WorldNameTag mNameTag;
    // 이름표에 지금 적혀 있는 것(-1 = 아직 안 적음).
    private int mNamedTid = -1;
    private eLanguage mNamedLanguage;
    private Vector3 mBodyPosition;
    private bool mIsPressed;

    public FarmSlotData Slot { get; private set; }

    public Transform TargetTransform => this != null ? transform : null;
    // 흔들리거나 뛰는 동안에도 제자리로 답한다(붙어 있는 카드가 흔들리지 않게).
    public Bounds TargetBounds
    {
        get
        {
            var picture = mBody.sprite != null ? mBody.sprite.bounds : new Bounds(Vector3.zero, Vector3.one);
            return new Bounds(transform.TransformPoint(mBodyPosition + picture.center), Vector3.Scale(picture.size, transform.lossyScale));
        }
    }

    // 열린 칸은 이름표가 늘 붙어 있으므로 커서를 올렸을 때의 이름표는 띄우지 않는다.
    public string TargetName => Slot.IsUnlocked.Value ? null : FarmModel.GetSlotName(Slot);

    public SpriteRenderer TargetRenderer => mBody;
    public bool HasClaim => Slot != null && Slot.State.Value == eFarmSlotState.Ready;

    // 지금 키우는 것이 돌아다니는 속도. 작물과 벌통은 0.
    private float WanderSpeed => Slot.IsUnlocked.Value ? mVisuals.GetWanderSpeed(Slot.ItemTid.Value) : 0f;

    private bool IsNextLocked => !Slot.IsUnlocked.Value && GameInstance.Model.Farm.GetNextSlotIndex(Slot.Place) == Slot.Index;

    public void Init(eIngredientPlace place)
    {
        Slot = GameInstance.Model.Farm.GetSlot(place, mIndex);
        mBodyPosition = mBody.transform.localPosition;
        mWander = new AnimalWander(transform);
        mCollider = GetComponent<BoxCollider2D>();
        // 첫 그림부터 SetSprite를 거쳐 누를 수 있는 범위가 맞춰지게 한다.
        mBody.sprite = null;
        // 여는 비용은 칸마다 정해져 있어 한 번만 쓴다.
        mCostText.text = TextFormat.Gold(FarmModel.GetSlotCost(place, mIndex));
    }

    // 직원이 와서 서는 자리. 돌아다니는 동물에게는 직원이 오는 쪽 옆에 선다.
    public Vector3 GetWorkPosition(Vector3 from)
    {
        if (mWorkPoint == null)
            return transform.position;

        var offset = mWorkPoint.position - transform.position;
        if (WanderSpeed > 0f && from.x < transform.position.x)
            offset.x = -offset.x;
        return transform.position + offset;
    }

    private void Update()
    {
        if (Slot == null || GameInstance.Model?.Farm == null)
            return;

        bool isUnlocked = Slot.IsUnlocked.Value;
        var state = Slot.State.Value;
        bool isNextLocked = IsNextLocked;
        SetSprite(!isUnlocked ? mVisuals.LockedSprite : state == eFarmSlotState.Empty ? mVisuals.EmptySprite
            : mVisuals.GetSprite(Slot.ItemTid.Value, state == eFarmSlotState.Ready ? 1f : Slot.Ratio));

        // 잠긴 칸은 다음에 열 칸만 팻말로 보인다. 나머지는 빈 들판이고 눌리지 않는다.
        mBody.enabled = isUnlocked || isNextLocked;
        mCollider.enabled = mBody.enabled;

        Wander(state);
        Move(isUnlocked && state != eFarmSlotState.Empty, state);

        mCostText.gameObject.SetActive(isNextLocked);

        RefreshBadge(isUnlocked, state);
        RefreshNameTag(isUnlocked);
    }

    public void SetPressed(bool isPressed) => mIsPressed = isPressed;

    public bool HandleTap()
    {
        if (!Slot.IsUnlocked.Value)
            return false;

        switch (Slot.State.Value)
        {
            case eFarmSlotState.Empty:
                LobbyNavigator.OpenChat(Slot);
                return true;
            case eFarmSlotState.Ready:
                Harvest();
                return true;
            case eFarmSlotState.Growing:
                // 맡은 직원이 있으면 누르는 것만으로 돌본다. 이어서 카드도 연다.
                if (GameInstance.Model.Staff.GetWorker(Slot.Post) != null)
                    Care();
                return false;
            default:
                return false;
        }
    }

    public string GetBubbleText() => null;
    public WorldCardButton GetBubbleButton() => null;

    public bool BuildCard(WorldCardContent card)
    {
        if (Slot == null)
            return false;

        var model = GameInstance.Model;
        card.Title = FarmModel.GetSlotName(Slot);
        if (!Slot.IsUnlocked.Value)
        {
            BuildLockedCard(card);
            return true;
        }

        int itemTid = Slot.ItemTid.Value;
        var worker = model.Staff.GetWorker(Slot.Post);
        card.Title = Localize.Format("Card_SlotTitle", FarmModel.GetSlotName(Slot), model.Storage.GetName(itemTid));

        void Change() => LobbyNavigator.OpenChat(Slot);
        if (Slot.State.Value == eFarmSlotState.Paused)
        {
            card.Status = Localize.Get("Card_SlotPaused");
            card.IsWarning = true;
            card.AddButton(Localize.Get("Card_BtnStorage"), () => LobbyNavigator.OpenStorage(itemTid), eCardButtonStyle.Main);
        }
        else if (Slot.State.Value == eFarmSlotState.Ready)
        {
            card.Status = Localize.Get("Card_SlotReady");
            card.Progress = 1f;
            card.AddButton(Localize.Format("Card_BtnHarvest", Slot.BaseYield), Harvest, eCardButtonStyle.Main);
            card.AddButton(Localize.Get("Card_BtnStaff"), () => LobbyNavigator.OpenStaff(Slot.Post));
        }
        else
        {
            int level = worker != null ? worker.Level.Value : 1;
            card.Status = Localize.Format("Card_SlotGrowing", TextFormat.Seconds(Slot.SecondsLeft), Slot.BaseYield * level);
            card.Progress = Slot.Ratio;
            if (worker == null)
                card.AddButton(Localize.Get("Card_BtnStaff"), () => LobbyNavigator.OpenStaff(Slot.Post), eCardButtonStyle.Main);
            else if (Slot.IsCaring)
                card.AddButton(Localize.Format("Card_Caring", TextFormat.Seconds(Slot.CareLeft)), null, eCardButtonStyle.Main, string.Empty);
            else if (Slot.CareCooldownLeft > 0f)
                card.AddButton(Localize.Format("Card_CareWait", TextFormat.Seconds(Slot.CareCooldownLeft)), null, eCardButtonStyle.Main, string.Empty);
            else
                card.AddButton(Localize.Get("Card_BtnCare"), Care, eCardButtonStyle.Main);
        }

        card.AddLine(Localize.Get("Side_Storage"), Localize.Format("Common_CountOf", model.Storage.GetCount(itemTid), Balance.StorageMax), () => LobbyNavigator.OpenStorage(itemTid));
        card.AddLine(Localize.Get("Card_Worker"), worker != null ? Localize.Format("Staff_NameLevel", worker.Name, worker.Level.Value) : Localize.Get("Common_None"));
        card.AddLine(Localize.Get("Card_UsedFor"), IngredientUse.GetSummary(itemTid));
        card.AddButton(Localize.Get("Card_BtnChangeSeed"), Change);
        return true;
    }

    private void Harvest()
    {
        if (GameInstance.Model.Farm.Harvest(Slot) > 0)
            GameInstance.Sound.PlayUI(eUISound.Get);
    }

    private void Care()
    {
        if (GameInstance.Model.Farm.TryCare(Slot))
            GameInstance.Sound.PlayUI(eUISound.Get);
    }

    // 그림이 바뀌면 누를 수 있는 범위도 그 크기로 맞춘다.
    private void SetSprite(Sprite sprite)
    {
        if (mBody.sprite == sprite)
            return;
        mBody.sprite = sprite;
        if (sprite == null)
            return;
        mCollider.offset = mBodyPosition + sprite.bounds.center;
        mCollider.size = (Vector2)sprite.bounds.size + Vector2.one * (PICK_PADDING * 2f);
    }

    // 동물은 자라는 동안 돌아다닌다. 받을 것이 있거나 쉬거나, 유저가 보고 있으면(누름·커서·카드) 그 자리에 선다.
    private void Wander(eFarmSlotState state)
    {
        float speed = WanderSpeed;
        if (speed <= 0f)
            mWander.ReturnHome();
        else if (state == eFarmSlotState.Growing && !mIsPressed && !IsFocused())
            mWander.Move(speed);
        mBody.flipX = mWander.IsFacingRight;
    }

    private bool IsFocused()
    {
        var root = GameInstance.UI.Get<UIRootLobby>(eUIType.RootLobby);
        return root != null && root.Overlay.IsFocused(this);
    }

    // 작물은 바람에 흔들리고, 동물은 숨 쉬다가 받을 것이 생기면 뛴다. 누르고 있으면 한 칸 내려간다.
    private void Move(bool isPlanted, eFarmSlotState state)
    {
        bool isRanch = Slot.Place == eIngredientPlace.Ranch;
        float phase = mIndex * MOTION_PHASE;
        float height = mIsPressed ? -WorldMotion.DOT : 0f;
        if (isPlanted && isRanch)
            height += state == eFarmSlotState.Ready ? WorldMotion.Hop() : state == eFarmSlotState.Growing ? WorldMotion.Breathe(phase) : 0f;

        float angle = isPlanted && !isRanch ? WorldMotion.Sway(phase) : 0f;
        mBody.transform.SetLocalPositionAndRotation(mBodyPosition + new Vector3(0f, height, 0f), Quaternion.Euler(0f, 0f, angle));
    }

    private void BuildLockedCard(WorldCardContent card)
    {
        var farm = GameInstance.Model.Farm;
        card.Status = Localize.Get("Card_Locked");
        if (!IsNextLocked)
        {
            card.AddLine(Localize.Get("Card_Need"), Localize.Format("Card_SlotOrder", farm.GetNextSlotIndex(Slot.Place)));
            return;
        }

        long cost = FarmModel.GetSlotCost(Slot.Place, Slot.Index);
        string reason = FurnitureCard.GetLockReason(FarmModel.GetSlotStage(Slot.Place, Slot.Index), cost);
        card.AddLine(Localize.Get("Card_UnlockCost"), TextFormat.Gold(cost));
        if (reason != null)
            card.AddLine(Localize.Get("Card_Need"), reason);
        card.AddButton(Localize.Get("Common_Unlock"), () => farm.TryBuySlot(Slot.Place), eCardButtonStyle.Main, reason);
    }

    private void RefreshBadge(bool isUnlocked, eFarmSlotState state)
    {
        if (!isUnlocked)
        {
            mBadge?.Hide();
            return;
        }

        var storage = GameInstance.Model.Storage;
        switch (state)
        {
            case eFarmSlotState.Empty:
                Show(GameIcons.Get("world_plus"), false, eBadgeMark.None);
                break;
            case eFarmSlotState.Ready:
                Show(storage.GetIcon(Slot.ItemTid.Value), true, eBadgeMark.None, TextFormat.Gain(Slot.BaseYield));
                break;
            case eFarmSlotState.Paused:
                Show(GameIcons.Get("world_box"), true, eBadgeMark.Bang);
                break;
            default:
                if (Slot.IsCaring)
                    Show(GameIcons.Get("world_up"), false, eBadgeMark.None);
                else if (GameInstance.Model.Staff.GetWorker(Slot.Post) == null)
                    Show(GameIcons.Get("world_staff"), false, eBadgeMark.None);
                else
                    mBadge?.Hide();
                break;
        }
    }

    // 열린 칸에만 붙인다. 매 프레임 불리므로 글자는 심은 것이나 언어가 바뀔 때만 다시 쓴다.
    private void RefreshNameTag(bool isUnlocked)
    {
        if (!isUnlocked)
            return;

        if (mNameTag == null)
        {
            mNameTag = WorldNameTag.Create(transform);
            if (mNameTag == null)
                return;
        }

        mNameTag.SetPosition(mBodyPosition + new Vector3(0f, mBody.sprite != null ? mBody.sprite.bounds.min.y : 0f, 0f));

        int itemTid = Slot.ItemTid.Value;
        var language = Localize.Language.Value;
        if (mNamedTid == itemTid && mNamedLanguage == language)
            return;
        mNamedTid = itemTid;
        mNamedLanguage = language;
        mNameTag.SetText(FarmModel.GetGrowerName(Slot));
    }

    // 말풍선은 지금 그림의 위 끝에 붙는다(작물마다 키가 다르다).
    private void Show(Sprite icon, bool isYellow, eBadgeMark mark, string text = null)
    {
        mBadge ??= WorldBadge.Create(transform, Vector3.zero);
        if (mBadge == null)
            return;
        mBadge.SetPosition(mBodyPosition + new Vector3(0f, mBody.sprite != null ? mBody.sprite.bounds.max.y : 0f, 0f));
        mBadge.Show(icon, isYellow, mark, text);
    }
}
