using Extension;
using UniRx;
using UnityEngine;

// 책장 패널. 책을 누르면 게임 화면 위에 펼쳐진다. 새 기록이 있는 책은 책등에 빨간 점이 붙는다.
public class UISideBookView : UISideView
{
    [Tooltip("eBookType 순서.")]
    [SerializeField] private UIButtonEx[] mBooks;
    [SerializeField] private GameObject[] mNewMarks;
    [Tooltip("펼쳐 둔 책을 살짝 올려 보여 주는 높이.")]
    [SerializeField] private float mOpenOffset = 6f;

    private float[] mBaseY;

    public override void Init()
    {
        base.Init();
        mBaseY = new float[mBooks.Length];
        for (int i = 0; i < mBooks.Length; i++)
        {
            var book = (eBookType)i;
            mBaseY[i] = ((RectTransform)mBooks[i].transform).anchoredPosition.y;
            mBooks[i].OnSubscribeOnClick(() => LobbyNavigator.OpenBook(book)).AddTo(this);
        }
    }

    protected override void Refresh()
    {
        var popup = GameInstance.UI.Get<UIPopupBook>(eUIType.PopupBook);
        bool isOpen = popup != null && popup.gameObject.activeInHierarchy;
        for (int i = 0; i < mBooks.Length; i++)
        {
            var book = (eBookType)i;
            var rect = (RectTransform)mBooks[i].transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, mBaseY[i] + (isOpen && popup.CurrentBook == book ? mOpenOffset : 0f));
            mNewMarks[i].SetActive(GameInstance.Model.RecipeBook.HasNewIn(book));
        }
    }
}
