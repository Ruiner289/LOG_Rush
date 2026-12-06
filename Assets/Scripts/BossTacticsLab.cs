using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        BossTacticsRecords bossTactics;
        void InitBossTactics(){bossTactics=new BossTacticsRecords(r=>TelemetrySafe(()=>bossRecords?.Analysis(r.id,r.kind,r.status,JsonUtility.ToJson(r))));}
        void BeginBossTactics(){var a=bossRecords?.State.attempt;if(a!=null)bossTactics?.Begin(a.id,a.sessionId,a.attemptNumber);}
        void ObserveBossTacticsStep(){if(bossTactics==null||battle.BossTarget==null||!BossCombatRunning)return;var b=battle.BossTarget;
            TelemetrySafe(()=>bossTactics.Step(new BossTacticsState{rage=b.RageActive&&!b.Dead&&!battle.PlayerDead,groggy=b.Groggy&&!b.Dead&&!battle.PlayerDead,pending=b.GroggyPending,dead=battle.PlayerDead,bossDead=b.Dead,slamPlaying=bossSlam.Playing,backstepPlaying=bossBackstep.Playing,damageEnabled=rangedDamage,phase=BossPhaseRules.FromHealth(b.Actor.Model.HP,b.Actor.Model.MaxHP),hp=battle.HP,sp=battle.SP,bossHP=b.Actor.Model.HP,bossX=b.X,distance=System.Math.Abs(motor.X-b.X),naturalGuardLoss=b.RageNaturalGuardLoss,attackGuardLoss=b.RageHitGuardLoss,groggyDamage=b.GroggyDamageTaken},bossResponseStepSeconds));
        }
        void SampleBossTacticsFrame(double seconds){bossTactics?.Frame(seconds*1000,!paused&&bossAssetsReady&&BossCombatRunning&&Application.isFocused);}
        void EndBossTactics(string status){bossTactics?.End(status);}
    }
}

