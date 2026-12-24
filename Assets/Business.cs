using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

// Панель бізнесу: лише показує BusinessState і передає натискання в гілку
public class Business : MonoBehaviour
{
    [Header("UI елементи")]
    public TMP_Text nameText;
    public TMP_Text incomeText;
    public TMP_Text cashRegisterText;   // показує поточну касу / максимум
    public TMP_Text upgradeButtonText;
    public TMP_Text collectButtonText;
    public Image    businessImage;
    public GameObject lockedOverlay;    // накладка для закритого бізнесу
    public TMP_Text   unlockPriceText;

    private Branch _branch;
    private BusinessState _state;
    private double _shownCash = -1;
    private long _shownMinute;
    private Button _upgradeButton;
    private Button _collectButton;
    private Button _unlockButton;

    public void Bind(Branch branch, BusinessState state)
    {
        _branch = branch;
        _state  = state;
        if (upgradeButtonText != null) _upgradeButton = upgradeButtonText.GetComponentInParent<Button>(true);
        if (collectButtonText != null) _collectButton = collectButtonText.GetComponentInParent<Button>(true);
        if (lockedOverlay != null)     _unlockButton  = lockedOverlay.GetComponentInChildren<Button>(true);
        UpdateUI();
    }

    void Start()
    {
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        if (GameManager.Instance != null) GameManager.Instance.OnMoneyChanged += UpdateUI;
    }

    void OnDestroy()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        if (GameManager.Instance != null) GameManager.Instance.OnMoneyChanged -= UpdateUI;
    }

    void OnLocaleChanged(Locale locale) => UpdateUI();

    void Update()
    {
        // Каса росте без подій про гроші, тому стежимо за нею тут
        if (_state == null) return;
        if (_state.cashRegister != _shownCash) UpdateCashRegisterUI();

        // Поки діє наслідок події, показуємо, скільки лишилося
        if ((_state.IsStopped || _state.IsCashFrozen) && GameManager.Now / 60 != _shownMinute) UpdateUI();
    }

    // ---- Кнопки (підключені в prefab) ----

    public void ManualCollect() { if (_state != null) _branch.Collect(_state); }
    public void Unlock()        { if (_state != null) _branch.Unlock(_state); }
    public void Upgrade()       { if (_state != null) _branch.Upgrade(_state); }

    // ---- Відображення ----

    void UpdateCashRegisterUI()
    {
        _shownCash = _state.cashRegister;
        if (cashRegisterText != null)
            cashRegisterText.text = $"{HeaderUI.FormatMoney(_state.cashRegister)} / {Loc.Money(_state.data.cashRegisterMax)}";
        if (_collectButton != null)
            _collectButton.interactable = _state.cashRegister > 0 && !_state.IsCashFrozen;
    }

    void UpdateUI()
    {
        if (_state == null) return;
        var data = _state.data;

        if (nameText != null) nameText.text = Loc.T(data.businessName);

        if (lockedOverlay != null) lockedOverlay.SetActive(!_state.isUnlocked);
        if (!_state.isUnlocked) UpdateLockedUI();

        if (incomeText != null)
            incomeText.text = StatusText();
        if (upgradeButtonText != null)
            upgradeButtonText.text = $"{Loc.T("upgrade")} ({Loc.Money(_state.UpgradeCost)})";
        if (_upgradeButton != null)
            _upgradeButton.interactable = _branch.branchMoney >= _state.UpgradeCost;
        if (collectButtonText != null)
            collectButtonText.text = Loc.T(_state.hasManager ? "manager" : "collect");

        UpdateCashRegisterUI();

        // Зображення за рівнем
        if (businessImage != null && data.levelSprites != null && data.levelSprites.Length > 0)
        {
            int index = Mathf.Min(_state.level / 5, data.levelSprites.Length - 1);
            if (data.levelSprites[index] != null)
                businessImage.sprite = data.levelSprites[index];
        }
    }

    string StatusText()
    {
        long now = GameManager.Now;
        _shownMinute = now / 60;
        if (_state.IsStopped)    return Loc.T("status_stopped", Loc.Duration(_state.stoppedUntil - now));
        if (_state.IsCashFrozen) return Loc.T("status_frozen", Loc.Duration(_state.frozenUntil - now));
        return $"{Loc.T("level")} {_state.level}   +{Loc.Money(_state.IncomePerCycle)}";
    }

    void UpdateLockedUI()
    {
        var blocking = _branch.GetBlockingBusiness(_state);
        if (unlockPriceText != null)
            unlockPriceText.text = blocking != null
                ? Loc.T("unlock_requirement", Loc.T(blocking.data.businessName), BusinessState.LEVEL_TO_UNLOCK_NEXT)
                : Loc.Money(_state.data.unlockCost);
        if (_unlockButton != null)
        {
            _unlockButton.gameObject.SetActive(blocking == null);
            _unlockButton.interactable = _branch.branchMoney >= _state.data.unlockCost;
        }
    }
}
