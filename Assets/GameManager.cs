using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public double personalMoney = 0;
    public int diamonds = 0;
    public int forbesRank = 999;

    public Branch[] branches;
    public Branch currentBranch;

    public Synergies Synergies { get; private set; }

    // Події — UI підписується і оновлюється тільки при змінах
    public event Action OnMoneyChanged;
    public event Action OnDiamondsChanged;
    public event Action OnBranchChanged;

    private float _saveTimer = 0f;
    private const float AUTO_SAVE_INTERVAL = 30f;

    // GDD 5.4: офлайн-дохід накопичується максимум 4 години
    private const double MAX_OFFLINE_SECONDS = 4 * 3600;
    private const double MIN_POPUP_SECONDS   = 60;
    private DateTime? _pausedAt;
    private double _offlineSeconds;
    private double _offlineEarned;

    void Awake()
    {
        Instance = this;
        if (branches != null && branches.Length > 0)
            currentBranch = branches[0];

        // До Start інших скриптів, щоб UI одразу побачив завантажені дані
        Synergies = new Synergies(branches);
        double secondsAway = SaveSystem.Load();
        Synergies.Refresh(); // офлайн-дохід теж рахується з бонусами
        ApplyOffline(secondsAway);
    }

    void Start()
    {
        ShowOfflinePopup();
    }

    void Update()
    {
        foreach (var branch in branches)
            if (branch != null) branch.Tick(Time.deltaTime);

        _saveTimer += Time.deltaTime;
        if (_saveTimer >= AUTO_SAVE_INTERVAL)
        {
            _saveTimer = 0f;
            SaveSystem.Save();
        }
    }

    // Мобільний: гру згорнули або повернули
    void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            SaveSystem.Save();
            _pausedAt = DateTime.UtcNow;
        }
        else if (_pausedAt.HasValue)
        {
            double seconds = (DateTime.UtcNow - _pausedAt.Value).TotalSeconds;
            _pausedAt = null;
            ApplyOffline(seconds);
            ShowOfflinePopup();
        }
    }

    void ApplyOffline(double seconds)
    {
        seconds = Math.Min(seconds, MAX_OFFLINE_SECONDS);
        if (seconds <= 0) return;

        double earned = 0;
        foreach (var branch in branches)
            if (branch != null) earned += branch.ApplyOffline(seconds);

        _offlineSeconds = seconds;
        _offlineEarned  = earned;
    }

    void ShowOfflinePopup()
    {
        if (_offlineEarned > 0 && _offlineSeconds >= MIN_POPUP_SECONDS)
            OfflinePopup.Show(_offlineEarned, _offlineSeconds);
        _offlineEarned = 0;
    }

    void OnApplicationQuit()
    {
        SaveSystem.Save(); // ПК / редактор
    }

    // Сума всіх рахунків гілок + особистий (для Forbes)
    public double GetTotalAssets()
    {
        double total = personalMoney;
        if (branches != null)
            foreach (var branch in branches)
                if (branch != null)
                    total += branch.branchMoney;
        return total;
    }

    // Дохід за один тап у поточній гілці
    public double GetIncomePerTap() => currentBranch != null ? currentBranch.GetIncomePerTap() : 0;

    // Публічний метод для зовнішніх класів (Branch тощо)
    public void NotifyMoneyChanged() => OnMoneyChanged?.Invoke();

    // Відкрито бізнес або куплено апгрейд
    public void NotifyLevelsChanged()
    {
        Synergies.Refresh();
        NotifyMoneyChanged();
    }

    public void SetCurrentBranch(Branch branch)
    {
        currentBranch = branch;
        OnBranchChanged?.Invoke();
        OnMoneyChanged?.Invoke(); // каса нової гілки
    }

    public void AddMoney(double amount)
    {
        personalMoney += amount;
        OnMoneyChanged?.Invoke();
    }

    public bool SpendMoney(double amount)
    {
        if (personalMoney >= amount)
        {
            personalMoney -= amount;
            OnMoneyChanged?.Invoke();
            return true;
        }
        return false;
    }

    public void AddDiamonds(int amount)
    {
        diamonds += amount;
        OnDiamondsChanged?.Invoke();
    }

    public bool SpendDiamonds(int amount)
    {
        if (diamonds >= amount)
        {
            diamonds -= amount;
            OnDiamondsChanged?.Invoke();
            return true;
        }
        return false;
    }
}
