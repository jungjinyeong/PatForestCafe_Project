using System;
using Extension;
using TMPro;
using UnityEngine;

// 게임을 켜면 나오는 저장 선택 화면. 저장 칸 3개에서 이어하기, 새로 시작, 이름 바꾸기, 삭제를 한다.
// 고른 칸을 실제로 불러오는 일은 GameModeLobby가 한다.
public class UIRootSaveSelect : UIWndBase, IUIParam<UIRootSaveSelect.Param>
{
    public struct Param
    {
        // 고른 칸과 새 저장의 이름. 이어하기면 이름이 null이다.
        public Action<int, string> OnSelect;
    }

    [SerializeField] private TextMeshProUGUI mTextTitle;
    [Tooltip("1번 칸부터 순서대로.")]
    [SerializeField] private UISaveSlotCard[] mCards;
    [SerializeField] private UISaveNameDialog mNameDialog;

    private Action<int, string> mOnSelect;

    public override eUIType GetUIType() => eUIType.RootSaveSelect;

    public override void Init()
    {
        base.Init();
        mNameDialog.Init();
    }

    public override void Open()
    {
        base.Open();
        Refresh();
    }

    public void Set(Param param) => mOnSelect = param.OnSelect;

    protected override void OnLanguageChanged() => Refresh();

    private void Refresh()
    {
        mTextTitle.SetTextEx(Localize.Get("Save_Title"));
        for (int i = 0; i < mCards.Length; i++)
        {
            var info = SaveSlotFile.GetInfo(i + 1);
            mCards[i].Set(info, () => AskNew(info), () => Select(info.Slot, null), () => AskRename(info), () => Delete(info.Slot));
        }
    }

    private void AskNew(SaveSlotInfo info) =>
        mNameDialog.Open(Localize.Get("Save_NameTitle"), Localize.Get("Save_New"), info.Name, value => Select(info.Slot, value));

    private void AskRename(SaveSlotInfo info) =>
        mNameDialog.Open(Localize.Get("Save_Rename"), Localize.Get("Common_Confirm"), info.Name, value =>
        {
            SaveSlotFile.Rename(info.Slot, value);
            Refresh();
        });

    private void Delete(int slot)
    {
        SaveSlotFile.Delete(slot);
        Refresh();
    }

    // 화면이 덮이는 동안 다시 골라도 한 번만 시작한다.
    private void Select(int slot, string newName)
    {
        var onSelect = mOnSelect;
        mOnSelect = null;
        onSelect?.Invoke(slot, newName);
    }
}
