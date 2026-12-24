using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

public class Business : MonoBehaviour
{
    [Header("Дані")]
    public BusinessData data;

    [Header("UI елементи")]
    public TMP_Text nameText;
    public TMP_Text incomeText;
    public TMP_Text cashRegisterText;   // показує поточну касу / максимум
    public TMP_Text upgradeButtonText;
    public TMP_Text collectButtonText;
    public Image    businessImage;
    public GameObject lockedOverlay;    // накладка "🔒 Відкрити за X грн"
    public TMP_Text   unlockPriceText;

    // Стан бізнесу (зберігається)
    [HideInInspector] public bool   isUnlocked    = false;
    [HideInInspector] public int    level         = 1;
    [HideInInspector] public double cashRegister  = 0;
    [HideInInspector] public bool   hasManager    = false;
    [HideInInspector] public bool   hasCollection = false;

    private Branch _branch;
    private float  _timer = 0f;
    private float  _managerTimer = 0f;
    private const float MANAGER_COLLECT_INTERVAL = 60f; // менеджер збирає раз на хвилину

    void Awake()
    {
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

    void OnLocaleChanged(Locale locale) => UpdateUI();

    void Update()
    {
        if (!isUnlocked || data == null) return;

        // Генерація доходу в касу
        if (cashRegister < data.cashRegisterMax)
        {
            _timer += Time.deltaTime;
            if (_timer >= data.cycleTime)
            {
                _timer = 0f;
                double income = data.baseIncome * level;
                cashRegister = System.Math.Min(cashRegister + income, data.cashRegisterMax);
                UpdateCashRegisterUI();
            }
        }

        // Менеджер — автоматично збирає касу в гілку
        if (hasManager && cashRegister > 0)
        {
            _managerTimer += Time.deltaTime;
            if (_managerTimer >= MANAGER_COLLECT_INTERVAL)
            {
                _managerTimer = 0f;
                CollectTooBranch();
            }
        }
    }

    // Гравець вручну натискає "Зібрати"
    public void ManualCollect()
    {
        if (!isUnlocked || cashRegister <= 0) return;
        CollectTooBranch();
    }

    // Активувати інкасацію (разовий виклик, коштує %)
    public void CallCollection()
    {
        if (!isUnlocked || cashRegister <= 0) return;
        double fee     = cashRegister * data.collectionCostPercent;
        double received = cashRegister - fee;
        cashRegister = 0;
        if (_branch != null) _branch.AddMoney(received);
        else GameManager.Instance.AddMoney(received);
        UpdateCashRegisterUI();
    }

    // Найняти менеджера
    public void HireManager()
    {
        if (hasManager) return;
        double cost = data.managerHireCost * level;
        bool paid = (_branch != null)
            ? _branch.SpendMoney(cost)
            : GameManager.Instance.SpendMoney(cost);
        if (paid) { hasManager = true; UpdateUI(); }
    }

    // Відкрити бізнес
    public void Unlock()
    {
        if (isUnlocked) return;
        bool paid = (_branch != null)
            ? _branch.SpendMoney(data.unlockCost)
            : GameManager.Instance.SpendMoney(data.unlockCost);
        if (paid) { isUnlocked = true; UpdateUI(); }
    }

    // Апгрейд
    public void Upgrade()
    {
        if (!isUnlocked) return;
        double cost = data.upgradeCost * level;
        bool success = (_branch != null)
            ? _branch.SpendMoney(cost)
            : GameManager.Instance.SpendMoney(cost);
        if (success) { level++; UpdateUI(); }
    }

    // ---- Приватні методи ----

    void CollectTooBranch()
    {
        double amount = cashRegister;
        cashRegister = 0;
        if (_branch != null) _branch.AddMoney(amount);
        else GameManager.Instance.AddMoney(amount);
        UpdateCashRegisterUI();
    }

    void UpdateCashRegisterUI()
    {
        if (cashRegisterText != null)
            cashRegisterText.text = $"{HeaderUI.FormatMoney(cashRegister)} / {HeaderUI.FormatMoney(data.cashRegisterMax)}";
    }

    void UpdateUI()
    {
        // Замкнений стан
        if (lockedOverlay != null)
            lockedOverlay.SetActive(!isUnlocked);
        if (unlockPriceText != null && !isUnlocked)
            unlockPriceText.text = $"🔒 {HeaderUI.FormatMoney(data.unlockCost)} грн";

        if (!isUnlocked) return;

        double income = data.baseIncome * level;
        double cost   = data.upgradeCost * level;

        string incomeLabel  = LocalizationSettings.StringDatabase.GetLocalizedString("GameStrings", "income");
        string upgradeLabel = LocalizationSettings.StringDatabase.GetLocalizedString("GameStrings", "upgrade");
        string collectLabel = LocalizationSettings.StringDatabase.GetLocalizedString("GameStrings", "collect");

        if (nameText != null)          nameText.text          = data.businessName;
        if (incomeText != null)        incomeText.text        = $"{incomeLabel}: {HeaderUI.FormatMoney(income)} грн";
        if (upgradeButtonText != null) upgradeButtonText.text = $"{upgradeLabel} ({HeaderUI.FormatMoney(cost)} грн)";
        if (collectButtonText != null) collectButtonText.text = hasManager ? "👔 Менеджер" : collectLabel;

        UpdateCashRegisterUI();

        // Зображення за рівнем
        if (businessImage != null && data.levelSprites != null && data.levelSprites.Length > 0)
        {
            int idx = Mathf.Min(level / 5, data.levelSprites.Length - 1);
            if (data.levelSprites[idx] != null)
                businessImage.sprite = data.levelSprites[idx];
        }
    }
}
