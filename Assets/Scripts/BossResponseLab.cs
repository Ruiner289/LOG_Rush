using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace LogRush {
    public sealed partial class OriginalLab {
        BossResponseRecords bossResponses;int bossResponseSlamChain;double bossResponseBossHP,bossResponseStepSeconds;string bossResponseState,bossResponsePulse;
        void InitBossResponses(){InitBossTactics();bossResponses=new BossResponseRecords(r=>TelemetrySafe(()=>{if(responseSmoke){responseSmokeCompleted++;r.endReason+="_fixture";}bossTactics?.CompleteResponse(r);bossRecords?.Response(r.id,r.outcome,JsonUtility.ToJson(r));}));battle.BossResponseContact=(id,damage,sp,accepted,guarded,failed)=>TelemetrySafe(()=>{bossResponses.Contact(id,damage,sp,accepted,guarded,failed);bossTactics?.Contact(id,damage,sp,accepted,guarded,failed,battle.HP,battle.SP,bossResponseState??CaptureBossResponseState(),bossResponses.Count>1,battle.BossTarget!=null&&battle.BossTarget.RageActive);});bossResponseBossHP=battle.BossTarget?.Actor.Model.HP??0;}
        string CaptureBossResponseState(){
            var c=battle.Player;var m=c.Motor;if(c.Recovery.Active)return "hit_recovery";var parts=new List<string>();
            if(m.Frame==40||c.DashGuardReady)parts.Add("guard");if(m.Frame==30&&!m.CrouchJumpAllowed)parts.Add("roll");if(m.Airborne)parts.Add("airborne");
            if(direction<0)parts.Add("move_left");else if(direction>0)parts.Add("move_right");if(c.Attack.Active)parts.Add(BossActionRecords.AttackName(c.Attack));
            if(c.Bow.Active)parts.Add("bow");if(c.Magic.Active)parts.Add("magic1");if(c.Magic2.Active)parts.Add("magic2");if(c.Magic3.Active)parts.Add("magic3");if(c.Boost.Active)parts.Add("rage");return parts.Count==0?"idle":string.Join("|",parts);
        }
        string StartBossResponse(string skill,int phase,int chain,double sourceFacing=0){
            if(bossResponses==null||bossRecords?.State.attempt==null||!BossCombatRunning)return null;string id=null;if(battle.BossTarget!=null&&battle.BossTarget.RageActive)skill+="_rage";
            TelemetrySafe(()=>{var a=bossRecords.State.attempt;id=bossResponses.Start(skill,phase,chain,CaptureBossResponseState(),battle.HP,battle.SP,Math.Abs(motor.X-BossPositionX),rangedDamage,a.id,a.sessionId,a.attemptNumber,(int)motor.Facing,(motor.X-BossPositionX)*(sourceFacing==0?bossAttackFacing:sourceFacing)>0);bossTactics?.StartCast(id,skill,phase,chain,skill.StartsWith("slam_pillars")&&battle.BossTarget.RageActive?bossBrain.RageSlamRemaining+chain:-1,battle.BossTarget.RageActive,rangedDamage,BossPositionX,battle.HP,battle.SP,Math.Abs(motor.X-BossPositionX));});return id;
        }
        string BossResponseAudioCast(){switch(bossAudioAttack){case 0:return bossMelee?.TelemetryCast;case 1:return bossLaser?.TelemetryCast;case 2:return bossPillar?.TelemetryCast;case 3:return bossRanged?.TelemetryCast;case 6:return bossSlam.TelemetryCast;case 7:return bossRushSlash?.TelemetryCast;default:return null;}}
        void MarkBossResponseWarning(string id){if(bossResponses!=null)TelemetrySafe(()=>bossResponses.Warning(id,CaptureBossResponseState()));}
        void CaptureBossResponseStep(BossActionSnapshot before){bossResponseState=CaptureBossResponseState();var pulses=new List<string>();if(before.serial!=controller.Attack.Serial)pulses.Add("attack_start");foreach(var e in battle.Events)if(e.Kind=="bow-fire"||e.Kind=="roll"||e.Kind=="escape")pulses.Add(e.Kind);bossResponsePulse=string.Join("|",pulses);}
        void RecordBossResponseFrame(){if(bossResponses==null)return;TelemetrySafe(()=>{
            var live=new HashSet<string>();Action<string> add=id=>{if(id!=null)live.Add(id);};
            if(bossMelee!=null&&bossMelee.Playing)add(bossMelee.TelemetryCast);if(bossLaser!=null&&bossLaser.Playing)add(bossLaser.TelemetryCast);if(bossPillar!=null&&bossPillar.Playing)add(bossPillar.TelemetryCast);
            if(bossRanged!=null){if(bossRanged.Casting)add(bossRanged.TelemetryCast);foreach(var s in bossRanged.Shots)add(s.TelemetryCast);}
            if(bossUltimate.Playing)add(bossUltimate.TelemetryCast);if(bossUltimateShots!=null)foreach(var s in bossUltimateShots.Shots)add(s.TelemetryCast);
            if(bossSlam.Playing)add(bossSlam.TelemetryCast);foreach(var tail in bossSlamTails)if(tail.Attack.Playing)add(tail.Attack.TelemetryCast);
            if(bossRushSlash!=null&&bossRushSlash.Playing)add(bossRushSlash.TelemetryCast);if(bossBackstep.Playing)add(bossBackstep.TelemetryCast);
            double now=battle.BossTarget?.Actor.Model.HP??0;bossResponses.Step(bossResponseState??CaptureBossResponseState(),bossResponsePulse,live,Math.Max(0,bossResponseBossHP-now),battle.PlayerDead?"player_death":battle.BossTarget!=null&&battle.BossTarget.Dead?"boss_clear":"window_closed",bossResponseStepSeconds);bossResponseBossHP=now;
        });}
        void FinishBossResponses(string reason){if(bossResponses!=null)bossResponses.FinishAll(reason);}
    }
}


