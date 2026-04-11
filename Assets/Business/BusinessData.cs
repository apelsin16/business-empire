using UnityEngine;

[CreateAssetMenu(fileName = "NewBusiness", menuName = "Business Empire/Business Data")]
public class BusinessData : ScriptableObject
{
    public string businessName = "New Business";
    public double baseIncome = 10;
    public double upgradeCost = 50;
    public float cycleTime = 5f;
    public Sprite icon;
    public Sprite[] levelSprites; // зображення для різних рівнів (кожні 5 рівнів нове)
}