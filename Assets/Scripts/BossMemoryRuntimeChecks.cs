#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;
namespace LogRush {
    [Serializable] public sealed class NativeMemorySample {
        public int cycle,atlasMeshes,atlasMaterials,rageTextures,rageMaterials,rageMeshes;
        public long managedBytes,totalUnityBytes;
    }
    [Serializable] public sealed class NativeMemoryReport {
        public bool passed;public int cycles;public string failure,scope;
        public List<NativeMemorySample> samples=new List<NativeMemorySample>();
    }
    public sealed partial class OriginalLab {
        bool memoryAuditRunning;
        public void VerifyMemoryRuntime(bool stopPlay=false){if(!memoryAuditRunning)StartCoroutine(RunMemoryAudit(stopPlay));}
        IEnumerator RunMemoryAudit(bool stopPlay){
            memoryAuditRunning=true;var report=new NativeMemoryReport{scope="Editor native-object lifecycle probe: actual four boss renderer owners and five rage render targets, 30 cleanup cycles. Does not certify full-battle GPU residency or total process memory."};
            var run=MemoryAuditCycles(report);
            while(true){bool next;try{next=run.MoveNext();}catch(Exception e){report.failure=e.ToString();break;}if(!next)break;yield return run.Current;}
            (run as IDisposable)?.Dispose();report.passed=report.failure==null;memoryAuditRunning=false;
            File.WriteAllText("MemoryRuntimeVerification.json",JsonUtility.ToJson(report,true));
            if(report.passed)Debug.Log("MEMORY_AUDIT passed cycles="+report.cycles);else Debug.LogError("MEMORY_AUDIT "+report.failure);
            if(stopPlay)UnityEditor.EditorApplication.isPlaying=false;
        }
        NativeMemorySample MemorySample(int cycle){
            var atlas=Resources.Load<Shader>("BossArena/ContinuousAtlas");
            var rage=new[]{Resources.Load<Shader>("Character/BoostTrailStep"),Resources.Load<Shader>("Character/BoostGlowBlur"),Resources.Load<Shader>("Character/BoostComposite")};
            var materials=Resources.FindObjectsOfTypeAll<Material>();var meshes=Resources.FindObjectsOfTypeAll<Mesh>();
            return new NativeMemorySample{cycle=cycle,atlasMeshes=meshes.Count(m=>m.name=="Continuous boss atlas canvas"),atlasMaterials=materials.Count(m=>m.shader==atlas),rageTextures=Resources.FindObjectsOfTypeAll<RenderTexture>().Count(t=>t.name=="Boss rage surface"),rageMaterials=materials.Count(m=>rage.Contains(m.shader)),rageMeshes=meshes.Count(m=>m.name=="Boss rage quad"),managedBytes=GC.GetTotalMemory(false),totalUnityBytes=Profiler.GetTotalAllocatedMemoryLong()};
        }
        IEnumerator MemoryAuditCycles(NativeMemoryReport report){
            if(!bossArena)EnterBossArena();
            int waits=0;while(!bossAssetsReady){if(++waits>1800)throw new InvalidOperationException("Boss warmup timed out");yield return null;}
            if(bossEncounter.Stage!=LogRush.Original.BossEncounterStage.Approach)throw new InvalidOperationException("Run memory audit on the approach map before entering combat");
            bool wasPaused=paused,ready=bossAssetsReady;paused=true;
            var oldPreview=bossPreview;var oldSlam=bossSlamView;var oldRun=bossRunView;var oldRush=bossRushView;
            GC.Collect();yield return null;var baseline=MemorySample(0);report.samples.Add(baseline);
            try {
                for(int cycle=1;cycle<=30;cycle++){
                    bossPreview=new BossAttackPreview();bossSlamView=new BossAttackPreview("BossArena/Slam/Catalog",false);
                    bossRunView=new BossAttackPreview("BossArena/RushSlash/Run/Catalog",false);bossRushView=new BossAttackPreview("BossArena/RushSlash/Slash/Catalog",false);
                    bossRagePose=BossRageRT(24);bossRageTrail=BossRageRT(0);bossRageSpare=BossRageRT(0);bossRageBlurA=BossRageRT(0);bossRageBlurB=BossRageRT(0);
                    bossRageStep=new Material(Resources.Load<Shader>("Character/BoostTrailStep"));bossRageBlur=new Material(Resources.Load<Shader>("Character/BoostGlowBlur"));bossRageComposite=new Material(Resources.Load<Shader>("Character/BoostComposite"));bossRageQuad=new Mesh{name="Boss rage quad"};
                    // This is the same owner cleanup used by arena exit and OnDestroy.
                    var again=bossPreview;ReleaseBossAssets();again.Dispose();yield return null;
                    var sample=MemorySample(cycle);report.samples.Add(sample);report.cycles=cycle;
                    if(sample.atlasMeshes!=baseline.atlasMeshes||sample.atlasMaterials!=baseline.atlasMaterials||sample.rageTextures!=baseline.rageTextures||sample.rageMaterials!=baseline.rageMaterials||sample.rageMeshes!=baseline.rageMeshes)throw new InvalidOperationException("Native objects retained after cleanup cycle "+cycle);
                }
            } finally {
                ReleaseBossAssets();bossPreview=oldPreview;bossSlamView=oldSlam;bossRunView=oldRun;bossRushView=oldRush;bossAssetsReady=ready;paused=wasPaused;
            }
        }
    }
}
#endif
