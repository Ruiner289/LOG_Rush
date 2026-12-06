using UnityEngine;

namespace LogRush {
    public sealed partial class OriginalLab {
        static bool BossDevelopmentTools {
            get {
#if UNITY_EDITOR
                return true;
#else
                return Debug.isDebugBuild;
#endif
            }
        }

        void Start(){
            if(!Application.isEditor&&Debug.isDebugBuild&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--boss-response-smoke")>=0){StartCoroutine(RunBossResponseSmoke());return;}
            if(checking||!enabled||BossDevelopmentTools)return;
            EnterBossArena();
        }
    }
}
