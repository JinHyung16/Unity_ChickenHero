using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

public static class SaveFile
{
    private static readonly byte[] Key = Convert.FromBase64String("iMYTfE30ObCVz1Gf/wUw/sxQI/i0uwe5TyIH5rvre94=");

    private static string Folder => Path.Combine(Application.persistentDataPath, "LocalData");
    private static string Main => Path.Combine(Folder, "save.json");
    private static string Backup => Path.Combine(Folder, "save.bak.json");

    public static string Read()
    {
        var json = Trusted(Main);
        if (json != null) return json;
        if (File.Exists(Main))
        {
            Debug.LogWarning("[SaveFile] 서명이 맞지 않아 직전 세이브로 되돌린다");
            File.Copy(Main, Main + ".rejected", true);
        }
        return Trusted(Backup);
    }

    public static void Write(string json)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            if (Trusted(Main) != null)
            {
                File.Copy(Main, Backup, true);
                File.Copy(Main + ".sig", Backup + ".sig", true);
            }
            File.WriteAllText(Main, json);
            File.WriteAllText(Main + ".sig", Sign(json));
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveFile] 저장 실패: {e.Message}");
        }
    }

    private static string Trusted(string path)
    {
        try
        {
            if (!File.Exists(path) || !File.Exists(path + ".sig")) return null;
            var json = File.ReadAllText(path);
            return File.ReadAllText(path + ".sig") == Sign(json) ? json : null;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveFile] 읽기 실패: {e.Message}");
            return null;
        }
    }

    private static string Sign(string json)
    {
        using (var hmac = new HMACSHA256(Key))
            return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(json)));
    }
}
