using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Збирає гру для Android: файлом, який переносять на телефон, або одразу на під'єднаний телефон
public static class PhoneMenu
{
    private const string FILE_ITEM = "Бізнес по-українськи/Зібрати файл гри для Android";
    private const string RUN_ITEM  = "Бізнес по-українськи/Запустити на Android-телефоні";
    private const string TITLE     = "Гра на телефоні";
    private const string APK       = "Builds/BiznesPoUkrainsky.apk"; // тека не потрапляє в git

    [MenuItem(FILE_ITEM)]
    static void MakeFile()
    {
        if (!Build(BuildOptions.None)) return;
        EditorUtility.RevealInFinder(APK);
        Show("Готово. У вікні, що відкрилося, виділено файл гри: скопіюйте його на телефон і відкрийте там.");
    }

    // Потрібні кабель, налагодження через USB і драйвер телефона
    [MenuItem(RUN_ITEM)]
    static void Run()
    {
        if (Build(BuildOptions.AutoRunPlayer))
            Show("Гру зібрано, вона має відкритися на телефоні.");
    }

    [MenuItem(FILE_ITEM, true)] static bool CanMakeFile() => !Application.isPlaying;
    [MenuItem(RUN_ITEM, true)]  static bool CanRun()      => !Application.isPlaying;

    static bool Build(BuildOptions options)
    {
        if (!IsReady()) return false;

        ProjectConfigData.GenerateBuildLayout = false; // без вікна Addressables Report після збірки
        Directory.CreateDirectory(Path.GetDirectoryName(APK));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes           = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
            locationPathName = APK,
            targetGroup      = BuildTargetGroup.Android,
            target           = BuildTarget.Android,
            options          = options
        });
        if (report.summary.result == BuildResult.Succeeded) return true;
        Show("Не вийшло. Причина в червоних рядках вікна Console. Зробіть його знімок і надішліть мені.");
        return false;
    }

    static bool IsReady()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
        {
            Show("В Unity ще немає модуля для Android. Додайте його в Unity Hub: Installs, коліщатко біля " +
                 $"версії {Application.unityVersion}, Add modules, Android Build Support з обома пунктами всередині. " +
                 "Потім перезапустіть Unity.");
            return false;
        }
        if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android) return true;

        // Після перемикання Unity перезавантажує скрипти, тож збирати можна лише наступним натисканням
        if (EditorUtility.DisplayDialog(TITLE,
                "Спершу Unity треба один раз підготувати проєкт до Android. Це може тривати кілька хвилин.",
                "Підготувати", "Скасувати"))
            Show(EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android)
                ? "Готово. Дочекайтеся, поки Unity закінчить завантаження, і виберіть цей пункт меню ще раз."
                : "Не вдалося перемкнути проєкт на Android. Причина у вікні Console.");
        return false;
    }

    static void Show(string message) => EditorUtility.DisplayDialog(TITLE, message, "OK");
}
