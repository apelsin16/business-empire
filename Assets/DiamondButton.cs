using System;
using UnityEngine;

// Кнопка, що витрачає діаманти. Коли їх бракує лише на одне відео, пропонує подивитися його тут-таки
[RequireComponent(typeof(GameButton))]
public class DiamondButton : MonoBehaviour
{
    private GameButton _button;
    private int _cost;
    private string _payLabel;
    private string _videoLabel;
    private Func<bool> _spend;

    // payLabel закінчується ціною, після неї стане діамант. spend повертає false, якщо не вдалося
    public static DiamondButton Create(Transform parent, int cost, string payLabel, string videoLabel, Func<bool> spend)
    {
        DiamondButton created = null;
        var button = UIFactory.Button(parent, () => created.Press());
        created = button.gameObject.AddComponent<DiamondButton>();
        created._button     = button;
        created._cost       = cost;
        created._payLabel   = payLabel;
        created._videoLabel = videoLabel;
        created._spend      = spend;
        created.Refresh();
        return created;
    }

    public GameButton Button => _button;

    static GameManager Game => GameManager.Instance;

    bool CanPay        => Game.diamonds >= _cost;
    bool VideoIsEnough => Game.diamonds + Shop.VIDEO_REWARD >= _cost && Game.Shop.VideosLeft > 0;

    void Start()     => Game.OnDiamondsChanged += Refresh;
    void OnDestroy() { if (Game != null) Game.OnDiamondsChanged -= Refresh; }

    void Refresh()
    {
        bool video = !CanPay && VideoIsEnough;
        if (video) _button.SetContent(_videoLabel, Theme.Icon("play"), true);
        else       _button.SetContent(_payLabel, Theme.Icon("diamond"), false);
        _button.interactable = CanPay || video;
    }

    void Press()
    {
        if (CanPay) _spend();
        else if (VideoIsEnough)
            Payments.ShowVideo(() =>
            {
                Game.RewardVideo();
                _spend();
            });
    }
}
