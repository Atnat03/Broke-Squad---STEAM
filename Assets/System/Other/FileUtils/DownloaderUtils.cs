using System.IO;
using UnityEngine;

public class DownloaderUtils
{
    public static void SaveSpriteAsPNG(Sprite sprite, string fileName)
    {
        if (sprite == null)
            return;

        Texture2D texture = sprite.texture;

        Rect rect = sprite.rect;

        Texture2D croppedTexture = new Texture2D(
            (int)rect.width,
            (int)rect.height,
            TextureFormat.RGBA32,
            false
        );

        Color[] pixels = texture.GetPixels(
            (int)rect.x,
            (int)rect.y,
            (int)rect.width,
            (int)rect.height
        );

        croppedTexture.SetPixels(pixels);
        croppedTexture.Apply();

        byte[] pngBytes = croppedTexture.EncodeToPNG();

        string path = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Desktop),
            fileName + ".png");

        File.WriteAllBytes(path, pngBytes);

        Object.Destroy(croppedTexture);

        Debug.Log("Image sauvegardée : " + path);
    }
}