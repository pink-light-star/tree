using UnityEditor;
using UnityEngine;

// Assets/Art/UI/Shop, Loading, SkillTree 의 PNG 를 픽셀아트 UI 스프라이트로 가져오기 (흐림·압축 없음).
// shop_text, skill_box 는 크기에 맞게 늘릴 수 있게 테두리(6px)를 잡아 둔다.
public class ShopArtImport : AssetPostprocessor
{
    static readonly string[] Dirs = { "Assets/Art/UI/Shop/", "Assets/Art/UI/Loading/", "Assets/Art/UI/SkillTree/" };

    void OnPreprocessTexture()
    {
        if (!System.Array.Exists(Dirs, d => assetPath.StartsWith(d))) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 100;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.spriteBorder = assetPath.EndsWith("shop_text.png") ? new Vector4(6, 6, 6, 6)
                        : assetPath.EndsWith("skill_box.png") ? new Vector4(5, 5, 5, 5)   // 기술 칸 틀: 창 배경으로도 늘려 씀
                        : Vector4.zero;
    }
}
