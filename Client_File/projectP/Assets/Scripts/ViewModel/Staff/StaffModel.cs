using System;
using System.Collections.Generic;
using System.Linq;
using CTable;
using UniRx;
using UnityEngine;

// 직원과 이력서. 밭·목장은 한 명이 슬롯 2칸, 조리실은 시설 1개를 맡는다. 영업 중에도 자리를 바꿀 수 있고,
// 가공 중이면 그 묶음을 마친 뒤 옮긴다. 급여는 영업 중 배정된 게임 시간만큼 마감 정산에서 낸다.
public class StaffModel : IModelBase
{
    private const int FIRST_DAY_RESUMES = 2;

    private readonly ReactiveCollection<StaffData> mStaffs = new ReactiveCollection<StaffData>();
    private readonly List<ResumeData> mResumes = new List<ResumeData>();

    public IReadOnlyReactiveCollection<StaffData> Staffs => mStaffs;
    public IReadOnlyList<ResumeData> Resumes => mResumes;

    // 채용·이동·레벨업·이력서가 바뀔 때(직원 패널·냥력사무소·월드 직원 갱신).
    public IObservable<Unit> Changed => mChanged;
    private readonly Subject<Unit> mChanged = new Subject<Unit>();

    public void Init() { }

    #region 자리

    public static eStaffPost GetFarmPost(eIngredientPlace place, int pairIndex) =>
        (eStaffPost)((place == eIngredientPlace.Ranch ? 20 : 10) + Mathf.Clamp(pairIndex, 1, 3));

    public static eStaffPost GetKitchenPost(int facilityTid) => (eStaffPost)(30 + Mathf.Clamp(facilityTid, 1, 3));

    public static bool IsKitchen(eStaffPost post) => (int)post / 10 == 3;
    public static bool IsFarm(eStaffPost post) => (int)post / 10 == 1;
    public static bool IsRanch(eStaffPost post) => (int)post / 10 == 2;

    // "밭 1, 2번" / "치즈공방" / "쉬는 중"
    public static string GetPostName(eStaffPost post)
    {
        int index = (int)post % 10;
        if (IsKitchen(post))
            return GameInstance.Table.Get<KitchenFacilityRow>(index)?.Name ?? string.Empty;
        if (IsFarm(post) || IsRanch(post))
            return Localize.Format("Staff_PostSlots", FarmModel.GetPlaceName(IsRanch(post) ? eIngredientPlace.Ranch : eIngredientPlace.Farm), index * 2 - 1, index * 2);
        return Localize.Get("Staff_Rest");
    }

    // 지금 보낼 수 있는 자리(열린 슬롯 묶음·열린 시설).
    public List<eStaffPost> GetOpenPosts()
    {
        var posts = new List<eStaffPost>();
        foreach (var place in new[] { eIngredientPlace.Farm, eIngredientPlace.Ranch })
        {
            int count = GameInstance.Model.Farm.GetUnlockedCount(place);
            for (int pair = 1; pair * 2 - 1 <= count; pair++)
                posts.Add(GetFarmPost(place, pair));
        }
        foreach (var facility in GameInstance.Model.Kitchen.Facilities)
        {
            if (facility.IsUnlocked.Value)
                posts.Add(facility.Post);
        }
        return posts;
    }

    public StaffData Get(int tid) => mStaffs.FirstOrDefault(s => s.Tid == tid);

    // 그 자리를 맡은 직원. 없으면 null.
    public StaffData GetWorker(eStaffPost post)
    {
        if (post == eStaffPost.Rest)
            return null;
        foreach (var staff in mStaffs)
        {
            if (staff.Post.Value == post)
                return staff;
        }
        return null;
    }

    // 이동 예정 때문에 지금 자리를 곧 비울 직원인지(스스로 떠나거나 다른 직원과 바꿀 예정). 지금 자리를 다시 고르면 취소된다.
    public bool IsLeaving(StaffData staff) => staff.PendingPost.Value.HasValue || (staff.Post.Value != eStaffPost.Rest && IsMovePending(staff.Post.Value));

