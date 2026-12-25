using System;

// Нечесний спосіб заробити більше. Вмикається окремо в кожній гілці
public class Scheme
{
    public readonly string id;            // ключ у GameStrings: scheme_<id>
    public readonly string branch;        // branchNameKey; null = будь-яка гілка
    public readonly double income;        // 0.1 = +10% доходу гілки
    public readonly string[] inspections; // id подій, які її викривають

    public Scheme(string id, string branch, double income, params string[] inspections)
    {
        this.id          = id;
        this.branch      = branch;
        this.income      = income;
        this.inspections = inspections;
    }
}

public static class Schemes
{
    public static readonly Scheme[] All =
    {
        new Scheme("software",    null, 0.05, "cyber"),
        new Scheme("undeclared",  null, 0.10, "labour", "tax"),
        new Scheme("offbooks",    null, 0.10, "tax"),

        new Scheme("expired",     "branch_food",          0.15, "sanitary"),
        new Scheme("fakes",       "branch_trade",         0.15, "consumer"),
        new Scheme("cosmetics",   "branch_beauty",        0.15, "consumer"),
        new Scheme("userdata",    "branch_it",            0.15, "cyber"),
        new Scheme("overload",    "branch_logistics",     0.15, "transport"),
        new Scheme("dilution",    "branch_fuel",          0.15, "consumer"),
        new Scheme("guests",      "branch_hotels",        0.15, "tax"),
        new Scheme("waste",       "branch_production",    0.15, "ecology"),
        new Scheme("pesticides",  "branch_agro",          0.15, "ecology"),
        new Scheme("mileage",     "branch_cars",          0.15, "consumer"),
        new Scheme("supplements", "branch_medicine",      0.15, "consumer"),
        new Scheme("crowd",       "branch_entertainment", 0.15, "fire"),
    };

    public static Scheme[] For(string branch) =>
        Array.FindAll(All, scheme => scheme.branch == null || scheme.branch == branch);

    public static Scheme Find(string id) => Array.Find(All, scheme => scheme.id == id);
}
