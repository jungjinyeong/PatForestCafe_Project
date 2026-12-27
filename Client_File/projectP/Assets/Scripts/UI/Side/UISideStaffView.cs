using System.Collections.Generic;
using System.Linq;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 직원 패널: 직원을 고르고, 보낼 곳을 골라 보낸다. 레벨업도 여기서 하고 채용은 태블릿의 냥력사무소에서 한다.
public class UISideStaffView : UISideView
{
    [SerializeField] private UIStaffCell mStaffTemplate;

    [Header("Send")]
    [SerializeField] private GameObject mSendRoot;
    [SerializeField] private TextMeshProUGUI mTextQuestion;
    [SerializeField] private UIInfoRow mRowWage;
    [SerializeField] private UIInfoRow mRowToday;
    [SerializeField] private UIStaffPostRow mPostTemplate;
    [SerializeField] private UIActionButton mBtnSend;
    [SerializeField] private UIActionButton mBtnLevelUp;

    [Header("Bottom")]
    [SerializeField] private UIButtonEx mBtnHire;
    [SerializeField] private TextMeshProUGUI mTextWage;

    private UITemplateList<UIStaffCell> mStaffCells;
    private UITemplateList<UIStaffPostRow> mPostRows;
    private StaffData mSelected;
    // 고른 보낼 곳. 아직 고르지 않았으면 null.
    private eStaffPost? mDestination;

    public override void Init()
    {
        base.Init();
        mStaffCells = new UITemplateList<UIStaffCell>(mStaffTemplate);
        mPostRows = new UITemplateList<UIStaffPostRow>(mPostTemplate);
        mBtnHire.OnSubscribeOnClick(() => LobbyNavigator.OpenTablet(eTabletApp.Hire)).AddTo(this);
    }

    public override void Open()
    {
        mSelected = GameInstance.Model.Staff.Staffs.FirstOrDefault();
        mDestination = null;
        base.Open();
    }

    // 멈춘 시설에서 왔을 때: 보낼 곳을 먼저 정하고, 가장 보내기 좋은 직원(쉬는 직원 → 멈춘 직원)을 고른다.
    public void SelectDestination(eStaffPost post)
    {
        mSelected = GameInstance.Model.Staff.Staffs.OrderBy(s => s.Post.Value == eStaffPost.Rest ? 0 : StaffModel.GetStopReason(s.Post.Value) != null ? 1 : 2).FirstOrDefault();
        mDestination = post;
        Refresh();
    }

    protected override void Refresh()
    {
        var staffs = GameInstance.Model.Staff.Staffs.ToList();
        mStaffCells.Show(staffs, (cell, staff) => cell.Set(staff, staff == mSelected, () => SelectStaff(staff)));

        mSendRoot.SetActive(mSelected != null);
        if (mSelected != null)
            RefreshSend();

        mTextWage.SetTextEx(Localize.Format("Staff_TodayWage", TextFormat.Gold(GameInstance.Model.Staff.GetTodayWage())));
    }

    public void SelectStaff(StaffData staff)
    {
        mSelected = staff;
        mDestination = null;
        Refresh();
    }

    private void RefreshSend()
    {
        var model = GameInstance.Model.Staff;
        mTextQuestion.SetTextEx(Localize.Format("Staff_Question", mSelected.Name));
        mRowWage.Set(Localize.Get("Hire_Wage"), TextFormat.Gold(mSelected.WagePerHour));
        mRowToday.Set(Localize.Get("Common_Today"), Localize.Format("Staff_TodayWork", mSelected.WorkedHours.ToString("0.#"), TextFormat.Gold(mSelected.TodayWage)));

        // 직원이 없는 곳(추천)을 위에, 쉬게 하기를 맨 아래에 둔다. 이동 예정이 있으면 지금 자리를 골라 취소할 수 있다.
        var current = mSelected.Post.Value;
        bool isLeaving = model.IsLeaving(mSelected);
        List<eStaffPost> posts = model.GetOpenPosts().Append(eStaffPost.Rest).Where(p => p != current || isLeaving)
            .OrderBy(p => p == eStaffPost.Rest ? 3 : p == current ? 0 : model.GetWorker(p) == null && StaffModel.HasWork(p) ? 1 : 2).ToList();

        mPostRows.Show(posts, (row, post) =>
        {
            var worker = model.GetWorker(post);
            string note = post == current ? Localize.Get("Staff_Stay")
                : worker != null ? Localize.Format("Staff_Swap", worker.Name)
                : post != eStaffPost.Rest && StaffModel.HasWork(post) ? Localize.Get("Staff_Recommend") : string.Empty;
            row.Set(post == eStaffPost.Rest ? Localize.Get("Staff_MakeRest") : StaffModel.GetPostName(post), note, mDestination == post, () => { mDestination = post; Refresh(); });
        });

        mBtnSend.Set(Localize.Get("Staff_BtnSend"), OnClickSend, mDestination.HasValue ? null : Localize.Get("Staff_PickPost"));
        RefreshLevelUp();
    }

    private void RefreshLevelUp()
    {
        int next = mSelected.Level.Value + 1;
        if (next > StaffModel.TotalLevelMax)
        {
            mBtnLevelUp.Set(Localize.Get("Staff_LevelMax"), null);
            return;
        }

        long cost = StaffModel.GetLevelUpCost(next);
        string reason = next > GameInstance.Model.Staff.LevelMax ? Localize.Format("Floor_LockStage", next)
            : GameInstance.Model.Item.Gold < cost ? Localize.Format("Common_LackGold", TextFormat.Gold(cost - GameInstance.Model.Item.Gold)) : null;
        var staff = mSelected;
        mBtnLevelUp.Set(Localize.Format("Staff_BtnLevelUp", TextFormat.Gold(cost)), () => LobbyNavigator.Confirm(
            Localize.Format("Staff_LevelUpConfirm", TextFormat.Gold(cost), next), () =>
            {
                if (GameInstance.Model.Staff.TryLevelUp(staff))
                    GameInstance.Model.Alert.ShowToast(Localize.Get("Staff_LevelUpDone"));
            }), reason);
    }

    private void OnClickSend()
    {
        var post = mDestination.Value;
        bool isStaying = post == mSelected.Post.Value;
        bool isMoved = GameInstance.Model.Staff.RequestMove(mSelected, post);
        string text = isStaying ? Localize.Format("Staff_ToastStay", mSelected.Name)
            : post == eStaffPost.Rest ? Localize.Format(isMoved ? "Staff_ToastRest" : "Staff_ToastRestPending", mSelected.Name)
            : Localize.Format(isMoved ? "Staff_ToastMove" : "Staff_ToastPending", mSelected.Name, StaffModel.GetPostName(post));
        GameInstance.Model.Alert.ShowToast(text);
        GameInstance.Sound.PlayUI(eUISound.Get);
        mDestination = null;
        Refresh();
    }
}
