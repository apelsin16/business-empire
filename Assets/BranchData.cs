using UnityEngine;

[CreateAssetMenu(fileName = "NewBranch", menuName = "Бізнес по-українськи/Branch Data")]
public class BranchData : ScriptableObject
{
    [Header("Ідентифікація")]
    public string branchNameKey; // ключ локалізації
    public string branchIcon;

    [Header("Бізнеси (по порядку відкриття)")]
    public BusinessData[] businesses;
}
