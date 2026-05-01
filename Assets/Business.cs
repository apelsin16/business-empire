using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

public class Business : MonoBehaviour
{
    public BusinessData data;

    public TMP_Text nameText;
    public TMP_Text incomeText;
    public TMP_Text upgradeButtonText;
    public TMP_Text collectButtonText;
    public Image businessImage; // зображення бізнесу

    private int level = 1;
    private float timer = 0f;
    private Branch _branch;

    void Awake()
    {
        // Кешуємо один раз — не шукаємо щоразу в Update
        _branch = GetComponentInParent<Branch>();
    }

    void Start()
    {
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        UpdateUI();
    }

    void OnDestroy()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    void OnLocaleChanged(Locale locale)
    {
        UpdateUI();
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= data.cycleTime)
        {
            Collect();
            timer = 0f;
        }
    }

    public void Collect()
    {
        double income = data.baseIncome * level;
        // Гроші йдуть на рахунок гілки, а не загальний
        if (_branch != null)
            _branch.AddMoney(income);
        else
            GameManager.Instance.AddMoney(income);
    }

    public void Upgrade()
    {
        double cost = data.upgradeCost * level;
        // Витрати з рахунку гілки
        bool success = (_branch != null)
            ? _branch.SpendMoney(cost)
            : GameManager.Instance.SpendMoney(cost);

        if (success)
        {
            level++;
            UpdateUI();
        }
    }

    public int GetLevel() => level;

    void UpdateUI()
    {
        double income = data.baseIncome * level;
        double cost = data.upgradeCost * level;

        string incomeLabel = LocalizationSettings.StringDatabase
            .GetLocalizedString("GameStrings", "income");
        string upgradeLabel = LocalizationSettings.StringDatabase
            .GetLocalizedString("GameStrings", "upgrade");
        string collectLabel = LocalizationSettings.StringDatabase
            .GetLocalizedString("GameStrings", "collect");

        if (nameText != null)
            nameText.text = data.businessName;

        incomeText.text = $"{incomeLabel}: {income:F0}\u20B4";
        upgradeButtonText.text = $"{upgradeLabel} ({cost:F0}\u20B4)";

        if (collectButtonText != null)
            collectButtonText.text = collectLabel;

        // Оновлюємо зображення бізнесу залежно від рівня
        if (businessImage != null && data.levelSprites != null && data.levelSprites.Length > 0)
        {
            int spriteIndex = Mathf.Min(level / 5, data.levelSprites.Length - 1);
            if (data.levelSprites[spriteIndex] != null)
                businessImage.sprite = data.levelSprites[spriteIndex];
        }
    }
}