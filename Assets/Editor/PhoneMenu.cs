using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Збирає гру й одразу запускає її на під'єднаному кабелем телефоні
public static class PhoneMenu
{
    private const string ITEM  = "Бізнес по-українськи/Запустити на Android-телефоні";
    private const string TITLE = "Гра на телефоні";
    private const string APK   = "Builds/BiznesPoUkrainsky.apk"; // тека не потрапляє в git

    [MenuItem(ITEM)]
    static void Run()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
        {
            Show("В Unity ще немає модуля для Android. Додайте його в Unity Hub: Installs, коліщатко біля " +
                 $"версії {Application.unityVersion}, Add modules, Android Build Support з обома пунктами всередині.");
            return;
        }

        // Після перемикання Unity перезавантажує скрипти, тож збирати можна лише наступним натисканням
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            if (!EditorUtility.DisplayDialog(TITLE,
                    "Спершу Unity треба один раз підготувати проєкт до Android. Це може тривати кілька хвилин.",
                    "Підготувати", "Скасувати")) return;
            Show(EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android)
                ? "Готово. Дочекайтеся, поки Unity закінчить завантаження, і виберіть цей пункт меню ще раз."
                : "Не вдалося перемкнути проєкт на Android. Причина у вікні Console.");
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(APK));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes           = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
            locationPathName = APK,
            targetGroup      = BuildTargetGroup.Android,
            target           = BuildTarget.Android,
            options          = BuildOptions.AutoRunPlayer
        });
        Show(report.summary.result == BuildResult.Succeeded
            ? "Гру зібрано. Якщо вона не відкрилася на телефоні сама, перевірте кабель і дозвіл на налагодження через USB."
            : "Не вийшло. Причина в червоних рядках вікна Console. Зробіть його знімок і надішліть мені.");
    }

    [MenuItem(ITEM, true)]
    static bool CanRun() => !Application.isPlaying;

    static void Show(string message) => EditorUtility.DisplayDialog(TITLE, message, "OK");
}
