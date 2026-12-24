using UnityEngine;

[CreateAssetMenu(fileName = "NewBusiness", menuName = "Бізнес по-українськи/Business Data")]
public class BusinessData : ScriptableObject
{
    [Header("Основне")]
    public string businessName = "New Business";
    public double baseIncome   = 10;
    public double upgradeCost  = 50;
    public float  cycleTime    = 5f;

    [Header("Відкриття")]
    public double unlockCost   = 0;    // 0 = відкритий з початку

    [Header("Каса")]
    public double cashRegisterMax = 500; // максимум каси

    [Header("Менеджер")]
    public double managerHireCost = 1000; // одноразова оплата

    [Header("Інкасація (автозбір)")]
    public double collectionCostPercent = 0.05; // 5% від суми

    [Header("Візуал")]
    public Sprite icon;
    public Sprite[] levelSprites;
}
