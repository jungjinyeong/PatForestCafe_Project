using System.Linq;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 직원 패널: 직원 목록. 직원을 누르면 왼쪽에 말풍선(UIStaffBubble)이 떠서 보낼 곳과 레벨업을 고른다. 채용은 태블릿의 냥력사무소에서 한다.
public class UISideStaffView : UISideView
{
    [SerializeField] private UIStaffCell mStaffTemplate;
    [Tooltip("직원 목록이 보이는 영역.")]
    [SerializeField] private RectTransform mStaffViewport;
    [SerializeField] private UIStaffBubble mBubble;

    [Header("Bottom")]
    [SerializeField] private UIButtonEx mBtnHire;
    [SerializeField] private TextMeshProUGUI mTextWage;

    private UITemplateList<UIStaffCell> mStaffCells;
    // 말풍선이 떠 있는 직원. 없으면 null.
    private StaffData mSelected;

    public bool IsBubbleOpen => mSelected != null;

    public override void Init()
    {
        base.Init();
        mStaffCells = new UITemplateList<UIStaffCell>(mStaffTemplate);
        mBubble.Init(mStaffViewport, CloseBubble);
        mBtnHire.OnSubscribeOnClick(() => LobbyNavigator.OpenTablet(eTabletApp.Hire)).AddTo(this);
    }

    public override void Close()
    {
        CloseBubble();
        base.Close();
    }

    // 멈춘 시설에서 왔을 때: 보낼 곳을 먼저 정하고, 가장 보내기 좋은 직원(쉬는 직원 → 멈춘 직원)을 고른다.
    public void SelectDestination(eStaffPost post)
    {
        var staff = GameInstance.Model.Staff.Staffs.OrderBy(s => s.Post.Value == eStaffPost.Rest ? 0 : StaffModel.GetStopReason(s.Post.Value) != null ? 1 : 2).FirstOrDefault();
        if (staff != null)
            OpenBubble(staff, post);
    }

    public void SelectStaff(StaffData staff) => OpenBubble(staff, null);

    // 월드 카드나 팝업이 열릴 때, Esc를 누를 때도 부른다(UIWorldOverlay).
    public void CloseBubble()
    {
        if (mSelected == null)
            return;
        mSelected = null;
        mBubble.Close();
        Refresh();
    }

    protected override void Refresh()
    {
        var staffs = GameInstance.Model.Staff.Staffs.ToList();
        mStaffCells.Show(staffs, (cell, staff) => cell.Set(staff, staff == mSelected, () => OnClickStaff(staff)));

        int index = staffs.IndexOf(mSelected);
        if (index >= 0)
            mBubble.Refresh((RectTransform)mStaffCells[index].transform);

        mTextWage.SetTextEx(Localize.Format("Staff_TodayWage", TextFormat.Gold(GameInstance.Model.Staff.GetTodayWage())));
    }

    // 말풍선이 떠 있는 직원을 다시 누르면 닫힌다.
    private void OnClickStaff(StaffData staff)
    {
        if (staff == mSelected)
        {
            GameInstance.Sound.PlayUI(eUISound.Close);
            CloseBubble();
            return;
        }
        GameInstance.Sound.PlayUI(eUISound.Open);
        SelectStaff(staff);
    }

    // 말풍선은 게임 화면 위에 뜨므로 그 자리의 카드와 팝업을 먼저 닫는다.
    private void OpenBubble(StaffData staff, eStaffPost? destination)
    {
        GameInstance.UI.CloseAllPopups();
        GameInstance.UI.Get<UIRootLobby>(eUIType.RootLobby)?.Overlay.CloseAll();
        mSelected = staff;
        mBubble.Open(staff, destination);
        Refresh();
    }
}
