using System.IO;
using System.Text.RegularExpressions;
using UnityEditor.Android;

public class ReleaseManifest : IPostGenerateGradleAndroidProject
{
    private static readonly string[] permissions =
    {
        "com.google.android.gms.permission.AD_ID",
        "android.permission.ACCESS_ADSERVICES_AD_ID",
        "android.permission.ACCESS_ADSERVICES_ATTRIBUTION",
        "android.permission.ACCESS_ADSERVICES_TOPICS",
        "com.android.vending.BILLING",
    };

    public int callbackOrder => 100;

    public void OnPostGenerateGradleAndroidProject(string unityLibrary)
    {
        string path = Path.Combine(unityLibrary, "../launcher/src/main/AndroidManifest.xml");
        string xml = Regex.Replace(File.ReadAllText(path), "<uses-permission [^>]*tools:node=\"remove\"[^>]*/>\\s*", "");
        if (!Release.Monetized)
        {
            string lines = "";
            foreach (string name in permissions)
                lines += $"<uses-permission xmlns:tools=\"http://schemas.android.com/tools\" android:name=\"{name}\" tools:node=\"remove\" />\n";
            xml = new Regex("(<manifest[^>]*>\\s*)").Replace(xml, "$1" + lines, 1);
        }
        File.WriteAllText(path, xml);
    }
}