    // 이 자리의 직원이 곧 떠나거나, 다른 직원이 이 자리로 올 예정인지. 그런 시설은 새 묶음을 시작하지 않는다.
    public bool IsMovePending(eStaffPost post)
    {
        foreach (var staff in mStaffs)
        {
            if (staff.PendingPost.Value.HasValue && (staff.Post.Value == post || staff.PendingPost.Value.Value == post))
                return true;
        }
        return false;
    }

    // 직원이 없어 멈춘 자리 수(직원 아이콘의 빨간 숫자). 심은 것이 있거나 열린 시설인데 맡은 직원이 없는 곳.
    public int GetUnstaffedCount() => GetOpenPosts().Count(p => GetWorker(p) == null && HasWork(p));

    // 직원이 있어도 일이 멈춘 까닭(재료 부족, 창고 가득). 잘 돌아가고 있으면 null.
    public static string GetStopReason(eStaffPost post)
    {
        if (post == eStaffPost.Rest)
            return null;

        var storage = GameInstance.Model.Storage;
        if (IsKitchen(post))
        {
            var facility = GameInstance.Model.Kitchen.GetByPost(post);
            return facility != null && facility.State.Value == eKitchenState.LackRaw ? Localize.Format("Staff_StopLack", storage.GetName(facility.LackTid)) : null;
        }

        // 두 칸이 모두 멈췄을 때만 쉬는 것으로 본다.
        var slots = GameInstance.Model.Farm.GetSlotsByPost(post).Where(s => s.ItemTid.Value != 0).ToList();
        if (slots.Count == 0)
            return Localize.Get("Staff_StopEmpty");
        return slots.All(s => s.State.Value == eFarmSlotState.Paused) ? Localize.Format("Staff_StopFull", storage.GetName(slots[0].ItemTid.Value)) : null;
    }

    // 그 자리에 할 일이 있는지(빈 슬롯 묶음은 직원이 없어도 멈춘 것이 아니다).
    public static bool HasWork(eStaffPost post)
    {
        if (IsKitchen(post))
            return true;
        var place = IsRanch(post) ? eIngredientPlace.Ranch : eIngredientPlace.Farm;
        return GameInstance.Model.Farm.GetSlots(place).Any(s => s.Post == post && s.IsUnlocked.Value && s.ItemTid.Value != 0);
    }

    #endregion

    #region 이동

    // 보낼 곳을 정한다. 이미 다른 직원이 있으면 서로 자리를 바꾼다. 작업 중인 시설이 끼어 있으면 마친 뒤 옮긴다(false여도 예약됨).
    public bool RequestMove(StaffData staff, eStaffPost post)
    {
        if (staff == null)
            return false;

        // 같은 자리로 오려던 다른 직원의 예정은 취소한다(마지막에 고른 사람이 이긴다).
        foreach (var other in mStaffs)
        {
            if (other != staff && post != eStaffPost.Rest && other.PendingPost.Value == post)
                other.PendingPost.Value = null;
        }

        // 지금 있는 자리를 고르면 이동 예정만 취소된다.
        bool isStaying = staff.Post.Value == post;
        staff.PendingPost.Value = isStaying ? (eStaffPost?)null : post;
        bool moved = isStaying || TryApplyMove(staff);
        NotifyChanged();
        GameInstance.Save.RequestSave();
        return moved;
    }

    public void Tick()
    {
        bool moved = false;
        foreach (var staff in mStaffs)
            moved |= staff.PendingPost.Value.HasValue && TryApplyMove(staff);

        if (moved)
        {
            NotifyChanged();
            GameInstance.Save.RequestSave();
        }
    }

    private bool TryApplyMove(StaffData staff)
    {
        if (!staff.PendingPost.Value.HasValue)
            return false;

        var from = staff.Post.Value;
        var to = staff.PendingPost.Value.Value;
        if (IsBusy(from) || IsBusy(to))
            return false;

        // 자리를 내준 직원에게 따로 가기로 한 곳이 있으면 그 예정은 남겨 다음 차례에 옮긴다.
        var other = GetWorker(to);
        if (other != null && other != staff)
            other.Post.Value = from;
        staff.PendingPost.Value = null;
        staff.Post.Value = to;
        return true;
    }

