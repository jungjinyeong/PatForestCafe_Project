using System;
using System.Linq;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 직원 칸을 누르면 패널 왼쪽에 뜨는 말풍선. 꼬리가 고른 직원 칸을 가리키고, 그 직원의 정보와 레벨업, 보낼 곳을 보여 준다.
public class UIStaffBubble : MonoBehaviour
{
    // 말풍선 위 끝에서 꼬리까지. 꼬리가 얼굴과 이름 옆에 온다.
    private const float TAIL_TOP = 34f;
    // 꼬리가 말풍선의 둥근 모서리에 걸리지 않게 두는 간격.
    private const float TAIL_EDGE = 14f;
    // 상단 바와 화면 아래 끝에서 띄우는 간격.
    private const float TOP_EDGE = 40f;
    private const float BOTTOM_EDGE = 8f;

    [SerializeField] private RectTransform mTail;
    [SerializeField] private UIButtonEx mBtnClose;

    [Header("Info")]
    [SerializeField] private UIPixelIcon mPortrait;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextPost;
    [SerializeField] private UIInfoRow mRowWage;
    [SerializeField] private UIInfoRow mRowToday;
    [SerializeField] private UIActionButton mBtnLevelUp;

    [Header("Send")]
    [SerializeField] private TextMeshProUGUI mTextQuestion;
    [SerializeField] private RectTransform mPostViewport;
    [SerializeField] private RectTransform mPostContent;
    [SerializeField] private UIStaffPostRow mPostTemplate;
    [SerializeField] private UIActionButton mBtnSend;

    private readonly SerialDisposable mRising = new SerialDisposable();
    private UITemplateList<UIStaffPostRow> mPostRows;
    private Action mOnClose;
    private RectTransform mRect;
    private RectTransform mParent;
    private RectTransform mCell;
    private RectTransform mCellViewport;
    private StaffData mStaff;
    // 고른 보낼 곳. 아직 고르지 않았으면 null.
    private eStaffPost? mDestination;
    // 목록을 뺀 말풍선의 높이와, 목록이 스크롤 없이 늘어나는 최대 높이.
    private float mBaseHeight;
    private float mListMaxHeight;
    private int mPostCount = -1;
    // 열릴 때 아래에서 올라오는 동안 제자리에서 벗어난 높이.
    private float mOffsetY;

    // UISideStaffView.Init()에서 한 번 부른다. cellViewport: 직원 목록이 보이는 영역.
    public void Init(RectTransform cellViewport, Action onClose)
    {
        mCellViewport = cellViewport;
        mOnClose = onClose;
        mRect = (RectTransform)transform;
        mParent = (RectTransform)mRect.parent;
        mListMaxHeight = mPostViewport.rect.height;
        mBaseHeight = mRect.rect.height - mListMaxHeight;
        mPostRows = new UITemplateList<UIStaffPostRow>(mPostTemplate);
        mBtnClose.OnSubscribeOnClick(OnClickClose).AddTo(this);
        mRising.AddTo(this);
        Close();
    }

    private void LateUpdate() => Place();

    public void Open(StaffData staff, eStaffPost? destination)
    {
        mStaff = staff;
        mDestination = destination;
        gameObject.SetActive(true);
        mPostContent.anchoredPosition = Vector2.zero;
        mRising.Disposable = UIMotion.RiseCard(offset => mOffsetY = offset).Subscribe();
    }

    public void Close()
    {
        mStaff = null;
        mCell = null;
        gameObject.SetActive(false);
    }

    // cell: 꼬리가 가리킬 직원 칸.
    public void Refresh(RectTransform cell)
    {
        mCell = cell;
        mPortrait.Set(mStaff.Portrait);
        UIStaffCell.SetTexts(mStaff, mTextName, mTextPost);
        mRowWage.Set(Localize.Get("Hire_Wage"), TextFormat.Gold(mStaff.WagePerHour));
        mRowToday.Set(Localize.Get("Common_Today"), Localize.Format("Staff_TodayWork", mStaff.WorkedHours.ToString("0.#"), TextFormat.Gold(mStaff.TodayWage)));
        mTextQuestion.SetTextEx(Localize.Format("Staff_Question", mStaff.Name));

        RefreshPosts();
        RefreshLevelUp();
        Place();
    }

