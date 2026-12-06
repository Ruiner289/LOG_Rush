using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using LogRush.Original;

namespace LogRush.Editor {
    [InitializeOnLoad] public static class DemoBuild {
        static DemoBuild(){EditorApplication.delayCall+=CheckRequest;}
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        static void CheckRequest(){string flag=Path.Combine(Root,".build-request");if(!File.Exists(flag))return;if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=CheckRequest;return;}string channel=File.ReadAllText(flag).Trim();File.Delete(flag);try{if(channel=="release-variants")BuildReleaseVariantsWindows();else if(channel=="vampire")BuildVampireWindows();else if(channel=="release")BuildReleaseWindows();else if(channel=="both")BuildSeparatedWindows();else BuildWindows();}catch(Exception e){File.WriteAllText(Path.Combine(Root,"BuildResult.txt"),e.ToString());Debug.LogException(e);}}
        public const string ReleaseVersion="0.1.19";
        [Serializable] sealed class BuildManifest {public string version,channel,builtAtUtc,compression,variant,accessory;public bool development;}
        static void EnsureUniversalPipeline(){
            const string folder="Assets/Settings",path=folder+"/LOG_UniversalPipeline.asset",rendererPath=folder+"/LOG_UniversalRenderer.asset";
            if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets","Settings");
            var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if(renderer==null){renderer=ScriptableObject.CreateInstance<UniversalRendererData>();renderer.name="LOG Universal Renderer";renderer.renderingMode=RenderingMode.Forward;AssetDatabase.CreateAsset(renderer,rendererPath);}
            var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if(pipeline==null){pipeline=UniversalRenderPipelineAsset.Create(renderer);pipeline.name="LOG Universal Pipeline";AssetDatabase.CreateAsset(pipeline,path);}
            pipeline.supportsHDR=false;pipeline.msaaSampleCount=1;pipeline.renderScale=1;pipeline.supportsCameraDepthTexture=false;pipeline.supportsCameraOpaqueTexture=false;
            GraphicsSettings.defaultRenderPipeline=pipeline;
            int current=QualitySettings.GetQualityLevel();for(int i=0;i<QualitySettings.names.Length;i++){QualitySettings.SetQualityLevel(i,false);QualitySettings.renderPipeline=pipeline;}QualitySettings.SetQualityLevel(current,false);
            EditorUtility.SetDirty(pipeline);AssetDatabase.SaveAssets();
        }
        [MenuItem("LOG Rush/Create Demo Scene")] public static void CreateScene(){
            EnsureUniversalPipeline();
            var gradient=AssetImporter.GetAtPath("Assets/Resources/Character/Gradient.png") as TextureImporter;
            if(gradient!=null&&(gradient.npotScale!=TextureImporterNPOTScale.None||gradient.mipmapEnabled||gradient.textureCompression!=TextureImporterCompression.Uncompressed)){
                gradient.npotScale=TextureImporterNPOTScale.None;gradient.maxTextureSize=2048;gradient.mipmapEnabled=false;gradient.textureCompression=TextureImporterCompression.Uncompressed;gradient.filterMode=FilterMode.Point;gradient.SaveAndReimport();
            }
            Directory.CreateDirectory("Assets/Scenes");Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Main Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.gameObject.AddComponent<AudioListener>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.orthographic=true;var urpCamera=camera.gameObject.AddComponent<UniversalAdditionalCameraData>();urpCamera.renderPostProcessing=false;urpCamera.renderShadows=false;
            new GameObject("LOG Rush").AddComponent<OriginalLab>();EditorSceneManager.SaveScene(scene,"Assets/Scenes/Demo.unity");EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Demo.unity",true)};
            PlayerSettings.companyName="LocalPrototype";PlayerSettings.productName="LOG Rush Demo";PlayerSettings.defaultScreenWidth=BossPresentationLayout.WindowWidth;PlayerSettings.defaultScreenHeight=BossPresentationLayout.WindowHeight;PlayerSettings.resizableWindow=true;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.runInBackground=false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            var settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);var input=settings.FindProperty("activeInputHandler");if(input!=null){input.intValue=0;settings.ApplyModifiedPropertiesWithoutUndo();}
            AssetDatabase.SaveAssets();Debug.Log("LOG Rush demo scene created");
        }
        [MenuItem("LOG Rush/Build Windows Test")] public static void BuildWindows(){BuildWindowsChannel(false);}
        [MenuItem("LOG Rush/Build Windows Release")] public static void BuildReleaseWindows(){BuildWindowsChannel(true);}
        [MenuItem("LOG Rush/Build Test and Release")] public static void BuildSeparatedWindows(){BuildWindows();BuildReleaseWindows();}
        [MenuItem("LOG Rush/Build Vampire Tooth Release")] public static void BuildVampireWindows(){BuildWindowsChannel(true,true);}
        [MenuItem("LOG Rush/Build Both Release Variants")] public static void BuildReleaseVariantsWindows(){BuildReleaseWindows();BuildVampireWindows();File.WriteAllText(Path.Combine(Root,"ReleaseVariantsBuildResult.txt"),"Succeeded | Both release variants | "+ReleaseVersion);}
        static void BuildWindowsChannel(bool release,bool vampire=false){
            const string profilePath="Assets/Resources/BossArena/LoadoutProfile.json";
            string originalProfile=File.ReadAllText(profilePath),product=PlayerSettings.productName,version=PlayerSettings.bundleVersion;
            int width=PlayerSettings.defaultScreenWidth,height=PlayerSettings.defaultScreenHeight;bool resizable=PlayerSettings.resizableWindow;
            try {
                File.WriteAllText(profilePath,JsonUtility.ToJson(new BossLoadoutProfile{vampireTooth=vampire}));
                AssetDatabase.ImportAsset(profilePath,ImportAssetOptions.ForceUpdate);
                BuildWindowsChannelCore(release,vampire);
            } finally {
                File.WriteAllText(profilePath,originalProfile);AssetDatabase.ImportAsset(profilePath,ImportAssetOptions.ForceUpdate);
                if(vampire){PlayerSettings.productName=product;PlayerSettings.bundleVersion=version;PlayerSettings.defaultScreenWidth=width;PlayerSettings.defaultScreenHeight=height;PlayerSettings.resizableWindow=resizable;AssetDatabase.SaveAssets();}
            }
        }
        static void BuildWindowsChannelCore(bool release,bool vampire){
            CreateScene();
            string buildVersion=vampire?BossLoadoutProfile.VampireVersion:ReleaseVersion;
            string productName=vampire?"LOG Rush Vampire Tooth":release?"LOG Rush":"LOG Rush Demo";
            PlayerSettings.productName=productName;
            PlayerSettings.bundleVersion=buildVersion;
            PlayerSettings.defaultScreenWidth=release?BossPresentationLayout.WindowWidth:960;
            PlayerSettings.defaultScreenHeight=release?BossPresentationLayout.WindowHeight:576;
            PlayerSettings.resizableWindow=release;
            AssetDatabase.SaveAssets();
            string directory=release?Path.Combine(Root,"..","LOG_Rush_Release","v"+buildVersion):Path.Combine(Root,"..","LOG_Rush_Windows");
            string output=Path.GetFullPath(Path.Combine(directory,productName+".exe"));Directory.CreateDirectory(Path.GetDirectoryName(output));
            // Compress player data losslessly; keep the original texture pixels and animation data.
            // Specify this on every build so editor preferences cannot restore uncompressed output.
            BuildOptions options=(release?BuildOptions.None:BuildOptions.Development)|BuildOptions.CompressWithLz4HC|BuildOptions.DetailedBuildReport;
            BuildReport report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Demo.unity"},locationPathName=output,target=BuildTarget.StandaloneWindows64,options=options});
            string summary=report.summary.result+" | Errors: "+report.summary.totalErrors+" | "+output;
            File.WriteAllText(Path.Combine(Root,vampire?"VampireBuildResult.txt":release?"ReleaseBuildResult.txt":"TestBuildResult.txt"),summary);File.WriteAllText(Path.Combine(Root,"BuildResult.txt"),summary);Debug.Log(summary);
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed: "+summary);
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(output),"build-info.json"),JsonUtility.ToJson(new BuildManifest{version=buildVersion,channel=release?"release":"test",variant=vampire?"vampire-tooth":"standard",accessory=vampire?"acce12":"acce0",development=!release,compression="LZ4HC",builtAtUtc=DateTime.UtcNow.ToString("O")},true));
        }
    }
}
// Character timeline build request
// Native IR and gradient rendering update
// Controller input ordering and short jump update
// Native goblin battle build

