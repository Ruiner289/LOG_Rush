using System;using System.IO;using System.Linq;using UnityEngine;
namespace LogRush {
 [Serializable] public sealed class OriginalRenderReport{public bool passed,shaderSupported;public string pipeline,colorSpace;public int pixels,visiblePixels,redPixels,magentaPixels,missingShapes,legacyDifferentPixels,flashColorSamples,flashColorFailures,maxFlashColorError;}
 [Serializable] public sealed class FlashColorReference{public FlashColorSample[] samples;}
 [Serializable] public sealed class FlashColorSample{public int x,y;public int[] rgba;}
 [DefaultExecutionOrder(10000)] public sealed class OriginalRenderChecks:MonoBehaviour {
  bool finished;string reportPath;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Install(){var args=Environment.GetCommandLineArgs();if(args.Contains("--render-check")){Application.runInBackground=true;var probe=new GameObject("URP original sprite verification").AddComponent<OriginalRenderChecks>();int n=Array.IndexOf(args,"--report");probe.reportPath=n>=0?args[n+1]:Path.Combine(Application.persistentDataPath,"render-verification.json");}}
  void OnGUI(){if(finished||Event.current.type!=EventType.Repaint||Time.frameCount<8)return;finished=true;try{var lab=FindAnyObjectByType<OriginalLab>();var result=lab.VerifyUniversalRendering();File.WriteAllText(reportPath,JsonUtility.ToJson(result,true));Application.Quit(result.passed?0:1);}catch(Exception e){File.WriteAllText(reportPath,e.ToString());Application.Quit(1);}}
 }
}
