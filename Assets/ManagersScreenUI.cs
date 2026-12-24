using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Екран "Менеджери": наймання для кожного відкритого бізнесу
public class ManagersScreenUI : MonoBehaviour
{
    private class RowView
    {
        public Branch branch;
        public BusinessState state;
        public GameObject root;
        public TMP_Text label;
        public Button button;
    }

    private readonly List<RowView> _rows = new List<RowView>();

    void Awake()
    {
        var content = UIFactory.ScrollList(transform);
        foreach (var branch in GameManager.Instance.branches)
        {
            if (branch == null) continue;
            foreach (var state in branch.Businesses)
            {
                var row  = UIFactory.Row(content, 130);
                var view = new RowView { branch = branch, state = state, root = row.gameObject };
                view.label  = UIFactory.Text(row, 36);
                view.button = UIFactory.Button(row, () => view.branch.HireManager(view.state), 340);
                _rows.Add(view);
            }
        }
    }

    void OnEnable()
    {
        GameManager.Instance.OnMoneyChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnMoneyChanged -= Refresh;
    }

    void Refresh()
    {
        foreach (var row in _rows)
        {
            bool open = row.branch.IsOpen && row.state.isUnlocked;
            row.root.SetActive(open);
            if (!open) continue;

            row.label.text = $"{Loc.T(row.state.data.businessName)}\n<size=80%>{row.branch.GetLocalizedName()}: {Loc.Money(row.branch.branchMoney)}</size>";
            UIFactory.SetLabel(row.button, row.state.hasManager
                ? Loc.T("manager_hired")
                : $"{Loc.T("hire")}\n{Loc.Money(row.state.ManagerCost)}");
            row.button.interactable = !row.state.hasManager && row.branch.branchMoney >= row.state.ManagerCost;
        }
    }
}
