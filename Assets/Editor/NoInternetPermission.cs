#if UNITY_ANDROID
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor.Android;

// Гра не користується інтернетом, а Unity додає дозвіл на нього сама. Без дозволу гра не може
// нічого передати, і саме це обіцяє політика конфіденційності (docs/privacy.html).
// Коли з'явиться справжня реклама, цей файл треба прибрати, а політику й анкету
// «Безпека даних» у Play Console оновити
public class NoInternetPermission : IPostGenerateGradleAndroidProject
{
    private const string PERMISSION = "android.permission.INTERNET";

    public int callbackOrder => 1000; // після всіх, хто ще може змінити маніфест

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
        string xml  = File.ReadAllText(file);

        // remove діє й на дозволи, що прийдуть із бібліотек
        xml = Regex.Replace(xml, $@"\s*<uses-permission[^>]*""{Regex.Escape(PERMISSION)}""[^>]*/>", "");
        if (!xml.Contains("xmlns:tools="))
            xml = xml.Replace("<manifest", "<manifest xmlns:tools=\"http://schemas.android.com/tools\"");
        xml = xml.Replace("</manifest>",
            $"  <uses-permission android:name=\"{PERMISSION}\" tools:node=\"remove\" />\n</manifest>");
        File.WriteAllText(file, xml);
    }
}
#endif
