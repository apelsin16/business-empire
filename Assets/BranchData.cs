using UnityEngine;

[CreateAssetMenu(fileName = "NewBranch", menuName = "Business Empire/Branch Data")]
public class BranchData : ScriptableObject
{
    public string branchNameKey;      // ключ локалізації (branch_food, branch_it, branch_logistics)
    public string branchIcon;         // емодзі або назва іконки
    public BusinessData[] businesses; // бізнеси в гілці по порядку
}
