using UnityEngine;

public class TapController : MonoBehaviour
{
    [Header("Налаштування")]
    [Tooltip("Множник доходу за натискання (1 = базовий дохід гілки)")]
    public float tapMultiplier = 1f;

    // Підключається до OnClick кнопки "Зібрати виручку"
    public void CollectRevenue()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        double income = gm.GetIncomePerTap() * tapMultiplier;

        if (gm.currentBranch != null)
            gm.currentBranch.AddMoney(income);
        else
            gm.AddMoney(income);
    }
}
