using UnityEngine;
using UnityEngine.UI;

// Вікно події: заплатити, дати хабар чи прийняти наслідок; для решти подій — просто повідомлення
public class EventPopup : MonoBehaviour
{
    private const float NOTICE_HEIGHT     = 560f;
    private const float ACCIDENT_HEIGHT   = 900f;
    private const float INSPECTION_HEIGHT = 1240f; // чотири кнопки й перелік схем
    private const float KUM_HEIGHT        = 140f;  // ще кнопка з кумом

    private Button _payButton;
    private Button _bribeButton;
    private GameObject _kum;
    private GameObject _protection; // вкладка захисту, поки гравець роздивляється її замість вікна

    private static EventPopup _shown;

    public static bool IsWaiting => _shown != null && _shown._protection != null;

    public static void Show()
    {
        var gm = GameManager.Instance;
        if (!gm.Events.State.hasPending) return;

        var pending    = gm.Events.State.pending;
        var definition = EventDefinitions.FindEvent(pending.eventId);
        if (definition == null) { gm.AcceptEvent(); return; } // подію прибрали з гри

        float height = pending.fine <= 0 ? NOTICE_HEIGHT
            : definition.accident ? ACCIDENT_HEIGHT : INSPECTION_HEIGHT;
        bool offerKum = definition.IsInspection && !gm.Shop.State.kum;
        if (offerKum) height += KUM_HEIGHT;
        var panel = UIFactory.Popup("EventPopup", height, out var root);
        if (panel == null) return;
        var popup = root.AddComponent<EventPopup>();
        _shown = popup;

        var text = UIFactory.PopupText(panel);
        text.text = $"<size=130%>{Loc.T("event_" + definition.id)}</size>\n\n" +
                    Description(definition, pending);

        if (pending.fine > 0)
        {
            popup._payButton = UIFactory.Button(panel, () => { if (gm.PayEventFine()) Destroy(root); });
            UIFactory.SetLabel(popup._payButton, Loc.T(definition.accident ? "event_repair" : "event_pay", Loc.Money(pending.fine)));

            string key = definition.accident ? "event_fix" : "event_cancel";
            DiamondButton.Create(panel, Shop.CANCEL_COST, Loc.T(key, Shop.CANCEL_COST), Loc.T(key + "_video"), () =>
            {
                if (!gm.SettleEventForDiamond()) return false;
                Destroy(root);
                return true;
            });
        }

        if (gm.Events.CanOfferBribe)
        {
            popup._bribeButton = UIFactory.Button(panel, () => Bribe(root));
            UIFactory.SetLabel(popup._bribeButton, Loc.T("event_bribe", Loc.Money(gm.Events.BribeCost)) +
                $"\n<size=85%>{Loc.T("event_bribe_risk", GameEvents.BRIBE_REFUSE_CHANCE * 100)}</size>");
        }

        var accept = UIFactory.Button(panel, () => { gm.AcceptEvent(); Destroy(root); });
        UIFactory.SetLabel(accept, pending.fine > 0
            ? Loc.T(RefuseKey(definition), GameEvents.PenaltyHours(pending, definition))
            : Loc.T("event_ok"));
        accept.SetStyle(pending.fine > 0 ? Theme.Quiet : Theme.Earn);

        // Сіру схему захист не врятує, тож там його й не радимо
        if (definition.IsInspection && definition.protection != null && pending.schemes.Count == 0 &&
            !gm.Events.HasProtection(definition.protection, GameManager.Now))
        {
            var protect = UIFactory.Button(panel, popup.OpenProtection);
            protect.SetStyle(Theme.Quiet);
            protect.SetContent(Loc.T("event_protect"), Theme.Icon("protection_" + definition.protection), true);
        }

        if (!offerKum) return;
        var kum = UIFactory.Button(panel, () => ShopScreenUI.Open(ShopScreenUI.HELPERS));
        kum.SetStyle(Theme.Quiet);
        kum.SetContent(Loc.T("event_kum"), ShopScreenUI.Picture("kum"), true);
        popup._kum = kum.gameObject;
    }

    // Перевірка нікуди не дівається: вікно ховається, лише поки видно вкладку захисту
    void OpenProtection()
    {
        _protection = FindFirstObjectByType<MainUI>().ShowProtection();
        GetComponent<Image>().enabled = false;
        foreach (Transform child in transform) child.gameObject.SetActive(false);
    }

    // Будуємо заново: могли купити захист або змінити мову
    public static void Return()
    {
        if (_shown == null) return;
        _shown.gameObject.SetActive(false); // Destroy спрацює лише в кінці кадру
        Destroy(_shown.gameObject);
        Show();
    }

    static string Description(EventDefinition definition, EventsState.Occurrence pending)
    {
        string business = Loc.T(pending.business);
        string text = pending.schemes.Count == 0
            ? Loc.T($"event_{definition.id}_text", business)
            : Loc.T("event_caught", business,
                string.Join(", ", pending.schemes.ConvertAll(id => Loc.T("scheme_" + id))));
        return pending.bribeRefused ? $"{text}\n\n{Loc.T("bribe_refused")}" : text;
    }

    static string RefuseKey(EventDefinition definition) =>
        definition.accident ? "event_wait"
        : definition.effect == EventEffect.FreezeCash ? "event_refuse_freeze" : "event_refuse_stop";

    static void Bribe(GameObject root)
    {
        var result = GameManager.Instance.BribeInspector();
        if (result == BribeResult.NotPossible) return;
        Destroy(root);
        if (result == BribeResult.Taken) Toast.Show(Loc.T("bribe_taken"));
        else Show(); // те саме вікно з подвоєним покаранням
    }

    void Update()
    {
        if (!ReferenceEquals(_protection, null))
        {
            if (_protection == null || !_protection.activeInHierarchy) Return();
            return;
        }

        // Гроші можуть з'явитися, поки вікно відкрите
        var events = GameManager.Instance.Events;
        if (_kum != null && GameManager.Instance.Shop.State.kum) _kum.SetActive(false);
        if (_payButton != null)   _payButton.interactable   = events.CanPayFine();
        if (_bribeButton != null) _bribeButton.interactable = events.CanPayBribe();
    }
}
