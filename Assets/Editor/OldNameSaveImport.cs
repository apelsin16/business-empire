using System.Runtime.InteropServices;
using System.Text;
using UnityEditor;
using UnityEngine;

// Unity зберігає прогрес у реєстрі Windows під назвою гри, тому після перейменування
// він "зникає". Один раз переносимо збереження, зроблене під старою назвою.
[InitializeOnLoad]
public static class OldNameSaveImport
{
    private const string OLD_KEY  = @"Software\Unity\UnityEditor\DefaultCompany\BisnessEmpire";
    private const string OLD_NAME = "BisnessEmpire";
    private const string KEY_SAVE = "save_v1"; // як у SaveSystem

    private const uint RRF_RT_REG_BINARY = 0x8;
    private static readonly System.IntPtr HKEY_CURRENT_USER = new System.IntPtr(unchecked((int)0x80000001));

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    private static extern int RegGetValueW(System.IntPtr root, string key, string name,
        uint flags, System.IntPtr type, byte[] data, ref uint size);

    static OldNameSaveImport()
    {
        EditorApplication.delayCall += Import;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) Import();
        };
    }

    static void Import()
    {
        if (Application.platform != RuntimePlatform.WindowsEditor || EditorApplication.isPlaying) return;
        if (PlayerSettings.productName == OLD_NAME || PlayerPrefs.HasKey(KEY_SAVE)) return;

        string save = ReadOldSave();
        if (string.IsNullOrEmpty(save)) return;
        PlayerPrefs.SetString(KEY_SAVE, save);
        PlayerPrefs.Save();
        Debug.Log("Прогрес перенесено зі старої назви гри.");
    }

    static string ReadOldSave()
    {
        string name = $"{KEY_SAVE}_h{Hash(KEY_SAVE)}";
        uint size = 0;
        if (RegGetValueW(HKEY_CURRENT_USER, OLD_KEY, name, RRF_RT_REG_BINARY,
                System.IntPtr.Zero, null, ref size) != 0) return null;
        var data = new byte[size];
        if (RegGetValueW(HKEY_CURRENT_USER, OLD_KEY, name, RRF_RT_REG_BINARY,
                System.IntPtr.Zero, data, ref size) != 0) return null;
        return Encoding.UTF8.GetString(data, 0, (int)size).TrimEnd('\0');
    }

    // Unity додає до назви ключа в реєстрі цей хеш (djb2 з xor)
    static uint Hash(string key)
    {
        uint hash = 5381;
        foreach (char c in key) hash = unchecked(hash * 33) ^ c;
        return hash;
    }
}
