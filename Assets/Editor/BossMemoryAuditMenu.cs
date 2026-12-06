using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace LogRush.Editor {
    [InitializeOnLoad] public static class BossMemoryAuditMenu {
        static double next;
        static BossMemoryAuditMenu(){EditorApplication.update+=Poll;}
        [MenuItem("LOG Rush/Verify Memory Lifecycle")] public static void Request(){File.WriteAllText(Path.Combine(Application.dataPath,"../.memory-check-request"),"run");}
        static void Poll(){
            if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+1;
            string request=Path.Combine(Application.dataPath,"../.memory-check-request");if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            if(!EditorApplication.isPlaying){if(!EditorApplication.isPlayingOrWillChangePlaymode){SessionState.SetBool("LogRush.MemoryAudit.AutoPlay",true);EditorApplication.EnterPlaymode();}return;}
            var lab=UnityEngine.Object.FindAnyObjectByType<OriginalLab>();if(lab==null)return;
            File.Delete(request);bool stop=SessionState.GetBool("LogRush.MemoryAudit.AutoPlay",false);SessionState.SetBool("LogRush.MemoryAudit.AutoPlay",false);lab.VerifyMemoryRuntime(stop);
        }
    }
}
