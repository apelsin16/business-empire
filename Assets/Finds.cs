using System;
using System.Collections.Generic;

// Зібрані знахідки, які треба пам'ятати між запусками
[Serializable]
public class FindsState
{
    public List<string> found = new List<string>(); // id знахідки стільки разів, скільки її знайшли
    public int parcels;     // скільки пакунків відкрито
    public int unseen;      // нові знахідки, яких гравець ще не роздивився в колекції
    public long boostUntil; // до якого часу (unix) гілки заробляють удвічі швидше
}

// Знахідка: ключі find_<id> і find_<id>_text у GameStrings, малюнок у Resources/Finds
public class Find
{
    public readonly string id;

    public Find(string id) => this.id = id;
}

public class FindSet
{
    public readonly string id; // ключ назви finds_set_<id>
    public readonly Find[] finds;

    public FindSet(string id, params string[] finds)
    {
        this.id    = id;
        this.finds = Array.ConvertAll(finds, find => new Find(find));
    }
}

public enum ParcelKind { Cash, Boost, Find }

// Що було в пакунку
public class Parcel
{
    public ParcelKind kind;
    public double cash;
    public Find find;
    public bool completedSet;
}

// Пакунки гусака-посильного і колекція знахідок, що множить дохід усіх гілок. Нічого не знає про UI
public class Finds
{
    public const int    MAX_COPIES    = 3;    // однакова знахідка додає бонус до трьох разів
    public const double BONUS         = 0.03; // за кожну
    public const double SET_FACTOR    = 1.25; // за кожен зібраний набір
    public const double BOOST_FACTOR  = 2;
    public const long   BOOST_SECONDS = 60;
    public const double CASH_SECONDS  = 60;   // дохід відкритої гілки за стільки секунд

    // Шанси; решта пакунків із грошима
    private const double FIND_CHANCE  = 0.15;
    private const double BOOST_CHANCE = 0.35;

    public static readonly FindSet[] Sets =
    {
        new FindSet("grandma",      "makitra", "rushnyk", "kachalka", "ohirky"),
        new FindSet("nineties",     "peidzher", "kravchuchka", "pidzhak", "rakhivnytsia"),
        new FindSet("entrepreneur", "hryvnia", "pechatka", "kaktus", "ruchka"),
        new FindSet("goose",        "yaitse", "pidkova", "pysanka", "pero"),
    };

    public FindsState State { get; private set; } = new FindsState();

    private readonly Random _random = new Random();

    public void Init(FindsState state) => State = state ?? new FindsState();

    public int Copies(Find find) => Math.Min(MAX_COPIES, State.found.FindAll(id => id == find.id).Count);

    public int FoundIn(FindSet set) => Array.FindAll(set.finds, find => Copies(find) > 0).Length;

    public bool IsComplete(FindSet set) => FoundIn(set) == set.finds.Length;

    // Постійний множник від колекції
    public double Multiplier
    {
        get
        {
            double bonus = 1, sets = 1;
            foreach (var set in Sets)
            {
                foreach (var find in set.finds) bonus += BONUS * Copies(find);
                if (IsComplete(set)) sets *= SET_FACTOR;
            }
            return bonus * sets;
        }
    }

    public bool IsBoosted(long now) => State.boostUntil > now;

    // Разом із прискоренням, якщо воно діє
    public double IncomeFactor(long now) => Multiplier * (IsBoosted(now) ? BOOST_FACTOR : 1);

    // Найближчий момент після from, коли закінчиться прискорення; limit, якщо раніше не закінчиться
    public long NextExpiry(long from, long limit) =>
        State.boostUntil > from && State.boostUntil < limit ? State.boostUntil : limit;

    // Відкриває пакунок. Перший завжди зі знахідкою, щоб гравець одразу побачив, що збирати
    public Parcel Open(long now, double incomePerSecond)
    {
        bool first = State.parcels++ == 0;
        double chance = _random.NextDouble();
        if (first || chance < FIND_CHANCE)
        {
            var parcel = OpenFind();
            if (parcel != null) return parcel;
        }
        else if (chance < FIND_CHANCE + BOOST_CHANCE)
        {
            State.boostUntil = now + BOOST_SECONDS;
            return new Parcel { kind = ParcelKind.Boost };
        }
        return new Parcel { kind = ParcelKind.Cash, cash = Math.Round(incomePerSecond * CASH_SECONDS) };
    }

    // null, коли зібрано вже все
    Parcel OpenFind()
    {
        var left = new List<(FindSet, Find)>();
        foreach (var set in Sets)
            foreach (var candidate in set.finds)
                if (Copies(candidate) < MAX_COPIES) left.Add((set, candidate));
        if (left.Count == 0) return null;

        var (owner, find) = left[_random.Next(left.Count)];
        bool wasComplete  = IsComplete(owner);
        State.found.Add(find.id);
        State.unseen++;
        return new Parcel
        {
            kind = ParcelKind.Find, find = find, completedSet = !wasComplete && IsComplete(owner)
        };
    }
}
