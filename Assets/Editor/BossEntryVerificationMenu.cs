using UnityEditor;
using UnityEngine;
namespace LogRush.Editor {
    public static class BossEntryVerificationMenu {
        [MenuItem("LOG Rush/Verify Encounter/Preview Achievement")] static void PreviewAchievement(){Object.FindAnyObjectByType<OriginalLab>()?.PreviewBossAchievement();}
        [MenuItem("LOG Rush/Verify Encounter/Preview Achievement",true)] static bool CanPreviewAchievement()=>EditorApplication.isPlaying;
        [MenuItem("LOG Rush/Verify Encounter/Preview Deferred Groggy")] static void PreviewDeferredGroggy(){Object.FindAnyObjectByType<OriginalLab>()?.PreviewDeferredGroggy();}
        [MenuItem("LOG Rush/Verify Encounter/Preview Rage")] static void PreviewRage(){Object.FindAnyObjectByType<OriginalLab>()?.PreviewBossRage();}
        [MenuItem("LOG Rush/Verify Encounter/Verify Release Runtime")] static void VerifyReleaseRuntime(){Object.FindAnyObjectByType<OriginalLab>()?.VerifyBossReleaseRuntime();}
        [MenuItem("LOG Rush/Verify Encounter/Verify Release Runtime",true)] static bool CanVerifyReleaseRuntime()=>EditorApplication.isPlaying;
        [MenuItem("LOG Rush/Verify Encounter/Preview Slash Pose")] static void PreviewSlashPose(){Object.FindAnyObjectByType<OriginalLab>()?.VerifyBossSlashPose();}
        [MenuItem("LOG Rush/Verify Encounter/Preview Running Pose")] static void PreviewRunningPose(){var lab=Object.FindAnyObjectByType<OriginalLab>();if(lab!=null)lab.VerifyBossRunPose();}
        [MenuItem("LOG Rush/Verify Encounter/Verify Projectile Carryover")]
        static void VerifyProjectileCarryover(){Object.FindAnyObjectByType<OriginalLab>()?.VerifyBossProjectileCarryover();}
        [MenuItem("LOG Rush/Verify Encounter/Verify Projectile Carryover",true)]
        static bool CanVerifyCarryover()=>EditorApplication.isPlaying;
        [MenuItem("LOG Rush/Verify Encounter/Preview Introduction")]
        static void PreviewIntroduction(){Object.FindAnyObjectByType<OriginalLab>()?.VerifyBossIntroduction();}
        [MenuItem("LOG Rush/Verify Encounter/Preview Introduction",true)]
        static bool CanPreview()=>EditorApplication.isPlaying;
        [MenuItem("LOG Rush/Verify Encounter/Defeat Player")]
        static void DefeatPlayer(){Object.FindAnyObjectByType<OriginalLab>()?.VerifyBossEntryDeath();}
        [MenuItem("LOG Rush/Verify Encounter/Defeat Player",true)]
        static bool CanDefeat()=>EditorApplication.isPlaying;
    }
}