    // 가공 중인 시설은 이번 묶음이 끝날 때까지 직원을 바꾸지 않는다. 수확은 누르는 즉시 끝나 기다릴 것이 없다.
    private static bool IsBusy(eStaffPost post)
    {
        if (!IsKitchen(post))
            return false;
        var facility = GameInstance.Model.Kitchen.Get((int)post % 10);
        return facility != null && facility.IsWorking && GameInstance.Model.Staff.GetWorker(post) != null;
    }

    #endregion

    #region 급여

    // 영업 중 배정된 직원의 근무 시간(게임 시간)을 쌓는다.
    public void AddWorkedHours(double gameHours)
    {
        foreach (var staff in mStaffs)
        {
            if (staff.Post.Value == eStaffPost.Rest)
                continue;
            staff.WorkedHours += gameHours;
            staff.EarnedWage += staff.WagePerHour * gameHours;
        }
    }

    public long GetTodayWage() => mStaffs.Sum(s => s.TodayWage);
    public long GetUnpaidWage() => mStaffs.Sum(s => s.UnpaidWage);

    // 마감 정산. 낼 수 있는 만큼만 내고 나머지는 다음 날로 넘긴다. 직원은 그만두지 않는다.
    public WageResult PayWages()
    {
        var result = new WageResult { CarriedIn = GetUnpaidWage() };
        foreach (var staff in mStaffs)
        {
            long wage = staff.TodayWage;
            if (wage > 0)
                result.Lines.Add(new WageLine { Name = staff.Name, Hours = (float)staff.WorkedHours, Wage = wage });
            staff.UnpaidWage += wage;
            staff.WorkedHours = 0;
            staff.EarnedWage = 0;
        }

        long gold = GameInstance.Model.Item.Gold;
        foreach (var staff in mStaffs)
        {
            long pay = Math.Min(gold, staff.UnpaidWage);
            staff.UnpaidWage -= pay;
            gold -= pay;
            result.Paid += pay;
        }

        if (result.Paid > 0)
            GameInstance.Model.Item.TrySpendGold(result.Paid);
        result.CarriedOut = GetUnpaidWage();
        NotifyChanged();
        return result;
    }

    #endregion

    #region 채용·레벨업

    public int StaffMax => GameInstance.Model.Cafe.StageRow?.StaffMax ?? 1;

    public long GetHireCost(ResumeData resume)
    {
        long cost = GameInstance.Model.Cafe.StageRow?.HireCost ?? 0;
        // 경력이 있는 지원자는 그 레벨까지 올리는 비용을 함께 낸다.
        for (int level = 2; level <= (resume?.Level ?? 1); level++)
            cost += GetLevelUpCost(level);
        return cost;
    }

    public bool TryHire(ResumeData resume)
    {
        if (resume?.Row == null || !mResumes.Contains(resume) || mStaffs.Count >= StaffMax)
            return false;
        if (!GameInstance.Model.Item.TrySpendGold(GetHireCost(resume)))
            return false;

        mResumes.Remove(resume);
        AddStaff(resume.Tid, resume.Level);
        GameInstance.Save.RequestSave();
        return true;
    }

    // 이력서를 돌려보낸다. 벌점은 없다.
    public void RejectResume(ResumeData resume)
    {
        if (mResumes.Remove(resume))
            NotifyChanged();
    }

    // level로 올리는 비용(Stage.csv의 그 단계 행).
    public static long GetLevelUpCost(int level) => CafeModel.GetStageRow(level)?.StaffLevelCost ?? 0;

    public int LevelMax => GameInstance.Model.Cafe.StageRow?.StaffLevelMax ?? 1;

    public static int TotalLevelMax => CafeModel.GetStages().Select(s => s.StaffLevelMax).DefaultIfEmpty(1).Max();

