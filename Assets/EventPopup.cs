using UnityEngine;
using UnityEngine.UI;

// Вікно події: заплатити штраф чи прийняти наслідок; для решти подій — просто повідомлення
public class EventPopup : MonoBehaviour
{
    private Button _payButton;

    public static void Show()
    {
        var gm = GameManager.Instance;
        if (!gm.Events.State.hasPending) return;

        var pending    = gm.Events.State.pending;
        var definition = EventDefinitions.FindEvent(pending.eventId);
        if (definition == null) { gm.AcceptEvent(); return; } // подію прибрали з гри

        var panel = UIFactory.Popup("EventPopup", definition.positive || pending.fine <= 0 ? 560 : 760, out var root);
        if (panel == null) return;
        var popup = root.AddComponent<EventPopup>();

        var text = UIFactory.PopupText(panel);
        text.text = $"<size=130%>{Loc.T("event_" + definition.id)}</size>\n\n" +
                    Loc.T($"event_{definition.id}_text", Loc.T(pending.business));

        if (pending.fine > 0)
        {
            popup._payButton = UIFactory.Button(panel, () => { if (gm.PayEventFine()) Destroy(root); });
            UIFactory.SetLabel(popup._payButton, Loc.T("event_pay", Loc.Money(pending.fine)));
        }

        var accept = UIFactory.Button(panel, () => { gm.AcceptEvent(); Destroy(root); });
        UIFactory.SetLabel(accept, pending.fine > 0
            ? Loc.T($"event_{definition.id}_refuse", definition.hours)
            : Loc.T("event_ok"));
        accept.SetStyle(pending.fine > 0 ? Theme.Quiet : Theme.Earn);
    }

    void Update()
    {
        // Гроші можуть з'явитися, поки вікно відкрите
        if (_payButton != null) _payButton.interactable = GameManager.Instance.Events.CanPayFine();
    }
}
