using System;

// Настрій менеджера (GDD 10.1 і 10.3): псується, поки власника немає в грі.
// Числа зберігаються у файлі збереження, тож порядок не міняти
public enum ManagerMood
{
    Happy,  // працює на повну
    Bored,  // минає сам, щойно власник трохи побуде в грі
    Sad,    // потрібна премія
    Strike  // потрібна більша премія
}

public static class ManagerMoods
{
    private const double HOUR = 3600;

    public static ManagerMood AfterAway(double seconds) =>
        seconds >= 72 * HOUR ? ManagerMood.Strike :
        seconds >= 24 * HOUR ? ManagerMood.Sad :
        seconds >= 12 * HOUR ? ManagerMood.Bored : ManagerMood.Happy;

    public static double IncomeFactor(ManagerMood mood)
    {
        switch (mood)
        {
            case ManagerMood.Happy:  return 1;
            case ManagerMood.Bored:  return 0.9;
            case ManagerMood.Sad:    return 0.7;
            case ManagerMood.Strike: return 0.4;
            default: throw new ArgumentOutOfRangeException(nameof(mood));
        }
    }

    // Ключ у GameStrings і назва малюнка: mood_happy, mood_bored…
    public static string Key(ManagerMood mood) => "mood_" + mood.ToString().ToLowerInvariant();
}
