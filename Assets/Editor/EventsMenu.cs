using UnityEditor;
using UnityEngine;

// Меню для перевірки: справжні події трапляються раз на кілька днів.
// Працює лише під час Play, у збірку гри не потрапляє.
public static class EventsMenu
{
    private const string ROOT = "Бізнес по-українськи/Викликати подію/";

    [MenuItem(ROOT + "Санепідемстанція")]    static void Sanitary() => Trigger("sanitary");
    [MenuItem(ROOT + "Пожежна перевірка")]   static void Fire()     => Trigger("fire");
    [MenuItem(ROOT + "Податкова")]           static void Tax()      => Trigger("tax");
    [MenuItem(ROOT + "Інспекція праці")]     static void Labour()   => Trigger("labour");
    [MenuItem(ROOT + "Кіберполіція")]        static void Cyber()    => Trigger("cyber");
    [MenuItem(ROOT + "Захист споживачів")]   static void Consumer() => Trigger("consumer");
    [MenuItem(ROOT + "Екологічна інспекція")] static void Ecology() => Trigger("ecology");
    [MenuItem(ROOT + "Транспортна інспекція")] static void Transport() => Trigger("transport");
    [MenuItem(ROOT + "Прорив каналізації")]  static void Sewer()    => Trigger("sewer");
    [MenuItem(ROOT + "Аварія цієї гілки")]   static void BranchAccident()
    {
        if (!IsPlaying()) return;
        string branch = GameManager.Instance.currentBranch?.data.branchNameKey;
        var accident  = System.Array.Find(EventDefinitions.Events, e => e.accident && e.targetBranch == branch);
        if (accident != null) Trigger(accident.id);
    }
    [MenuItem(ROOT + "Погана погода")]       static void Weather()  => Trigger("weather");
    [MenuItem(ROOT + "Репортаж на ТБ")]      static void Tv()       => Trigger("tv");
    [MenuItem(ROOT + "Огляд блогера")]       static void Blogger()  => Trigger("blogger");
    [MenuItem(ROOT + "Кращий бізнес району")] static void Award()   => Trigger("award");
    [MenuItem(ROOT + "Вигідний постачальник")] static void Supplier() => Trigger("supplier");

    [MenuItem("Бізнес по-українськи/Закінчити місяць")]
    static void FinishMonth()
    {
        if (IsPlaying()) GameManager.Instance.FinishMonth();
    }

    [MenuItem("Бізнес по-українськи/Зняти весь захист")]
    static void ClearProtections()
    {
        if (IsPlaying()) GameManager.Instance.ClearProtections();
    }

    [MenuItem("Бізнес по-українськи/Найняти менеджера безкоштовно")]
    static void HireForFree()
    {
        if (!IsPlaying()) return;
        var branch   = GameManager.Instance.currentBranch;
        var business = branch == null ? null : System.Linq.Enumerable.FirstOrDefault(branch.Businesses,
            candidate => candidate.isUnlocked && !candidate.hasManager);
        if (business == null)
        {
            EditorUtility.DisplayDialog("Менеджери", "У цій гілці немає відкритого бізнесу без менеджера.", "OK");
            return;
        }
        branch.AddMoney(business.ManagerCost); // рівно на найм, рахунок гілки не зміниться
        branch.HireManager(business);
    }

    [MenuItem("Бізнес по-українськи/Ніби мене не було/Пів дня")]    static void AwayHalfDay()  => PretendAway(0.5);
    [MenuItem("Бізнес по-українськи/Ніби мене не було/Добу")]        static void AwayDay()      => PretendAway(1);
    [MenuItem("Бізнес по-українськи/Ніби мене не було/Три дні")]     static void AwayThreeDays() => PretendAway(3);

    [MenuItem("Бізнес по-українськи/Ніби мене не було/Годину, з доходом")]
    static void ClosedForHour()
    {
        if (IsPlaying()) GameManager.Instance.PretendClosed(1);
    }

    [MenuItem("Бізнес по-українськи/Магазин/Додати 10 діамантів")]
    static void AddDiamonds()
    {
        if (IsPlaying()) GameManager.Instance.AddDiamonds(10);
    }

    [MenuItem("Бізнес по-українськи/Додати $100 млн на розкіш")]
    static void AddDollars()
    {
        if (IsPlaying()) GameManager.Instance.AddDollars(100e6);
    }

    [MenuItem("Бізнес по-українськи/Вибори/Закінчити мандат і чекання")]
    static void EndMandate()
    {
        if (!IsPlaying()) return;
        var state = GameManager.Instance.Elections.State;
        state.mandateUntil = state.retryAt = 0; // гра помітить за секунду
    }

    [MenuItem("Бізнес по-українськи/Вибори/Стати депутатом Верховної Ради")]
    static void JoinRada()
    {
        if (!IsPlaying()) return;
        var state = GameManager.Instance.Elections.State;
        state.level = Elections.LEVELS;
        state.mandateUntil = GameManager.Now + Elections.MANDATE_DAYS * 24 * 3600;
        GameManager.Instance.SyncCouncil();
        GameManager.Instance.NotifyBusinessesChanged();
        ElectionScreenUI.Open(); // картка вгорі з'являється лише від двох гілок
    }

    [MenuItem("Бізнес по-українськи/Вибори/Наступна сесія ради зараз")]
    static void NextSession()
    {
        if (!IsPlaying()) return;
        var gm = GameManager.Instance;
        gm.SyncCouncil();
        if (!gm.Council.HasMoreSessions(gm.Elections)) return;
        long wait = System.Math.Max(0, gm.Council.NextAt - GameManager.Now);
        gm.Elections.State.mandateUntil = gm.Council.State.mandate -= wait; // мандат скінчиться раніше на стільки ж
    }

    [MenuItem("Бізнес по-українськи/Магазин/Забути покупки")]
    static void ForgetPurchases()
    {
        if (IsPlaying()) GameManager.Instance.ForgetPurchases();
    }

    static void PretendAway(double days)
    {
        if (!IsPlaying()) return;
        bool hired = System.Array.Exists(GameManager.Instance.branches, branch =>
            branch.IsOpen && System.Linq.Enumerable.Any(branch.Businesses, business => business.hasManager));
        if (hired) GameManager.Instance.PretendAway(days);
        else EditorUtility.DisplayDialog("Менеджери", "Спершу найміть менеджера. Для перевірки є пункт меню «Найняти менеджера безкоштовно».", "OK");
    }

    static bool IsPlaying()
    {
        if (Application.isPlaying && GameManager.Instance != null) return true;
        EditorUtility.DisplayDialog("Події", "Спершу натисніть Play.", "OK");
        return false;
    }

    static void Trigger(string id)
    {
        if (!IsPlaying()) return;
        if (!GameManager.Instance.TriggerEvent(id))
            EditorUtility.DisplayDialog("Події",
                "Зараз не вийде: вікно події вже відкрите або немає бізнесу, на який вона ще не діє. "+
                "Нові інспекції приходять лише туди, де ввімкнено відповідну сіру схему.", "OK");
    }
}
