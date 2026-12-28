using System;
using System.Collections.Generic;

// Усе, що про покупки треба пам'ятати між запусками
[Serializable]
public class ShopState
{
    public bool kum;
    public bool goldManager;
    public bool ownSigns;
    public List<string> sets = new List<string>(); // куплені набори прикрас
    public string activeSet;                       // який зараз на вулиці; порожнє = жодного
    public int videoDay;                           // день, до якого належить videosToday
    public int videosToday;
    public int storyDay;                           // коли востаннє замовляли сюжет на ТБ
}

// Товар за справжні гроші
public class ShopItem
{
    public readonly string id;     // такий самий буде в Google Play і App Store
    public readonly int price;     // у гривнях
    public readonly int diamonds;  // лише для пакетів діамантів

    public ShopItem(string id, int price, int diamonds = 0)
    {
        this.id       = id;
        this.price    = price;
        this.diamonds = diamonds;
    }
}

// Куплене гравцем і правила магазину. Нічого не знає про UI та про те, як саме платять
public class Shop
{
    public const int VIDEOS_PER_DAY = 10;
    public const int VIDEO_REWARD   = 1;

    // Ціни в діамантах
    public const int DOUBLE_COST = 1;
    public const int CANCEL_COST = 1;
    public const int STORY_COST  = 2;

    public const double KUM_INSPECTION_GAP = 2; // у стільки разів рідше приходять перевірки

    public static readonly ShopItem Kum         = new ShopItem("kum", 99);
    public static readonly ShopItem GoldManager = new ShopItem("gold_manager", 149);
    public static readonly ShopItem OwnSigns    = new ShopItem("own_signs", 49);
    public static readonly ShopItem AllSets     = new ShopItem("set_all", 149);

    public static readonly ShopItem[] Diamonds =
    {
        new ShopItem("diamonds_20",  49,  20),
        new ShopItem("diamonds_60",  119, 60),
        new ShopItem("diamonds_150", 249, 150),
    };

    public const string WEDDING = "set_wedding";

    // id набору — це і ключ назви в GameStrings, і назва малюнка в Resources/Art
    public static readonly ShopItem[] Sets =
    {
        new ShopItem("set_christmas",  49),
        new ShopItem("set_easter",     49),
        new ShopItem("set_vyshyvanka", 49),
        new ShopItem(WEDDING,          49),
    };

    public ShopState State { get; private set; } = new ShopState();

    public void Init(ShopState state) => State = state ?? new ShopState();

    // ---- Покупки ----

    public bool Owns(ShopItem item)
    {
        if (item == Kum)         return State.kum;
        if (item == GoldManager) return State.goldManager;
        if (item == OwnSigns)    return State.ownSigns;
        if (item == AllSets)     return Array.TrueForAll(Sets, Owns);
        return State.sets.Contains(item.id);
    }

    // Усі набори разом вигідні лише тому, хто ще не купив жодного
    public bool CanBuyAllSets => State.sets.Count == 0;

    // Діаманти нараховує GameManager, тут лише те, що лишається назавжди
    public void Own(ShopItem item)
    {
        if (item == Kum)              State.kum = true;
        else if (item == GoldManager) State.goldManager = true;
        else if (item == OwnSigns)    State.ownSigns = true;
        else if (item == AllSets)     foreach (var set in Sets) OwnSet(set);
        else if (Array.IndexOf(Sets, item) >= 0)
        {
            OwnSet(item);
            State.activeSet = item.id; // щойно куплене одразу видно
        }
    }

    void OwnSet(ShopItem set)
    {
        if (!State.sets.Contains(set.id)) State.sets.Add(set.id);
    }

    // ---- Набори прикрас ----

    public void UseSet(ShopItem set)
    {
        if (set == null) State.activeSet = null;
        else if (Owns(set)) State.activeSet = set.id;
    }

    // Який набір прикрашає цей бізнес; null, якщо жоден
    public string SetFor(string businessKey) =>
        string.IsNullOrEmpty(State.activeSet) || !Suits(State.activeSet, businessKey) ? null : State.activeSet;

    // Весілля гуляють у закладах їжі та в готелях
    public static bool Suits(string set, string businessKey) =>
        set != WEDDING || businessKey == "trade_kiosk" ||
        businessKey.StartsWith("food_", StringComparison.Ordinal) ||
        businessKey.StartsWith("hotel_", StringComparison.Ordinal);

    // ---- Відео й сюжет на ТБ: обмеження на день ----

    static int Today => (int)(DateTime.Now.Date - new DateTime(2020, 1, 1)).TotalDays;

    public int VideosLeft => State.videoDay == Today ? Math.Max(0, VIDEOS_PER_DAY - State.videosToday) : VIDEOS_PER_DAY;

    public void CountVideo()
    {
        if (State.videoDay != Today) State.videosToday = 0;
        State.videoDay = Today;
        State.videosToday++;
    }

    public bool StoryAvailable => State.storyDay != Today;

    public void CountStory() => State.storyDay = Today;
}
