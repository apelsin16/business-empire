using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Екран "Менеджери": наймання для кожного відкритого бізнесу, згруповано за гілками
public class ManagersScreenUI : MonoBehaviour
{
    private const float ROW_HEIGHT   = 162f;
    private const float ACTION_WIDTH = 260f;

    private class BranchView
    {
        public Branch branch;
        public GameObject header;
        public TMP_Text money;
    }

    private class RowView
    {
        public Branch branch;
        public BusinessState state;
        public GameObject root;
        public Image picture;
        public TMP_Text caption;
        public GameButton hire;
        public TMP_Text hired;
    }

    private readonly List<BranchView> _branches = new List<BranchView>();
    private readonly List<RowView> _rows = new List<RowView>();

    void Awake()
    {
        var content = UIFactory.ScrollList(transform);
        UIFactory.Text(content, 32).text = Loc.T("managers_hint");

        foreach (var branch in GameManager.Instance.branches)
        {
            if (branch == null || branch.data == null) continue;

            var header = UIFactory.Line(content);
            UIFactory.Title(header, 41).text = branch.GetLocalizedName();
            _branches.Add(new BranchView
            {
                branch = branch,
                header = header.gameObject,
                money  = UIFactory.Text(header, 32, UIFactory.AUTO)
            });

            foreach (var state in branch.Businesses) _rows.Add(BuildRow(content, branch, state));
        }
    }

    static RowView BuildRow(Transform content, Branch branch, BusinessState state)
    {
        var row  = UIFactory.Row(content, ROW_HEIGHT);
        var view = new RowView { branch = branch, state = state, root = row.gameObject };
        view.picture = BusinessCard.BuildThumbnail(row, 130);
        view.caption = UIFactory.Caption(row, Loc.T(state.data.businessName));
        view.hire    = UIFactory.Button(row, () => branch.HireManager(state), ACTION_WIDTH);
        view.hired   = UIFactory.Title(row, 34, ACTION_WIDTH);
        view.hired.alignment = TextAlignmentOptions.Center;
        view.hired.color     = Theme.Positive;
        view.hired.text      = Loc.T("manager_hired");
        return view;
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
        foreach (var view in _branches)
        {
            view.header.SetActive(view.branch.IsOpen);
            view.money.text = Loc.Money(view.branch.branchMoney);
        }

        foreach (var row in _rows)
        {
            bool open = row.branch.IsOpen && row.state.isUnlocked;
            row.root.SetActive(open);
            if (!open) continue;

            row.picture.sprite = row.state.Picture;
            row.caption.text   = Loc.T(row.state.hasManager ? "manager_collects" : "manager_none");
            row.hire.gameObject.SetActive(!row.state.hasManager);
            row.hired.gameObject.SetActive(row.state.hasManager);
            UIFactory.SetLabel(row.hire, $"{Loc.T("hire")}\n{Loc.Money(row.state.ManagerCost)}");
            row.hire.interactable = row.branch.branchMoney >= row.state.ManagerCost;
        }
    }
}
