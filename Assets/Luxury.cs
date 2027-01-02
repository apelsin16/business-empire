using System;
using System.Collections.Generic;

// Куплена розкіш, яку треба пам'ятати між запусками
[Serializable]
public class LuxuryState
{
    public List<string> bought = new List<string>(); // id покупки стільки разів, скільки кроків оплачено
    public double spent;                             // усі витрачені долари: входять в активи багатія
}

// Розкішна покупка за долари. Колекцію збирають, а хатинку будують крок за кроком, решту купують одразу
public class LuxuryItem
{
    public readonly string id;     // ключ назви lux_<id> у GameStrings і малюнок у Resources/Luxury
    public readonly double[] costs;

    public LuxuryItem(string id, params double[] costs)
    {
        this.id    = id;
        this.costs = costs;
    }

    public bool HasSteps => costs.Length > 1;

    // Малюнок покупки, у якій оплачено стільки кроків
    public string Picture(int steps) => HasSteps ? $"{id}_{steps}" : id;
}

// Каталог розкоші й те, що з нього куплено. Нічого не знає про UI та рахунки гравця
public class Luxury
{
    // Ціни підібрано до цін гілок (GameManager.BranchCosts): щодня є на що збирати,
    // а останній крок хатинки дорожчий за останню гілку
    public static readonly LuxuryItem[] Vehicles =
    {
        new LuxuryItem("classic", 30e3, 1.2e6, 6e6, 30e6),
        new LuxuryItem("sport",   3e6, 15e6, 70e6, 300e6),
        new LuxuryItem("jet",     5e9),
    };

    public static readonly LuxuryItem[] Homes =
    {
        new LuxuryItem("villa_italy",     180e6),
        new LuxuryItem("villa_miami",     500e6),
        new LuxuryItem("castle_france",   800e6),
        new LuxuryItem("penthouse_ny",    1.4e9),
        new LuxuryItem("penthouse_dubai", 2.3e9),
        new LuxuryItem("castle_england",  4e9),
    };

    public static readonly LuxuryItem[] Building =
    {
        new LuxuryItem("hut", 250e6, 1.8e9, 8e9, 40e9),
    };

    public LuxuryState State { get; private set; } = new LuxuryState();

    public void Init(LuxuryState state) => State = state ?? new LuxuryState();

    // Скільки кроків уже оплачено
    public int Steps(LuxuryItem item)
    {
        int steps = State.bought.FindAll(id => id == item.id).Count;
        return Math.Min(steps, item.costs.Length);
    }

    public bool IsComplete(LuxuryItem item) => Steps(item) == item.costs.Length;

    public double NextCost(LuxuryItem item) => item.costs[Steps(item)];

    public void Own(LuxuryItem item)
    {
        State.spent += NextCost(item);
        State.bought.Add(item.id);
    }
}