    private void RefreshPosts()
    {
        var model = GameInstance.Model.Staff;
        // 직원이 없는 곳(추천)을 위에, 쉬게 하기를 맨 아래에 둔다. 이동 예정이 있으면 지금 자리를 골라 취소할 수 있다.
        var current = mStaff.Post.Value;
        bool isLeaving = model.IsLeaving(mStaff);
        var posts = model.GetOpenPosts().Append(eStaffPost.Rest).Where(p => p != current || isLeaving)
            .OrderBy(p => p == eStaffPost.Rest ? 3 : p == current ? 0 : model.GetWorker(p) == null && StaffModel.HasWork(p) ? 1 : 2).ToList();

        mPostRows.Show(posts, (row, post) =>
        {
            var worker = model.GetWorker(post);
            string note = post == current ? Localize.Get("Staff_Stay")
                : worker != null ? Localize.Format("Staff_Swap", worker.Name)
                : post != eStaffPost.Rest && StaffModel.HasWork(post) ? Localize.Get("Staff_Recommend") : string.Empty;
            row.Set(post == eStaffPost.Rest ? Localize.Get("Staff_MakeRest") : StaffModel.GetPostName(post), note, mDestination == post, () => SelectPost(post));
        });

        // 보낼 곳이 적으면 말풍선도 그만큼 짧아진다.
        if (mPostCount != posts.Count)
        {
            mPostCount = posts.Count;
            LayoutRebuilder.ForceRebuildLayoutImmediate(mPostContent);
            mRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, mBaseHeight + Mathf.Min(mListMaxHeight, mPostContent.rect.height));
        }

        mBtnSend.Set(Localize.Get("Staff_BtnSend"), OnClickSend, mDestination.HasValue ? null : Localize.Get("Staff_PickPost"));
    }

    private void RefreshLevelUp()
    {
        int next = mStaff.Level.Value + 1;
        if (next > StaffModel.TotalLevelMax)
        {
            mBtnLevelUp.Set(Localize.Get("Staff_LevelMax"), null);
            return;
        }

        long cost = StaffModel.GetLevelUpCost(next);
        string reason = next > GameInstance.Model.Staff.LevelMax ? Localize.Format("Floor_LockStage", next)
            : GameInstance.Model.Item.Gold < cost ? Localize.Format("Common_LackGold", TextFormat.Gold(cost - GameInstance.Model.Item.Gold)) : null;
        var staff = mStaff;
        mBtnLevelUp.Set(Localize.Format("Staff_BtnLevelUp", TextFormat.Gold(cost)), () => LobbyNavigator.Confirm(
            Localize.Format("Staff_LevelUpConfirm", TextFormat.Gold(cost), next), () =>
            {
                if (GameInstance.Model.Staff.TryLevelUp(staff))
                    GameInstance.Model.Alert.ShowToast(Localize.Get("Staff_LevelUpDone"));
            }), reason);
    }

    private void OnClickClose()
    {
        GameInstance.Sound.PlayUI(eUISound.Close);
        mOnClose();
    }

    private void SelectPost(eStaffPost post)
    {
        mDestination = post;
        RefreshPosts();
    }

    private void OnClickSend()
    {
        var post = mDestination.Value;
        bool isStaying = post == mStaff.Post.Value;
        bool isMoved = GameInstance.Model.Staff.RequestMove(mStaff, post);
        string text = isStaying ? Localize.Format("Staff_ToastStay", mStaff.Name)
            : post == eStaffPost.Rest ? Localize.Format(isMoved ? "Staff_ToastRest" : "Staff_ToastRestPending", mStaff.Name)
            : Localize.Format(isMoved ? "Staff_ToastMove" : "Staff_ToastPending", mStaff.Name, StaffModel.GetPostName(post));
        GameInstance.Model.Alert.ShowToast(text);
        GameInstance.Sound.PlayUI(eUISound.Get);
        mOnClose();
    }

    // 고른 직원 칸 옆에 둔다. 목록을 스크롤해 칸이 가려지면 꼬리는 목록 끝에 머문다.
    private void Place()
    {
        if (mCell == null)
            return;

        float cellY = Mathf.Clamp(ToParentY(mCell, mCell.rect.center.y), ToParentY(mCellViewport, mCellViewport.rect.yMin), ToParentY(mCellViewport, mCellViewport.rect.yMax));
        float parentTop = mParent.rect.yMax;
        float height = mRect.rect.height;
        float top = Mathf.Max(cellY - parentTop + TAIL_TOP, -mParent.rect.height + BOTTOM_EDGE + height);
        top = Mathf.Round(Mathf.Min(top, -TOP_EDGE));
        mRect.anchoredPosition = new Vector2(mRect.anchoredPosition.x, top + mOffsetY);

        // 꼬리 그림은 폭이 홀수(13)라 가운데를 반 칸에 맞춰야 도트가 어긋나지 않는다.
        float tailY = Mathf.Clamp(cellY - parentTop - top, -height + TAIL_EDGE, -TAIL_EDGE);
        mTail.anchoredPosition = new Vector2(mTail.anchoredPosition.x, Mathf.Floor(tailY) + 0.5f);
    }

    private float ToParentY(RectTransform rect, float localY) => mParent.InverseTransformPoint(rect.TransformPoint(new Vector3(0f, localY, 0f))).y;
}
