using System.Linq;
using Extension;
using TMPro;
using UniRx;
using UnityEngine;

// 태블릿의 냥력사무소. 받은 이력서를 펼쳐 보고 채용하거나 돌려보낸다. 새 이력서는 매일 아침에 온다.
public class UITabletHirePage : MonoBehaviour
{
    private const float REFRESH_SECONDS = 0.25f;

    [SerializeField] private UIResumeCell mResumeTemplate;
    [SerializeField] private GameObject mEmptyRoot;

    [Header("Resume")]
    [SerializeField] private GameObject mPaperRoot;
    [SerializeField] private UIPixelIcon mPortrait;
    [SerializeField] private UIInfoRow mRowName;
    [SerializeField] private UIInfoRow mRowWish;
    [SerializeField] private UIInfoRow mRowLevel;
    [SerializeField] private UIInfoRow mRowWage;
    [SerializeField] private TextMeshProUGUI mTextCareer;
    [SerializeField] private TextMeshProUGUI mTextComment;
    [SerializeField] private UIActionButton mBtnHire;
    [SerializeField] private UIActionButton mBtnReject;
    [SerializeField] private TextMeshProUGUI mTextStaffCount;

    private UITemplateList<UIResumeCell> mCells;
    private ResumeData mSelected;

    public void Init()
    {
        mCells = new UITemplateList<UIResumeCell>(mResumeTemplate);
        this.RepeatWhileActive(REFRESH_SECONDS, Refresh);
    }

    public void Open()
    {
        mSelected = GameInstance.Model.Staff.Resumes.FirstOrDefault();
        Refresh();
    }

    private void Refresh()
    {
        var model = GameInstance.Model.Staff;
        if (!model.Resumes.Contains(mSelected))
            mSelected = model.Resumes.FirstOrDefault();

        mCells.Show(model.Resumes, (cell, resume) => cell.Set(resume, resume == mSelected, () =>
        {
            mSelected = resume;
            Refresh();
        }));
        mEmptyRoot.SetActive(mSelected == null);
        mPaperRoot.SetActive(mSelected != null);
        mTextStaffCount.SetTextEx(Localize.Format("Hire_StaffCount", model.Staffs.Count, model.StaffMax));
        if (mSelected != null)
            RefreshPaper(mSelected);
    }

    private void RefreshPaper(ResumeData resume)
    {
        var row = resume.Row;
        mPortrait.Set(StaffData.GetPortrait(row));
        mRowName.Set(Localize.Get("Hire_Name"), row.Name);
        mRowWish.Set(Localize.Get("Hire_Wish"), Localize.Get("Hire_Job" + row.WishJob));
        mRowLevel.Set(Localize.Get("Hire_Level"), $"Lv{resume.Level}");
        mRowWage.Set(Localize.Get("Hire_Wage"), TextFormat.Gold(resume.WagePerHour));
        mTextCareer.SetTextEx(row.Career);
        mTextComment.SetTextEx(row.Comment);

        var model = GameInstance.Model.Staff;
        long cost = model.GetHireCost(resume);
        string reason = model.Staffs.Count >= model.StaffMax ? Localize.Get("Hire_Full") : FurnitureCard.GetLockReason(GameInstance.Model.Cafe.Stage.Value, cost);
        mBtnHire.Set(Localize.Format("Hire_BtnHire", TextFormat.Gold(cost)), () => LobbyNavigator.Confirm(
            Localize.Format("Hire_Confirm", TextFormat.Gold(cost), row.Name), () => Hire(resume)), reason);
        mBtnReject.Set(Localize.Get("Hire_BtnReject"), () =>
        {
            model.RejectResume(resume);
            Refresh();
        });
    }

    private void Hire(ResumeData resume)
    {
        if (!GameInstance.Model.Staff.TryHire(resume))
            return;
        GameInstance.Model.Alert.ShowToast(Localize.Format("Hire_Done", resume.Row.Name));
        Refresh();
    }
}
