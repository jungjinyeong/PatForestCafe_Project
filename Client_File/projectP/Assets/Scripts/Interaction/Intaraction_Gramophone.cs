using UnityEngine;

// 축음기 — 놓여 있으면 고른 배경음악이 흐른다. 꺼져 있을 때 누르면 바로 틀고, 카드에서 곡을 바꾸거나 끄고 이 층의 음량을 정한다.
// 곡은 게임 전체에 하나라서 여러 대를 놓아도 같은 곡이 나온다. 음량은 층마다 따로다(SoundManager).
[RequireComponent(typeof(PlaceableObject))]
public class Intaraction_Gramophone : MonoBehaviour, IPlacedBehaviour, IFurnitureTap, IFurnitureCard
{
    private const float NOTE_SECONDS = 2.4f;
    private const int NOTE_STEPS = 16;
    // 음량은 10%씩 바꾼다.
    private const int VOLUME_STEPS = 10;
    private static readonly string[] NOTE_ICONS = { "world_note", "world_note_pair" };

    [Tooltip("음표가 나오는 자리(나팔 입구).")]
    [SerializeField] private Vector3 mNoteOffset = new Vector3(0f, 1.4f, 0f);

    private PlaceableObject mPlaceable;
    private SpriteRenderer[] mNotes;
    private bool mIsPlaced;
    private int mFloor;
    private bool mIsAnimating;

    private void Awake()
    {
        mPlaceable = GetComponent<PlaceableObject>();
    }

    private void OnDestroy() => SetPlaced(false);

    private void Update()
    {
        bool isPlaying = mIsPlaced && GameInstance.Sound.Bgm != eBgm.None;
        if (isPlaying)
            Animate();
        else if (mIsAnimating)
            StopAnimation();
    }

    public void OnPlaced(int placementId) => SetPlaced(true, GameInstance.Model.Placement.GetFloorOf(placementId));
    public void OnRemoved(int placementId) => SetPlaced(false);

    public bool HandleTap()
    {
        if (GameInstance.Sound.Bgm == eBgm.None)
            GameInstance.Sound.SelectBgm(SoundManager.FirstBgm);
        return false;
    }

    public void BuildCard(WorldCardContent card)
    {
        var sound = GameInstance.Sound;
        bool isPlaying = sound.Bgm != eBgm.None;
        card.Status = isPlaying ? Localize.Format("Card_MusicPlaying", GetName(sound.Bgm)) : Localize.Get("Card_MusicOff");
        foreach (var bgm in SoundManager.BgmList)
        {
            card.Options.Add(new WorldCardOption
            {
                Icon = GameIcons.Get(NOTE_ICONS[0]),
                Name = GetName(bgm),
                IsSelected = sound.Bgm == bgm,
                OnClick = () => GameInstance.Sound.SelectBgm(bgm),
            });
        }
        card.Stepper = new WorldCardStepper
        {
            Text = Localize.Format("Card_MusicVolume", GameInstance.Model.Floor.GetName(mFloor), Mathf.RoundToInt(sound.GetFloorVolume(mFloor) * 100f)),
            OnDecrease = () => StepVolume(-1),
            OnIncrease = () => StepVolume(1),
        };
        if (isPlaying)
            card.AddButton(Localize.Get("Card_BtnMusicOff"), () => GameInstance.Sound.SelectBgm(eBgm.None), eCardButtonStyle.Main);
    }

    private static string GetName(eBgm bgm) => Localize.Get("Bgm_" + bgm);

    private void StepVolume(int delta)
    {
        int step = Mathf.RoundToInt(GameInstance.Sound.GetFloorVolume(mFloor) * VOLUME_STEPS) + delta;
        GameInstance.Sound.SetFloorVolume(mFloor, step / (float)VOLUME_STEPS);
    }

    // floor: 놓을 때만 준다. 치울 때는 배치 기록이 이미 없을 수 있어 놓을 때의 층을 쓴다(가구는 층을 넘어 옮기지 못한다).
    private void SetPlaced(bool isPlaced, int floor = 0)
    {
        if (mIsPlaced == isPlaced)
            return;
        mIsPlaced = isPlaced;
        if (isPlaced)
            mFloor = floor;
        // 게임을 다시 시작할 때는 SoundManager가 먼저 사라질 수 있다.
        if (GameInstance.Sound != null)
            GameInstance.Sound.ChangeBgmPlayerCount(mFloor, isPlaced ? 1 : -1);
    }

    // 몸통은 한 칸씩 들썩이고 음표 두 개가 번갈아 떠오른다.
    private void Animate()
    {
        mIsAnimating = true;
        mNotes ??= CreateNotes();
        mPlaceable.SetHopHeight(WorldMotion.Breathe(0f));
        for (int i = 0; i < mNotes.Length; i++)
        {
            int step = (int)(Mathf.Repeat(Time.unscaledTime / NOTE_SECONDS + i / (float)mNotes.Length, 1f) * NOTE_STEPS);
            // 좌우로 한 칸씩 오가며 올라가고, 마지막 4분의 1은 사라져 있다.
            float x = step / 2 % 2 == 0 ? 0f : WorldMotion.DOT;
            float side = i % 2 == 0 ? -4f : 4f;
            mNotes[i].transform.localPosition = mNoteOffset + new Vector3(side * WorldMotion.DOT + x, step * WorldMotion.DOT, 0f);
            mNotes[i].enabled = step < NOTE_STEPS * 3 / 4;
        }
    }

    private void StopAnimation()
    {
        mIsAnimating = false;
        mPlaceable.SetHopHeight(0f);
        foreach (var note in mNotes)
            note.enabled = false;
    }

    private SpriteRenderer[] CreateNotes()
    {
        var notes = new SpriteRenderer[NOTE_ICONS.Length];
        for (int i = 0; i < notes.Length; i++)
        {
            var go = new GameObject("Note" + i);
            go.transform.SetParent(transform, false);
            notes[i] = go.AddComponent<SpriteRenderer>();
            notes[i].sprite = GameIcons.Get(NOTE_ICONS[i]);
            notes[i].sharedMaterial = mPlaceable.Picture.sharedMaterial;
            notes[i].sortingLayerID = mPlaceable.Picture.sortingLayerID;
            notes[i].sortingOrder = mPlaceable.Picture.sortingOrder + 1;
        }
        return notes;
    }
}