// Air strike and guarded counter build
// Manual rounds and native merchant build
// Round maintenance interaction verification
// Authored HUD transforms and source hit visual update
// Native crouch and roll source input build
// Restore physical pose when leaving the animation inspector
// Player launch down getup and trained hit escape build
// Preserve shared action counter across incoming hits and get-up
// Single-frame recovery inspection in the paused training lab
// Hit-confirm cancels and native thrust build v0.11
// Trained rush and source key release build v0.12
// Apply free-rush accessory during equipment changes
// Native dash attack guard and contact recoil build v0.13
// Ground and airborne upper strike build v0.14
// Original Q spin preparation and attack-speed routing v0.15
// Air S dive impact and rw3 spin follow-up build v0.16
// Rush S charge power gauge and native morph ratios v0.17
// Roll body traversal and source hit-feedback channels v0.18
// Base bow and native arrow build v0.19
// Stationary bow inspection target v0.19
// Source shared hit effect coordinates for bow v0.19
// Bow types2..5 source profiles and piercing reactivation v0.20
// Preserve source piercing hit clip rotation reset and restoration v0.20
// Original E charge boost state resource combat and effect integration v0.21
// Share recovery freeze state with boost charging v0.21
// Native magic1 ground air landing projectile and impact integration v0.22
// Direct G air-magic inspection fixture v0.22
// Configure URP after package import completes v0.23
// Original Flash magic gradient and alpha sampling regression v0.24
// v0.25 native magic2 beam and119-frame action
// v0.25 preserve behind-player magic2 effect depth
// v0.25 shared source-probe routine verified
// v0.26 native magic3 character150 and five independent pillars
// v0.26 direct Alpha4 magic3 trial preparation
// v0.27 native clipDepth stencil masks and GPU regression
// v0.28 source boost bitmap accumulation and source-param glow
// v0.28 rebuild after refreshed editor runtime layout
// v0.28 final alpha decay and27 visual checks
// v0.29 native S W Q force-link audit and cancel echo capture
// v0.29 include original R key-up action release
// KOG empty boss arena build v0.30
// Red knight source idle preview v0.31
// Pre-elder wide arena and red knight attack previews v0.32
// v0.32 final preview inspection controls
// Reduce oversized arena background v0.33
// KOG/GOG red knight80 percent and ranged attack v0.34
// Boss body armor and native boss gauge UI v0.35
// v0.36 boss laser source bounds and original warning
// v0.37 original boss pillar collision
// v0.38 voluntary backstep and movable boss body
// v0.39 source sound events and direct backstep landing

// v0.39.1 A2 red windup uses A3 windup clip





// Approach practice layout and controls update
// Native LOG achievement toast build update
