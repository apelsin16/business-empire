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
    public readonly string[] sourceBranches; // branchNameKey; рівня має досягти кожна
    public readonly int requiredLevel;
    public readonly SynergyEffect effect;
    public readonly double value;            // 0.2 = 20%
    public readonly string textKey;          // опис бонусу в GameStrings
    public readonly string[] targetBranches; // лише для Income

    public Synergy(string[] sourceBranches, int requiredLevel, SynergyEffect effect, double value,
                   string textKey, params string[] targetBranches)
    {
        this.sourceBranches = sourceBranches;
        this.requiredLevel  = requiredLevel;
        this.effect         = effect;
        this.value          = value;
        this.textKey        = textKey;
        this.targetBranches = targetBranches;
    }
}

// Бонуси між гілками (GDD 4 і 11.7). Рівень гілки — сума рівнів її відкритих бізнесів.
public class Synergies
{
    private const string FOOD = "branch_food", TRADE = "branch_trade", BEAUTY = "branch_beauty",
        IT = "branch_it", LOGISTICS = "branch_logistics", FUEL = "branch_fuel",
        HOTELS = "branch_hotels", PRODUCTION = "branch_production";

    public static readonly Synergy[] All =
    {
        Income(0.20, 5, new[] { LOGISTICS },      FOOD, TRADE),
        Income(0.30, 5, new[] { FUEL },           LOGISTICS),
        Income(0.25, 5, new[] { FOOD, HOTELS },   FOOD, HOTELS),
        Income(0.15, 8, new[] { TRADE },          PRODUCTION),
        Income(0.20, 6, new[] { BEAUTY, HOTELS }, BEAUTY, HOTELS),
        new Synergy(new[] { IT }, 3, SynergyEffect.UpgradeCost, 0.15, "synergy_upgrade_cost"),
        new Synergy(new[] { IT }, 5, SynergyEffect.Fines,       0.15, "synergy_fines"),
        new Synergy(new[] { IT }, 7, SynergyEffect.TransferTax, 0.10, "synergy_transfer_tax"),
    };

    static Synergy Income(double value, int level, string[] sources, params string[] targets) =>
        new Synergy(sources, level, SynergyEffect.Income, value, "synergy_income", targets);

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

    // Якщо гілок кілька, рахується найслабша
    public int GetSourceLevel(Synergy synergy)
    {
        int level = int.MaxValue;
        foreach (var key in synergy.sourceBranches)
            level = Math.Min(level, FindBranch(key)?.Level ?? 0);
        return level;
    }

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
                    foreach (var target in synergy.targetBranches)
                    {
                        income.TryGetValue(target, out double current);
                        income[target] = current + synergy.value;
                    }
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
