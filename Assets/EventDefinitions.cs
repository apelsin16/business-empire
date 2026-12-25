public enum EventEffect
{
    Stop,        // бізнес не заробляє
    FreezeCash,  // касу не можна забрати
    Income,      // множник доходу бізнесу
    UpgradeCost  // множник ціни апгрейдів у всіх гілках
}

public class EventDefinition
{
    public string id;             // ключ у GameStrings: event_<id>, event_<id>_text
    public bool positive;
    public double minDays;        // як часто буває (GDD 11.1)
    public double maxDays;
    public EventEffect effect;
    public double value = 1;      // множник для Income та UpgradeCost
    public double hours;          // тривалість; 0 = назавжди
    public double baseFine;       // 0 = відкупитися не можна
    public string protection;     // захист, який відбиває подію
    public string targetBranch;   // лише бізнеси цієї гілки
    public string targetBusiness; // лише цей бізнес
}

public class ProtectionDefinition
{
    public string id;    // ключ у GameStrings: protection_<id>
    public double cost;  // за один рівень бізнесів, які він захищає
    public int days;     // 0 = разова покупка назавжди
}

// Події та захист із розділу 11 GDD. Трудова інспекція, юрист, охорона й соцмережі
// чекають на мотивацію менеджерів, крадіжки та репутацію, яких у грі ще немає.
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

        new EventDefinition { id = "tv", positive = true, minDays = 25, maxDays = 35,
                              effect = EventEffect.Income, value = 3, hours = 1 },
        new EventDefinition { id = "blogger", positive = true, minDays = 15, maxDays = 25,
                              effect = EventEffect.Income, value = 1.5, hours = 24 },
        new EventDefinition { id = "award", positive = true, minDays = 50, maxDays = 70,
                              effect = EventEffect.Income, value = 1.05, hours = 0 },
        new EventDefinition { id = "supplier", positive = true, minDays = 10, maxDays = 14,
                              effect = EventEffect.UpgradeCost, value = 0.8, hours = 7 * 24 },
    };

    public static readonly ProtectionDefinition[] Protections =
    {
        new ProtectionDefinition { id = "cleaning",     cost = 500, days = 30 },
        new ProtectionDefinition { id = "accountant",   cost = 800, days = 30 },
        new ProtectionDefinition { id = "extinguisher", cost = 300 },
        new ProtectionDefinition { id = "tent",         cost = 400 },
    };

    public static EventDefinition FindEvent(string id) => System.Array.Find(Events, e => e.id == id);
}
