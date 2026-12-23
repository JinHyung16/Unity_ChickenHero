using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

public static class Art
{
    private static readonly Dictionary<string, Sprite> found = new Dictionary<string, Sprite>();
    private static readonly SpriteAtlas[] atlases = Resources.LoadAll<SpriteAtlas>("Atlas");

    public static Sprite Get(string path)
    {
        if (found.TryGetValue(path, out var sprite)) return sprite;
        string id = path.StartsWith("Art/") ? path.Substring(4) : path;
        foreach (var atlas in atlases)
        {
            sprite = atlas.GetSprite(id);
            if (sprite != null) break;
        }
        if (sprite == null) sprite = Resources.Load<Sprite>("Art/" + id);
        return found[path] = sprite;
    }
}
