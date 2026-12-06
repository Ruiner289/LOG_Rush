using UnityEditor;
using UnityEngine;
namespace LogRush.Editor {
    public sealed class BossArenaTextureImport : AssetPostprocessor {
        static void OnPostprocessAllAssets(string[] imported,string[] deleted,string[] moved,string[] movedFrom){
            if(!EditorApplication.isPlaying)return;
            foreach(var paths in new[]{imported,deleted,moved,movedFrom})foreach(var path in paths)
                if(path.StartsWith("Assets/Resources/BossArena/Attacks/")||path.StartsWith("Assets/Resources/BossArena/RushSlash/")||path=="Assets/Resources/BossArena/CastLayout.json"||path=="Assets/Resources/BossArena/PhaseCastLayout.json"){BossAttackPreview.NotifyAssetsReimported();return;}
        }
        void OnPreprocessTexture(){if(!assetPath.StartsWith("Assets/Resources/BossArena/"))return;var t=(TextureImporter)assetImporter;t.textureType=TextureImporterType.Default;t.npotScale=TextureImporterNPOTScale.None;t.mipmapEnabled=false;t.maxTextureSize=2048;t.textureCompression=TextureImporterCompression.Uncompressed;t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;t.alphaIsTransparency=true;}
    }
}
