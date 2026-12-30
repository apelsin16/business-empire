using System;
using UnityEngine;

// Скільки клієнтів залучає один дотик: 1, 10 чи на всі гроші. Вибір спільний для всіх бізнесів
public static class BuyMode
{
    public const int ALL_MONEY = 0;
    public static readonly int[] Modes = { 1, 10, ALL_MONEY };

    private const string KEY = "buy_mode";

    public static int Current { get; private set; } = PlayerPrefs.GetInt(KEY, 1);

    public static void Choose(int mode)
    {
        Current = mode;
        PlayerPrefs.SetInt(KEY, mode);
        GameManager.Instance.NotifyMoneyChanged(); // на кнопках інші ціни
    }

    // Не більше, ніж лишилося до останньої цілі. Коли грошей немає й на одного, кнопка показує його ціну
    public static int Count(BusinessState business, double money)
    {
        int left = business.MaxCustomers - business.customers;
        return Current == ALL_MONEY
            ? Math.Min(left, Math.Max(1, business.AffordableCustomers(money)))
            : Math.Min(left, Current);
    }
}
