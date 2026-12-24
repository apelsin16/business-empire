using System;
using System.Collections.Generic;

public enum SynergyEffect
{
    Income,      // більше доходу цільової гілки
    UpgradeCost, // дешевші апгрейди в усіх гілках
    TransferTax, // менший податок на перекази
    Fines        // менші штрафи від перевірок
}

public class Synergy
{
    public readonly string sourceBranch;  // branchNameKey
    public readonly int requiredLevel;
    public readonly SynergyEffect effect;
    public readonly double value;         // 0.2 = 20%
    public readonly string targetBranch;  // лише для Income
    public readonly string textKey;       // опис бонусу в GameStrings

    public Synergy(string sourceBranch, int requiredLevel, SynergyEffect effect, double value,
                   string textKey, string targetBranch = null)
    {
        this.sourceBranch  = sourceBranch;
        this.requiredLevel = requiredLevel;
        this.effect        = effect;
        this.value         = value;
        this.textKey       = textKey;
        this.targetBranch  = targetBranch;
    }
}

// Бонуси між гілками (GDD 4 і 11.7). Рівень гілки — сума рівнів її відкритих бізнесів.
public class Synergies
{
    // Лише ті, для яких у грі вже є обидві гілки
    public static readonly Synergy[] All =
    {
        new Synergy("branch_logistics", 5, SynergyEffect.Income,      0.20, "synergy_food_income", "branch_food"),
        new Synergy("branch_it",        3, SynergyEffect.UpgradeCost, 0.15, "synergy_upgrade_cost"),
        new Synergy("branch_it",        5, SynergyEffect.Fines,       0.15, "synergy_fines"),
        new Synergy("branch_it",        7, SynergyEffect.TransferTax, 0.10, "synergy_transfer_tax"),
    };

    private readonly IReadOnlyList<Branch> _branches;

    // Множник податку: 0.9 = на 10% менше від базового
    public double TaxFactor { get; private set; } = 1;

    // Множник штрафів від перевірок
    public double FineFactor { get; private set; } = 1;

    public Synergies(IReadOnlyList<Branch> branches) => _branches = branches;

    public Branch FindBranch(string key)
    {
        foreach (var branch in _branches)
            if (branch != null && branch.data != null && branch.data.branchNameKey == key)
                return branch;
        return null;
    }

    public int GetSourceLevel(Synergy synergy) => FindBranch(synergy.sourceBranch)?.Level ?? 0;

    public bool IsActive(Synergy synergy) => GetSourceLevel(synergy) >= synergy.requiredLevel;

    // Викликає GameManager.RefreshBonuses
    public void Refresh()
    {
        double upgradeCost = 1;
        double tax = 1;
        double fines = 1;
        var income = new Dictionary<string, double>();

        foreach (var synergy in All)
        {
            if (!IsActive(synergy)) continue;
            switch (synergy.effect)
            {
                case SynergyEffect.Income:
                    income.TryGetValue(synergy.targetBranch, out double bonus);
                    income[synergy.targetBranch] = bonus + synergy.value;
                    break;
                case SynergyEffect.UpgradeCost: upgradeCost -= synergy.value; break;
                case SynergyEffect.TransferTax: tax -= synergy.value; break;
                case SynergyEffect.Fines:       fines -= synergy.value; break;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        TaxFactor  = tax;
        FineFactor = fines;
        foreach (var branch in _branches)
        {
            if (branch == null || branch.data == null) continue;
            income.TryGetValue(branch.data.branchNameKey, out double bonus);
            foreach (var business in branch.Businesses)
            {
                business.incomeFactor      = 1 + bonus;
                business.upgradeCostFactor = upgradeCost;
            }
        }
    }
}
