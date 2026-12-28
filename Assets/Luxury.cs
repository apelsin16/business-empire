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
    public static readonly LuxuryItem[] Vehicles =
    {
        new LuxuryItem("classic", 30e3, 120e3, 400e3, 1.5e6),
        new LuxuryItem("sport",   250e3, 400e3, 900e3, 4e6),
        new LuxuryItem("jet",     60e6),
    };

    public static readonly LuxuryItem[] Homes =
    {
        new LuxuryItem("villa_italy",     3e6),
        new LuxuryItem("villa_miami",     8e6),
        new LuxuryItem("castle_france",   12e6),
        new LuxuryItem("penthouse_ny",    20e6),
        new LuxuryItem("penthouse_dubai", 30e6),
        new LuxuryItem("castle_england",  45e6),
    };

    public static readonly LuxuryItem[] Building =
    {
        new LuxuryItem("hut", 1e6, 5e6, 20e6, 100e6),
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
