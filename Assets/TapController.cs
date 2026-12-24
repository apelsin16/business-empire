using UnityEngine;
using UnityEngine.UI;

public class TapController : MonoBehaviour
{
    [Header("Налаштування")]
    [Tooltip("Множник доходу за натискання (1 = базовий дохід гілки)")]
    public float tapMultiplier = 1f;

    void Start() => UIFactory.SetLabel(GetComponent<Button>(), Loc.T("collect_revenue"));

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
