using TMPro;
using UnityEngine;

// Екран "Forbes": рейтинг з'явиться пізніше (GDD 8: v1.1)
public class ForbesScreenUI : MonoBehaviour
{
    void Awake()
    {
        var text = UIFactory.Text(UIFactory.Row(UIFactory.ScrollList(transform), 200), 32);
        text.alignment = TextAlignmentOptions.Center;
        text.text      = Loc.T("forbes_soon");
    }
}
