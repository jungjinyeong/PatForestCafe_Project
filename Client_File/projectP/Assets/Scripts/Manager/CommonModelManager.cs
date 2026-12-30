using System.Collections.Generic;
using UnityEngine;

public class CommonModelManager : MonoBehaviour, IManager
{
    public ItemModel Item { get; private set; }
    public StorageModel Storage { get; private set; }
    public BreadModel Bread { get; private set; }
    public DrinkModel Drink { get; private set; }
    public RecipeBookModel RecipeBook { get; private set; }
    public CafeModel Cafe { get; private set; }
    public BusinessModel Business { get; private set; }
    public FloorModel Floor { get; private set; }
    public PlacementModel Placement { get; private set; }
    public SkinModel Skin { get; private set; }
    public StandModel Stand { get; private set; }
    public OvenModel Oven { get; private set; }
    public TerraceModel Terrace { get; private set; }
    public FarmModel Farm { get; private set; }
    public KitchenModel Kitchen { get; private set; }
    public StaffModel Staff { get; private set; }
    public DeliveryModel Delivery { get; private set; }
    public VillageModel Village { get; private set; }
    public ChatModel Chat { get; private set; }
    public AlertModel Alert { get; private set; }

    private readonly List<IModelBase> mModels = new List<IModelBase>();

    public void Init()
    {
        Item = Register(new ItemModel());
        Storage = Register(new StorageModel());
        Bread = Register(new BreadModel());
        Drink = Register(new DrinkModel());
        RecipeBook = Register(new RecipeBookModel());
        Cafe = Register(new CafeModel());
        Business = Register(new BusinessModel());
        Floor = Register(new FloorModel());
        Placement = Register(new PlacementModel());
        Skin = Register(new SkinModel());
        Stand = Register(new StandModel());
        Oven = Register(new OvenModel());
        Terrace = Register(new TerraceModel());
        Farm = Register(new FarmModel());
        Kitchen = Register(new KitchenModel());
        Staff = Register(new StaffModel());
        Delivery = Register(new DeliveryModel());
        Village = Register(new VillageModel());
        Chat = Register(new ChatModel());
        Alert = Register(new AlertModel());
    }

    public void Subscribe() { }

    public void Clear()
    {
        foreach (var model in mModels)
            model?.Dispose();
        mModels.Clear();
        Item = null;
        Storage = null;
        Bread = null;
        Drink = null;
        RecipeBook = null;
        Cafe = null;
        Business = null;
        Floor = null;
        Placement = null;
        Skin = null;
        Stand = null;
        Oven = null;
        Terrace = null;
        Farm = null;
        Kitchen = null;
        Staff = null;
        Delivery = null;
        Village = null;
        Chat = null;
        Alert = null;
    }

    public void Destory()
    {
        Clear();
    }

    private void OnDestroy()
    {
        Clear();
    }

    private T Register<T>(T model) where T : IModelBase
    {
        model.Init();
        mModels.Add(model);
        return model;
    }
}
