using UnityEngine;

// Усі гілки гри в тому порядку, у якому їх видно: від найлегшого старту до найскладнішого.
// Лежить у Resources, тож нова гілка з'являється в грі без змін у сцені
public class BranchList : ScriptableObject
{
    public BranchData[] branches;

    public static BranchData[] Load() => Resources.Load<BranchList>("Branches").branches;
}
