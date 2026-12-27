using UniRx;

// 하루 흐름(BusinessModel.State)을 화면과 잇는다. 정리 중에 매장이 비면 하루를 마치고 정산 영수증을 연다.
// 시계와 손님 방문은 BusinessModel이, 손님 만들기는 SpawnManager가 맡는다.
public partial class GameModeLobby
{
    private void BindBusiness()
    {
        var business = GameInstance.Model.Business;

        // 나가는 손님이 같은 프레임에 자리와 줄을 정리할 수 있게 한 프레임 뒤에 마친다.
        business.State.CombineLatest(GameInstance.Spawn.ActiveCount, (state, guests) => state == eBusinessState.Closing && guests == 0)
            .DistinctUntilChanged()
            .Where(isDone => isDone)
            .DelayFrame(1)
            .Subscribe(_ => business.CompleteClose())
            .AddTo(this);

        business.State
            .Where(state => state == eBusinessState.Closed)
            .Subscribe(_ => LobbyNavigator.OpenSettlement())
            .AddTo(this);
    }

    // 상단 바의 상태 버튼: 준비 중이면 영업을 시작하고, 마감했으면 닫아 둔 정산을 다시 연다. 영업 중과 정리 중에는 하는 일이 없다.
    public static void OnClickBusinessState()
    {
        var business = GameInstance.Model.Business;
        if (business.State.Value == eBusinessState.Preparing)
            business.OpenBusiness();
        else if (business.State.Value == eBusinessState.Closed)
            LobbyNavigator.OpenSettlement();
    }

    // 정산의 [다음 날 준비]. 저장하고 08:00 영업 준비로 간다.
    public static void PrepareNextDay()
    {
        if (!GameInstance.Model.Business.StartNextDay())
            return;
        GameInstance.Sound.PlayUI(eUISound.Done);
        GameInstance.UI.Close(eUIType.PopupSettlement);
        GameInstance.Save.Save();
    }
}
