using UnityEngine;
using System;
using System.Linq;
using Object = UnityEngine.Object;
namespace LogRush {
    public static class DemoBootstrap {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() {
            if(Environment.GetCommandLineArgs().Contains("--smoke")){if(Object.FindAnyObjectByType<RushGame>()==null)new GameObject("LOG Rush").AddComponent<RushGame>();return;}
            foreach(var demo in Object.FindObjectsByType<RushGame>())demo.enabled=false;
            if(Object.FindAnyObjectByType<OriginalLab>()==null)new GameObject("Original Fidelity Lab").AddComponent<OriginalLab>();
        }
    }
}
