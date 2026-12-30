public enum EventEffect
{
    Stop,        // бізнес не заробляє
    FreezeCash,  // касу не можна забрати
    Income,      // множник доходу бізнесу
    CustomerCost // множник ціни клієнтів у всіх гілках
}

public class EventDefinition
{
    public string id;             // ключ у GameStrings: event_<id>, event_<id>_text
    public bool positive;
    public double minDays;        // як часто буває (GDD 11.1)
    public double maxDays;
    public EventEffect effect;
    public double value = 1;      // множник для Income та CustomerCost
    public double hours;          // тривалість; 0 = назавжди
    public double baseFine;       // 0 = відкупитися не можна; для аварії — ціна ремонту
    public bool accident;         // аварія, а не перевірка: лагодимо, хабара дати нікому
    public bool needsScheme;      // чесну гілку така перевірка не чіпає
    public string protection;     // захист, який відбиває подію
    public string targetBranch;   // лише бізнеси цієї гілки
    public string targetBusiness; // лише цей бізнес

    public bool IsInspection => baseFine > 0 && !accident;
}

public class ProtectionDefinition
{
    public string id;    // ключ у GameStrings: protection_<id>
    public double cost;  // за одного клієнта бізнесів, які він захищає
    public int days;     // 0 = разова покупка назавжди
}

// Події та захист із розділу 11 GDD, перевірки сірих схем (Schemes) та аварії. Юрист, охорона
// й соцмережі чекають на крадіжки та репутацію, яких у грі ще немає.
public static class EventDefinitions
{
    public static readonly EventDefinition[] Events =
    {
        new EventDefinition { id = "sanitary", minDays = 3, maxDays = 7, effect = EventEffect.Stop, hours = 2,
                              baseFine = 2000, protection = "cleaning", targetBranch = "branch_food" },
        new EventDefinition { id = "fire", minDays = 7, maxDays = 14, effect = EventEffect.Stop, hours = 2,
                              baseFine = 3000, protection = "extinguisher" },
        new EventDefinition { id = "tax", minDays = 5, maxDays = 10, effect = EventEffect.FreezeCash, hours = 4,
                              baseFine = 2000, protection = "accountant" },
        new EventDefinition { id = "weather", minDays = 2, maxDays = 4, effect = EventEffect.Income, value = 0.7, hours = 2,
                              protection = "tent", targetBusiness = "trade_kiosk" },

        // Приходять лише туди, де ввімкнено схему, яку вони викривають
        new EventDefinition { id = "labour", minDays = 4, maxDays = 8, effect = EventEffect.Stop, hours = 2,
                              baseFine = 2000, needsScheme = true },
        new EventDefinition { id = "cyber", minDays = 5, maxDays = 10, effect = EventEffect.Stop, hours = 2,
                              baseFine = 2000, needsScheme = true },
        new EventDefinition { id = "consumer", minDays = 4, maxDays = 8, effect = EventEffect.Stop, hours = 2,
                              baseFine = 2000, needsScheme = true },
        new EventDefinition { id = "ecology", minDays = 5, maxDays = 10, effect = EventEffect.Stop, hours = 2,
                              baseFine = 2000, needsScheme = true },
        new EventDefinition { id = "transport", minDays = 4, maxDays = 8, effect = EventEffect.Stop, hours = 2,
                              baseFine = 2000, needsScheme = true },

        // Аварії: полагодити одразу за гроші або чекати
        Accident("sewer", 7, 14, 3),
        Accident("power", 7, 14, 2),
        Accident("fridge", 6, 12, 2, "branch_food"),
        Accident("till", 6, 12, 2, "branch_trade"),
        Accident("water", 6, 12, 2, "branch_beauty"),
        Accident("internet", 6, 12, 2, "branch_it"),
        Accident("truck", 6, 12, 3, "branch_logistics"),
        Accident("pump", 6, 12, 2, "branch_fuel"),
        Accident("lift", 6, 12, 2, "branch_hotels"),
        Accident("machine", 6, 12, 3, "branch_production"),
        Accident("tractor", 6, 12, 3, "branch_agro"),
        Accident("carlift", 6, 12, 2, "branch_cars"),
        Accident("scanner", 6, 12, 3, "branch_medicine"),
        Accident("sound", 6, 12, 2, "branch_entertainment"),

        new EventDefinition { id = "tv", positive = true, minDays = 25, maxDays = 35,
                              effect = EventEffect.Income, value = 3, hours = 1 },
        new EventDefinition { id = "blogger", positive = true, minDays = 15, maxDays = 25,
                              effect = EventEffect.Income, value = 1.5, hours = 24 },
        new EventDefinition { id = "award", positive = true, minDays = 50, maxDays = 70,
                              effect = EventEffect.Income, value = 1.05, hours = 0 },
        new EventDefinition { id = "supplier", positive = true, minDays = 10, maxDays = 14,
                              effect = EventEffect.CustomerCost, value = 0.8, hours = 7 * 24 },
    };

    // Сюжет, який замовляють у магазині: сам не трапляється, тож у списку його немає
    public static readonly EventDefinition Story = new EventDefinition
        { id = "story", positive = true, effect = EventEffect.Income, value = 3, hours = 2 };

    static EventDefinition Accident(string id, double minDays, double maxDays, double hours, string branch = null) =>
        new EventDefinition { id = id, minDays = minDays, maxDays = maxDays, effect = EventEffect.Stop, hours = hours,
                              baseFine = 800, accident = true, targetBranch = branch };

    public static readonly ProtectionDefinition[] Protections =
    {
        new ProtectionDefinition { id = "cleaning",     cost = 500, days = 30 },
        new ProtectionDefinition { id = "accountant",   cost = 800, days = 30 },
        new ProtectionDefinition { id = "extinguisher", cost = 300 },
        new ProtectionDefinition { id = "tent",         cost = 400 },
    };

    public static EventDefinition FindEvent(string id) =>
        id == Story.id ? Story : System.Array.Find(Events, e => e.id == id);
}
