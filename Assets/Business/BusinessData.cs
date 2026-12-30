using UnityEngine;

[CreateAssetMenu(fileName = "NewBusiness", menuName = "Бізнес по-українськи/Business Data")]
public class BusinessData : ScriptableObject
{
    [Header("Основне")]
    public string businessName = "New Business";
    public double baseIncome   = 10;   // за один цикл від одного клієнта
    public float  cycleTime    = 5f;

    [Header("Клієнти")]
    public double customerCost       = 100;  // ціна першого клієнта
    public double customerCostGrowth = 1.07; // у скільки разів кожен наступний дорожчий
    public int[]  targets            = { 20, 50, 100, 200 }; // на скількох клієнтах дохід стрибає

    [Header("Відкриття")]
    public double unlockCost   = 0;    // 0 = відкритий з початку

    [Header("Каса")]
    public double cashRegisterMax = 500; // максимум каси, поки клієнтів мало; далі росте разом із ними

    [Header("Менеджер")]
    public double managerHireCost = 1000; // одноразова оплата, за кожного клієнта

    [Header("Інкасація (автозбір)")]
    public double collectionCostPercent = 0.05; // 5% від суми
}
