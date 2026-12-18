using UnityEditor;
using UnityEngine;

// Assets/Art/UI/Shop 의 PNG 를 픽셀아트 UI 스프라이트로 가져오기 (흐림·압축 없음).
// shop_text 는 대사 창 크기에 맞게 늘릴 수 있게 테두리(6px)를 잡아 둔다.
public class ShopArtImport : AssetPostprocessor
{
    const string Dir = "Assets/Art/UI/Shop/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Dir)) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 100;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.spriteBorder = assetPath.EndsWith("shop_text.png") ? new Vector4(6, 6, 6, 6) : Vector4.zero;
    }
}
