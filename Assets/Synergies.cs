using System;
using System.Collections.Generic;

public enum SynergyEffect
{
    Income,      // більше доходу цільової гілки
    CustomerCost, // дешевші клієнти в усіх гілках
    TransferTax, // менший податок на перекази
    Fines        // менші штрафи від перевірок
}

public class Synergy
{
    public readonly string[] sourceBranches; // branchNameKey; стільки клієнтів має зібрати кожна
    public readonly int requiredCustomers;
    public readonly SynergyEffect effect;
    public readonly double value;            // 0.2 = 20%
    public readonly string textKey;          // опис бонусу в GameStrings
    public readonly string[] targetBranches; // лише для Income

    public Synergy(string[] sourceBranches, int requiredCustomers, SynergyEffect effect, double value,
                   string textKey, params string[] targetBranches)
    {
        this.sourceBranches = sourceBranches;
        this.requiredCustomers  = requiredCustomers;
        this.effect         = effect;
        this.value          = value;
        this.textKey        = textKey;
        this.targetBranches = targetBranches;
    }
}

// Бонуси між гілками (GDD 4 і 11.7). Рахуються клієнти всіх відкритих бізнесів гілки.
public class Synergies
{
    private const string FOOD = "branch_food", TRADE = "branch_trade", BEAUTY = "branch_beauty",
        IT = "branch_it", LOGISTICS = "branch_logistics", FUEL = "branch_fuel",
        HOTELS = "branch_hotels", PRODUCTION = "branch_production";

    public static readonly Synergy[] All =
    {
        Income(0.20, 50, new[] { LOGISTICS },      FOOD, TRADE),
        Income(0.30, 50, new[] { FUEL },           LOGISTICS),
        Income(0.25, 50, new[] { FOOD, HOTELS },   FOOD, HOTELS),
        Income(0.15, 80, new[] { TRADE },          PRODUCTION),
        Income(0.20, 60, new[] { BEAUTY, HOTELS }, BEAUTY, HOTELS),
        new Synergy(new[] { IT }, 30, SynergyEffect.CustomerCost, 0.15, "synergy_upgrade_cost"),
        new Synergy(new[] { IT }, 50, SynergyEffect.Fines,       0.15, "synergy_fines"),
        new Synergy(new[] { IT }, 70, SynergyEffect.TransferTax, 0.10, "synergy_transfer_tax"),
    };

    static Synergy Income(double value, int customers, string[] sources, params string[] targets) =>
        new Synergy(sources, customers, SynergyEffect.Income, value, "synergy_income", targets);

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
    public int GetSourceCustomers(Synergy synergy)
    {
        int customers = int.MaxValue;
        foreach (var key in synergy.sourceBranches)
            customers = Math.Min(customers, FindBranch(key)?.Customers ?? 0);
        return customers;
    }

    public bool IsActive(Synergy synergy) => GetSourceCustomers(synergy) >= synergy.requiredCustomers;

    // Викликає GameManager.RefreshBonuses
    public void Refresh()
    {
        double customerCost = 1;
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
                case SynergyEffect.CustomerCost: customerCost -= synergy.value; break;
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
                business.customerCostFactor = customerCost;
            }
        }
    }
}
