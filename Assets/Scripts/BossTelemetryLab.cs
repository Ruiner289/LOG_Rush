using System;
using System.IO;
using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        BossPlayRecords bossRecords;bool telemetryWarning;double recordClock;
        void TelemetrySafe(Action action){try{action();}catch(Exception e){if(!telemetryWarning){telemetryWarning=true;Debug.LogWarning("Local play records could not be saved: "+e.Message);}}}
        void InitBossRecords(){if(checking||bossRecords!=null)return;recordClock=Time.realtimeSinceStartupAsDouble;TelemetrySafe(()=>{string folder=Path.Combine(Application.persistentDataPath,"PlayRecords",BossDevelopmentTools?"test":"release");bossRecords=new BossPlayRecords(folder,Application.version,BossDevelopmentTools?"test":"release",s=>JsonUtility.ToJson(s,true),s=>JsonUtility.FromJson<BossPlayState>(s),r=>JsonUtility.ToJson(r),r=>JsonUtility.FromJson<BossPlayRecord>(r));InitBossResponses();InitBossAnalytics(folder);});}
        void SnapshotBossRecords(){if(bossRecords==null)return;var b=battle.BossTarget;bossRecords.Snapshot(bossEncounter.Stage.ToString(),battle.HP,b==null?0:b.Actor.Model.HP,b==null?0:b.Guard);}
        void TickBossRecords(){if(bossRecords==null)return;double now=Time.realtimeSinceStartupAsDouble,elapsed=now-recordClock;recordClock=now;TelemetrySafe(()=>{SnapshotBossRecords();var b=battle.BossTarget;SampleBossTacticsFrame(elapsed);bossRecords.Tick(elapsed,paused,!bossAssetsReady,BossCombatRunning,bossEncounter.Stage.ToString(),battle.HP,b==null?0:b.Actor.Model.HP,b==null?0:b.Guard);});TickBossAnalytics();}
        void BeginBossRecord(){if(bossRecords!=null)TelemetrySafe(()=>{bool fresh=bossRecords.State.attempt==null;bossRecords.BeginAttempt();if(fresh)BeginBossTactics();SnapshotBossRecords();});}
        void EndBossRecord(string status,string reason=""){if(bossRecords!=null)TelemetrySafe(()=>{FinishBossResponses(status);EndBossTactics(status);SnapshotBossRecords();bossRecords.EndAttempt(status,reason);PumpBossAnalytics();});}
        void SaveBossRecords(){if(bossRecords!=null)TelemetrySafe(()=>{SnapshotBossRecords();bossRecords.Save();PumpBossAnalytics();});}
        void CloseBossRecords(string reason){if(bossRecords==null)return;TelemetrySafe(()=>{FinishBossResponses(reason);EndBossTactics(battle.PlayerDead?"death":battle.BossTarget!=null&&battle.BossTarget.Dead?"clear":"quit");SnapshotBossRecords();if(BossCombatRunning){if(battle.PlayerDead)bossRecords.EndAttempt("death");else if(battle.BossTarget!=null&&battle.BossTarget.Dead)bossRecords.EndAttempt("clear");}bossRecords.Close(reason);PumpBossAnalytics();});bossRecords=null;}
        BossActionSnapshot CaptureBossActions()=>BossActionRecords.Capture(controller);
        void RecordBossStep(BossActionSnapshot before){if(bossRecords==null||!BossCombatRunning)return;TelemetrySafe(()=>{
            bossRecords.SimulationStep(battle.StepSeconds);
            BossActionRecords.Observe(bossRecords,before,battle);CaptureBossResponseStep(before);
        });}
        void OnApplicationQuit(){CloseBossRecords("normal_exit");}
    }
}

