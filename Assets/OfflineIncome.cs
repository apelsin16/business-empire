using System.Collections.Generic;

// Що менеджери заробили без гравця. Гроші вже на рахунках гілок, а розподіл потрібен для подвоєння
public class OfflineIncome
{
    public double seconds;
    public double total;
    private readonly Dictionary<Branch, double> _byBranch = new Dictionary<Branch, double>();

    public void Add(Branch branch, double amount)
    {
        if (amount <= 0) return;
        total += amount;
        _byBranch.TryGetValue(branch, out double before);
        _byBranch[branch] = before + amount;
    }

    public void PayAgain()
    {
        foreach (var part in _byBranch) part.Key.AddRevenue(part.Value);
    }
}
