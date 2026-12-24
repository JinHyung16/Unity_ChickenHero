using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor.Android;

public class ReleaseManifest : IPostGenerateGradleAndroidProject
{
    private static readonly string[] adPermissions =
    {
        "com.google.android.gms.permission.AD_ID",
        "android.permission.ACCESS_ADSERVICES_AD_ID",
        "android.permission.ACCESS_ADSERVICES_ATTRIBUTION",
        "android.permission.ACCESS_ADSERVICES_TOPICS",
    };

    public int callbackOrder => 100;

    public void OnPostGenerateGradleAndroidProject(string unityLibrary)
    {
        string path = Path.Combine(unityLibrary, "../launcher/src/main/AndroidManifest.xml");
        string xml = Regex.Replace(File.ReadAllText(path), "<uses-permission [^>]*tools:node=\"remove\"[^>]*/>\\s*", "");
        var removed = new List<string>();
        if (!Release.Monetized) removed.AddRange(adPermissions);
        if (!Release.Selling) removed.Add("com.android.vending.BILLING");
        string lines = "";
        foreach (string name in removed)
            lines += $"<uses-permission xmlns:tools=\"http://schemas.android.com/tools\" android:name=\"{name}\" tools:node=\"remove\" />\n";
        xml = new Regex("(<manifest[^>]*>\\s*)").Replace(xml, "$1" + lines, 1);
        File.WriteAllText(path, xml);
    }
}
