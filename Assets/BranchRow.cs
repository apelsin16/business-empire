using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Рядок у списку "Усі гілки": гроші відкритої гілки або ціна закритої
public class BranchRow : MonoBehaviour
{
    private const float HEIGHT       = 170f;
    private const float PICTURE_SIZE = 138f;
    private const float LOCK_SIZE    = 52f;
    private const float ACTION_WIDTH = 220f;

    private Branch _branch;
    private TMP_Text _caption;

    public static GameObject Create(Transform list, Branch branch, UnityAction onShow)
    {
        var rect = UIFactory.Row(list, HEIGHT);
        var row  = rect.gameObject.AddComponent<BranchRow>();
        row._branch = branch;
        row.Build(onShow);
        row.Refresh();
        return rect.gameObject;
    }

    void Start()     => GameManager.Instance.OnMoneyChanged += Refresh;
    void OnDestroy() { if (GameManager.Instance != null) GameManager.Instance.OnMoneyChanged -= Refresh; }

    void Build(UnityAction onShow)
    {
        var picture = BusinessCard.BuildThumbnail(transform, _branch.Businesses[0].data, PICTURE_SIZE);
        if (!_branch.IsOpen)
        {
            picture.color = new Color(1, 1, 1, 0.4f);
            var icon = UIFactory.Create("Lock", picture.transform.parent, typeof(Image));
            icon.sizeDelta = new Vector2(LOCK_SIZE, LOCK_SIZE);
            icon.GetComponent<Image>().sprite = Theme.Icon("lock");
            icon.GetComponent<Image>().color  = Theme.Ink;
        }

        _caption = UIFactory.Caption(transform, _branch.GetLocalizedName());
        var show = UIFactory.Button(transform, onShow, ACTION_WIDTH);
        show.SetStyle(Theme.Quiet);
        UIFactory.SetLabel(show, Loc.T("branch_show"));
    }

    void Refresh() =>
        _caption.text = _branch.IsOpen && _branch.Expenses.HasDebt
            ? $"{Loc.Money(_branch.branchMoney)}\n<color=#C9202F>{Loc.T("expenses_debt", Loc.Money(_branch.Expenses.TotalDebt))}</color>"
            : _branch.IsOpen
            ? $"{Loc.Money(_branch.branchMoney)}\n{Loc.T("legendary_in_branch", _branch.LegendaryCount, _branch.Businesses.Count)}"
            : Loc.T("branch_open", Loc.Dollars(GameManager.Instance.NextBranchCost));
}
