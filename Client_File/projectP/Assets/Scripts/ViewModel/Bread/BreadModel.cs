using System.Collections.Generic;

// 추가 재료를 넣은 빵 한 종류. 넣은 재료가 다르면 다른 빵이라 창고·진열대에서 따로 센다.
public class BreadMix
{
    // 창고·진열대·오븐이 쓰는 번호. 표에 없는 번호라 이름·그림·가격은 BreadModel에 묻는다.
    public int Tid;
    public int BaseTid;
    // 재료 Tid(DessertExtra.csv). 목록 순서대로 정렬돼 있다.
    public List<int> Extras;
}

// 빵 종류. 표의 빵(Dessert.csv)과 거기에 추가 재료를 넣은 빵을 같은 방식으로 다룬다.
public partial class BreadModel : IModelBase
{
    // 표의 Tid와 겹치지 않는 시작 번호.
    private const int FIRST_MIX_TID = 900001;

    private readonly Dictionary<int, BreadMix> mMixes = new Dictionary<int, BreadMix>();

    public void Init() { }

    public void Dispose() => mMixes.Clear();
}
