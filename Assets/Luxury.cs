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
        new LuxuryItem("classic", 30e3, 2e6, 20e6, 200e6),
        new LuxuryItem("sport",   5e6, 100e6, 500e6, 3e9),
        new LuxuryItem("jet",     60e9),
    };

    public static readonly LuxuryItem[] Homes =
    {
        new LuxuryItem("villa_italy",     1.5e9),
        new LuxuryItem("villa_miami",     5e9),
        new LuxuryItem("castle_france",   8e9),
        new LuxuryItem("penthouse_ny",    15e9),
        new LuxuryItem("penthouse_dubai", 25e9),
        new LuxuryItem("castle_england",  45e9),
    };

    public static readonly LuxuryItem[] Building =
    {
        new LuxuryItem("hut", 2e9, 20e9, 100e9, 500e9),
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
