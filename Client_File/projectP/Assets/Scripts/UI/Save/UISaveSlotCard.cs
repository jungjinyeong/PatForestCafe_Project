using System;
using Extension;
using TMPro;
using UnityEngine;

// 저장 선택 화면의 칸 하나. 빈 칸, 저장이 있는 칸, 지울지 묻는 중 가운데 하나를 보여 준다.
public class UISaveSlotCard : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI mTextSlot;

    [Header("Empty")]
    [SerializeField] private GameObject mEmptyRoot;
    [SerializeField] private UIActionButton mBtnNew;

    [Header("Saved")]
    [SerializeField] private GameObject mSavedRoot;
    [SerializeField] private TextMeshProUGUI mTextName;
    [SerializeField] private TextMeshProUGUI mTextInfo;
    [SerializeField] private UIActionButton mBtnPlay;
    [SerializeField] private UIActionButton mBtnRename;
    [SerializeField] private UIActionButton mBtnDelete;

    [Header("Delete Confirm")]
    [SerializeField] private GameObject mDeleteRoot;
    [SerializeField] private TextMeshProUGUI mTextDelete;
    [SerializeField] private UIActionButton mBtnDeleteOk;
    [SerializeField] private UIActionButton mBtnDeleteCancel;

    public void Set(SaveSlotInfo info, Action onNew, Action onPlay, Action onRename, Action onDelete)
    {
        mTextSlot.SetTextEx(Localize.Format("Save_Slot", info.Slot));
        mBtnNew.Set(Localize.Get("Save_New"), onNew);

        mTextName.SetTextEx(info.Name);
        mTextInfo.SetTextEx(info.IsBroken ? Localize.Get("Save_Broken") : GetInfoText(info));
        mBtnPlay.Set(Localize.Get("Save_Play"), info.IsBroken ? null : onPlay);
        mBtnRename.Set(Localize.Get("Save_Rename"), info.IsBroken ? null : onRename);
        mBtnDelete.Set(Localize.Get("Save_Delete"), () => Show(mDeleteRoot));

        mTextDelete.SetTextEx(Localize.Format("Save_DeleteMessage", info.Name));
        mBtnDeleteOk.Set(Localize.Get("Save_Delete"), onDelete);
        mBtnDeleteCancel.Set(Localize.Get("Common_Cancel"), () => Show(mSavedRoot));

        Show(info.IsEmpty ? mEmptyRoot : mSavedRoot);
    }

    private void Show(GameObject root)
    {
        mEmptyRoot.SetActive(root == mEmptyRoot);
        mSavedRoot.SetActive(root == mSavedRoot);
        mDeleteRoot.SetActive(root == mDeleteRoot);
    }

    private static string GetInfoText(SaveSlotInfo info)
    {
        int minutes = (int)(info.PlayTime / 60);
        return string.Join("\n",
            Localize.Format("Lobby_DayCount", info.Day),
            TextFormat.Gold(info.Gold),
            Localize.Format("Save_PlayTime", minutes / 60, minutes % 60),
            info.SavedAt.ToString("yyyy.MM.dd HH:mm"));
    }
}