    public bool TryLevelUp(StaffData staff)
    {
        if (staff == null || staff.Level.Value >= LevelMax)
            return false;
        if (!GameInstance.Model.Item.TrySpendGold(GetLevelUpCost(staff.Level.Value + 1)))
            return false;

        staff.Level.Value++;
        NotifyChanged();
        GameInstance.Save.RequestSave();
        return true;
    }

    public StaffData AddStaff(int tid, int level)
    {
        var row = GameInstance.Table.Get<StaffRow>(tid);
        if (row == null || Get(tid) != null)
            return null;

        var staff = new StaffData(row, level);
        mStaffs.Add(staff);
        NotifyChanged();
        return staff;
    }

    #endregion

    #region 이력서

    // 매일 아침 한 장씩 온다(첫날은 두 장). 최대 장수를 넘으면 더 오지 않는다.
    public void ReceiveMorningResumes(bool isFirstDay = false)
    {
        int count = isFirstDay ? FIRST_DAY_RESUMES : 1;
        for (int i = 0; i < count && mResumes.Count < Balance.ResumeMax; i++)
        {
            var row = PickCandidate();
            if (row == null)
                break;
            mResumes.Add(new ResumeData { Tid = row.Tid, Level = RollLevel() });
        }
        NotifyChanged();
    }

    private StaffRow PickCandidate()
    {
        var table = GameInstance.Table.GetTable<StaffRow>();
        if (table == null)
            return null;

        var candidates = table.All.Values.Where(r => Get(r.Tid) == null && mResumes.All(x => x.Tid != r.Tid)).ToList();
        return candidates.Count > 0 ? candidates[UnityEngine.Random.Range(0, candidates.Count)] : null;
    }

    // 대부분 Lv1이고, 카페 단계가 오르면 가끔 경력자가 온다(지금 단계의 직원 최대 레벨까지).
    private int RollLevel()
    {
        int level = 1;
        while (level < LevelMax && UnityEngine.Random.value < 0.25f)
            level++;
        return level;
    }

    #endregion

    #region 저장

    public void WriteSave(SaveData data)
    {
        foreach (var staff in mStaffs)
        {
            data.Staffs.Add(new StaffSaveEntry
            {
                Tid = staff.Tid,
                Level = staff.Level.Value,
                Post = (int)staff.Post.Value,
                HasPending = staff.PendingPost.Value.HasValue,
                PendingPost = (int)(staff.PendingPost.Value ?? eStaffPost.Rest),
                WorkedHours = staff.WorkedHours,
                EarnedWage = staff.EarnedWage,
                UnpaidWage = staff.UnpaidWage,
            });
        }
        foreach (var resume in mResumes)
            data.Resumes.Add(new ResumeSaveEntry { Tid = resume.Tid, Level = resume.Level });
    }

    public void ReadSave(SaveData data)
    {
        foreach (var entry in data.Staffs)
        {
            var staff = AddStaff(entry.Tid, entry.Level);
            if (staff == null)
                continue;
            staff.Post.Value = GetWorker((eStaffPost)entry.Post) == null || entry.Post == 0 ? (eStaffPost)entry.Post : eStaffPost.Rest;
            staff.PendingPost.Value = entry.HasPending ? (eStaffPost)entry.PendingPost : (eStaffPost?)null;
            staff.WorkedHours = Math.Max(0, entry.WorkedHours);
            staff.EarnedWage = Math.Max(0, entry.EarnedWage);
            staff.UnpaidWage = Math.Max(0, entry.UnpaidWage);
        }

        mResumes.Clear();
        foreach (var entry in data.Resumes)
        {
            if (GameInstance.Table.Get<StaffRow>(entry.Tid) != null && Get(entry.Tid) == null)
                mResumes.Add(new ResumeData { Tid = entry.Tid, Level = Mathf.Max(1, entry.Level) });
        }
    }

    #endregion

    private void NotifyChanged() => mChanged.OnNext(Unit.Default);

    public void Dispose()
    {
        foreach (var staff in mStaffs)
            staff.Dispose();
        mStaffs.Dispose();
        mResumes.Clear();
        mChanged.Dispose();
    }
}
