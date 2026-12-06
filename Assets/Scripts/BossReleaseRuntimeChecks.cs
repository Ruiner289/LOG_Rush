#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        bool releaseCheckRunning;
        public void VerifyBossReleaseRuntime(){if(!releaseCheckRunning)StartCoroutine(RunBossReleaseChecks());}
        IEnumerator RunBossReleaseChecks(){
            releaseCheckRunning=true;var checks=new List<string>();string failure=null;
            var routine=BossReleaseChecks(checks);
            while(true){bool more;try{more=routine.MoveNext();}catch(Exception e){failure=e.ToString();break;}if(!more)break;yield return routine.Current;}
            var report=new ArenaReport{passed=failure==null,assertions=checks.Count,checks=checks.ToArray(),scope="Unity editor integration fixtures: real encounter transitions, pause input path and live AudioSource continuity. Victory uses a defeated boss fixture; no human full-clear or subjective listening claim. "+failure};
            File.WriteAllText("BossReleaseRuntimeVerification.json",JsonUtility.ToJson(report,true));
            if(bossArena){CancelBossActions();bossEncounter=new BossEncounterFlow();ReturnToBossApproach(BossEncounterFlow.InitialSpawn);rangedDamage=true;}
            releaseCheckRunning=false;
            if(failure==null)Debug.Log("Boss release runtime checks passed: "+checks.Count);else Debug.LogError("Boss release runtime checks failed: "+failure);
        }
        IEnumerator BossReleaseChecks(List<string> checks){
            Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            if(!bossArena)EnterBossArena();
            while(!bossAssetsReady)yield return null;
            paused=true;bossEncounter=new BossEncounterFlow();ReturnToBossApproach(BossEncounterFlow.InitialSpawn);paused=true;
            check(bossEncounter.Stage==BossEncounterStage.Approach,"starts on approach");
            check(!bossEncounter.CanEnter(motor.X,true),"spawn is outside door activation radius");
            motor.X=BossEncounterFlow.DoorX;
            check(bossEncounter.Enter(motor.X,true),"grounded door entry accepted");BeginBossIntroduction();paused=true;
            check(bossEncounter.Stage==BossEncounterStage.Introduction,"entry resets encounter into introduction");
            for(int i=0;i<BossEncounterFlow.IntroTicks;i++)bossEncounter.TickIntroduction(true);
            check(BossCombatRunning,"introduction reaches fighting");
            int tick=battle.Tick;UpdateBossArena();
            check(battle.Tick==tick&&paused,"paused update does not advance combat");
            battle.ReceivePlayerHit(9999,0,true,2,double.NaN,true);hp=battle.HP;sp=battle.SP;mental=battle.PowerGauge;
            check(battle.PlayerDead,"lethal real player hit kills player");UpdateBossEntry();
            check(bossEncounter.Stage==BossEncounterStage.Dead&&!bossAiEnabled,"death stops AI and enters death overlay");
            for(int i=0;i<BossEncounterFlow.DeathPromptTicks;i++)bossEncounter.TickDeath();
            check(bossEncounter.CanRevive&&BossEncounterFlow.RevivalText=="'D'를 누르면 부활합니다","original styled revival prompt becomes eligible");
            check(bossEncounter.Return(),"death permits return");ReturnToBossApproach(bossEncounter.ReturnX);paused=true;
            check(bossEncounter.Stage==BossEncounterStage.Approach&&!battle.PlayerDead&&hp==stats.MaxHP&&sp==battle.EffectiveMaxSP,"revival restores HP/SP on approach");
            check(bossEncounter.Enter(motor.X,true),"returned door location permits re-entry");BeginBossIntroduction();paused=true;
            for(int i=0;i<BossEncounterFlow.IntroTicks;i++)bossEncounter.TickIntroduction(true);
            check(battle.BossTarget.Actor.Model.HP==20000&&battle.BossTarget.Guard==8000,"re-entry restores boss HP20000/guard8000");
            // A defeated fixture verifies the actual victory/return handler, not combat balance.
            battle.BossTarget.Actor.Model.HP=0;battle.BossTarget.Actor.Model.Dead=true;UpdateBossEntry();
            check(bossEncounter.Stage==BossEncounterStage.Cleared&&!bossAiEnabled,"defeated boss enters cleared overlay");
            check(bossEncounter.Return(),"victory permits return");ReturnToBossApproach(bossEncounter.ReturnX);paused=true;
            check(bossEncounter.Stage==BossEncounterStage.Approach,"victory returns to approach");
            bossEncounter.Enter(motor.X,true);BeginBossIntroduction();paused=true;
            for(int i=0;i<BossEncounterFlow.IntroTicks;i++)bossEncounter.TickIntroduction(true);
            check(StartBossSlamPreview(true),"forced three-slam integration preview starts");rangedDamage=false;paused=true;
            int transitions=0;
            for(int i=0;i<400&&(bossSlam.Playing||bossSlamTails.Count>0);i++){
                bool chaining=bossSlam.CanQuickFollowup&&bossSlamPreviewActive&&bossSlamPreviewCasts<3;
                var source=bossSlamAudio;
                if(chaining)check(source!=null&&source.isPlaying,"pillar one-shot audible before chain "+(transitions+1));
                TickBossAi();
                if(chaining){transitions++;check(bossSlam.Frame==BossSlamAttack.ChainWarningStart,"next cast starts at shortened warning");check(ReferenceEquals(source,bossSlamAudio)&&source.isPlaying,"same pillar channel survives cast reset "+transitions);}
                TickBossSlam();TickBossAudio();
                yield return new WaitForSecondsRealtime(1f/60);
            }
            check(transitions==2&&bossSlamPreviewCasts==3,"three casts with exactly two chained transitions");
            check(!bossSlam.Playing&&bossSlamTails.Count==0,"all active and detached pillars complete");
            CancelBossActions();check(bossSlamAudio!=null&&!bossSlamAudio.isPlaying,"full encounter cancellation stops pillar audio");
        }
    }
}
#endif
