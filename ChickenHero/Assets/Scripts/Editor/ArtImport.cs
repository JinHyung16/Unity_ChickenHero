using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

public class ArtImport : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        bool packed = assetPath.StartsWith("Assets/Art/");
        if (!packed && !assetPath.StartsWith("Assets/Resources/Art/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.isReadable = false;
        if (packed) importer.maxTextureSize = MaxSize(Path.GetFileNameWithoutExtension(assetPath), assetPath);
    }

    private static int MaxSize(string id, string path)
    {
        if (id == "fx_bolt") return 1024;
        if (id == "fx_frost" || id == "fx_puddle" || id == "fx_tornado") return 512;
        if (id == "fx_coin" || id == "fx_feather" || id == "fx_shell" || id == "fx_fire" || id == "fx_poison") return 128;
        if (path.Contains("/Battle/") && (id.StartsWith("fx_") || id.EndsWith("egg"))) return 256;
        if (path.Contains("/UI/")) return 256;
        return 512;
    }

    [MenuItem("Tools/Art/Rebuild Atlases")]
    public static void Rebuild()
    {
        Directory.CreateDirectory("Assets/Resources/Atlas");
        foreach (var folder in AssetDatabase.GetSubFolders("Assets/Art"))
        {
            string path = $"Assets/Resources/Atlas/{Path.GetFileName(folder)}.spriteatlas";
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
            if (atlas == null)
            {
                atlas = new SpriteAtlas();
                atlas.Add(new[] { AssetDatabase.LoadAssetAtPath<Object>(folder) });
                AssetDatabase.CreateAsset(atlas, path);
            }
            bool ui = folder.EndsWith("/UI");
            atlas.SetPackingSettings(new SpriteAtlasPackingSettings { enableRotation = false, enableTightPacking = false, padding = 4 });
            atlas.SetTextureSettings(new SpriteAtlasTextureSettings { readable = false, generateMipMaps = false, sRGB = true, filterMode = FilterMode.Bilinear });
            var android = atlas.GetPlatformSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 2048;
            android.format = ui ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
            atlas.SetPlatformSettings(android);
            atlas.SetIncludeInBuild(true);
            EditorUtility.SetDirty(atlas);
        }
        AssetDatabase.SaveAssets();
        SpriteAtlasUtility.PackAllAtlases(BuildTarget.Android);
    }
}
