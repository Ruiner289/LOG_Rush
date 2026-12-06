using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        readonly BossMergedMoves bossMoves=new BossMergedMoves();
        BossAbilityStock bossAbilities=new BossAbilityStock();
        BossMeleeAttack bossMelee;BossBrain bossBrain=new BossBrain();bool bossAiEnabled,bossWalking;int bossWalkTick;
#if UNITY_EDITOR
        bool bossTraceBusy,bossTraceBlocked;
#endif
        void InitBossCombat(){bossRageBurstClip=Resources.Load<AudioClip>("CombatAudio/boost");var config=Resources.Load<TextAsset>("BossArena/AbilityConfig");bossAbilities=new BossAbilityStock(config==null?null:JsonUtility.FromJson<BossAbilityConfig>(config.text));bossBrain.Abilities=bossAbilities;bossBrain.SlamEnabled=true;bossBrain.RushSlashEnabled=true;bossBrain.TacticalEnabled=true;bossMelee=new BossMeleeAttack(JsonUtility.FromJson<BossLaserData>(Resources.Load<TextAsset>("BossArena/MeleeHits").text));InitBossUltimate();InitBossSlam();InitBossRushSlash();}
        void ResetBossMelee(){bossMelee?.Reset();}
        bool TryUseBossAbility(int action,bool chainSlam=false){var b=battle.BossTarget;if(b==null||b.GroggyPending||b.RageEntryTicks>0||!BossBrain.AllowedWithLargeOrb(action,bossUltimate.Playing))return false;if(b.RageActive&&(action==0||action==6||action==7))return true;bossAbilities.SetPhase(BossPhaseRules.FromHealth(b.Actor.Model.HP,b.Actor.Model.MaxHP));return chainSlam&&action==6?bossAbilities.TryUseSlamFollowup():bossAbilities.TryUse(action);}
        bool BossBusy=>battle.BossTarget!=null&&battle.BossTarget.RageEntryTicks>0||bossMelee!=null&&bossMelee.Playing||bossRushSlash!=null&&bossRushSlash.Playing||bossSlam.Playing||bossUltimate.Casting||bossBackstep.Playing||(bossPreview!=null&&bossPreview.Playing(battle.Tick));
        bool BossActionInProgress=>BossBusy||bossLaser!=null&&bossLaser.Playing||bossPillar!=null&&bossPillar.Playing||bossRanged!=null&&bossRanged.Casting||bossUltimate.Playing;
        void CancelBossActions(bool preserveProjectiles=false){bossPreview?.Reset();if(preserveProjectiles)bossRanged?.CancelCast();else bossRanged?.Reset();ResetBossLaser();ResetBossPillar();ResetBossMelee();ResetBossBackstep();ResetBossSlam(preserveProjectiles);ResetBossRushSlash();if(!preserveProjectiles||bossUltimate.Casting)ResetBossUltimate();bossWalking=false;bossWalkTick=0;if(battle?.BossTarget!=null)battle.BossTarget.ActionFacing=0;}
        void SyncBossFacing(){var b=battle.BossTarget;if(b==null)return;b.ActionFacing=b.Groggy?0:b.GroggyPending?b.Facing:bossBackstep.Playing?bossBackstep.Facing:BossBusy?bossAttackFacing:(motor.X<=b.X?1:-1)*(bossMirror?-1:1);if(bossWalking&&!BossBusy&&!b.Groggy&&!b.Dead)bossWalkTick++;else {bossWalkTick=0;bossTravel=0;}}
        bool StartBossAttack(int index,bool? forcedOrbFan=null){var b=battle.BossTarget;if(!bossAssetsReady||b==null||b.Dead||b.Groggy||battle.PlayerDead||bossRushSlash.Playing||bossSlam.Playing||bossBackstep.Playing||bossUltimate.Casting)return false;
            int phase=BossPhaseRules.FromHealth(b.Actor.Model.HP,b.Actor.Model.MaxHP);
            if(!TryUseBossAbility(index))return false;
            bool fan=index==3&&bossMoves.NextOrbFan(forcedOrbFan);int source=BossMergedMoves.SourceIndex(index,fan);bool sourceKog=source>=4;
            CancelBossActions(true);bossPreview.Select(source,battle.Tick,phase);bossAttackFacing=(motor.X<=BossPositionX?1:-1)*(bossMirror?-1:1);
            if(index==0)bossMelee.Start(sourceKog,b.X,b.Y,bossAttackFacing,BossScale);
            if(index==1)bossLaser.Start(sourceKog,b.X,b.Y,bossAttackFacing,BossScale,phase,true,false);
            if(index==2)bossPillar.Start(sourceKog,b.X,b.Y,bossAttackFacing,BossScale,phase,true);
            if(index==3)bossRanged.StartMergedMagic1(sourceKog,b.X,b.Y,bossAttackFacing,BossScale,phase);
            string responseId=StartBossResponse(index==0?"melee":index==1?"magic2_laser":index==2?"magic3_pillars":fan?"magic1_fan":"magic1_aimed",phase,1);
            if(index==0)bossMelee.TelemetryCast=responseId;else if(index==1)bossLaser.TelemetryCast=responseId;else if(index==2)bossPillar.TelemetryCast=responseId;else bossRanged.TelemetryCast=responseId;
            StartBossAudio(index,sourceKog,phase);return true;
        }
        void TickBossAi(){var b=battle.BossTarget;if(b!=null)bossAbilities.SetPhase(BossPhaseRules.FromHealth(b.Actor.Model.HP,b.Actor.Model.MaxHP));bossAbilities.Tick(battle.StepSeconds);if(b!=null&&b.GroggyPending){bossWalking=false;battle.SetBossActionInProgress(BossActionInProgress,false);return;}TickBossSlamPreview();bossWalking=false;if(!bossAiEnabled||!bossAssetsReady||b==null)return;
            bossBrain.RageActive=b.RageActive;bossBrain.UltimateHazardActive=bossUltimate.Playing;bossBrain.UltimateAvailable=!bossUltimate.Playing;
            if(bossSlam.CanQuickFollowup){var follow=bossBrain.TrySlamFollowup(BossPhaseRules.FromHealth(b.Actor.Model.HP,b.Actor.Model.MaxHP),b.Groggy||b.Dead||battle.PlayerDead);if(follow.Action==6&&StartBossSlam(true)){TraceBossAi(follow);return;}}
            var d=bossBrain.Tick(b.X,b.Y,motor.X,motor.Y,BossBusy,b.Groggy||b.Dead||battle.PlayerDead,BossScale,map.Left,map.Right,false,BossPhaseRules.FromHealth(b.Actor.Model.HP,b.Actor.Model.MaxHP));
            TraceBossAi(d);
            if(d.Move){double before=b.X;battle.MoveBossTarget(d.X,BossGroundY);bossWalking=Mathf.Abs((float)(b.X-before))>.001f;bossTravel+=System.Math.Abs(b.X-before);}if(d.Action>=0&&d.Action<=3)StartBossAttack(d.Action);else if(d.Action==4)StartBossBackstep();else if(d.Action==5)StartBossUltimate(true);else if(d.Action==6)StartBossSlam(d.ChainSlam);else if(d.Action==7)StartBossRushSlash();
        }
        void TraceBossAi(BossDecision decision){
#if UNITY_EDITOR
            var b=battle.BossTarget;bool blocked=b.Groggy||b.Dead||battle.PlayerDead,active=BossBusy;
            if(diagnostics){string prefix="BossAI merged tick="+battle.Tick+" bossX="+b.X.ToString("0.0")+" playerX="+motor.X.ToString("0.0");
                if(blocked!=bossTraceBlocked)Debug.Log(prefix+(blocked?" blocked":" resumed")+" rest="+bossBrain.Rest);
                if(bossTraceBusy&&!active&&!blocked)Debug.Log(prefix+" recovery="+(bossBrain.Rest+1));
                if(decision.Action>=0)Debug.Log(prefix+" action="+decision.Action+" retreatFollowup="+bossBrain.RetreatFollowup);
            }bossTraceBusy=active||decision.Action>=0;bossTraceBlocked=blocked;
#endif
        }
        void TickBossMelee(){if(bossMelee==null)return;for(int i=0;i<(battle.BossTarget!=null&&battle.BossTarget.RageActive?2:1)&&bossMelee.Playing;i++){bossMelee.Tick();bossMelee.ResolveHits(battle,rangedDamage);}if(bossAudioAttack==0&&!bossMelee.Playing)bossPreview?.Reset();}
        void DrawBossMelee(){if(!showHitboxes||bossMelee==null)return;var b=bossMelee.Bounds;if(!b.Valid)return;float l=(float)(b.Left-character.CameraX),t=(float)b.Top,w=(float)(b.Right-b.Left),h=(float)(b.Bottom-b.Top);Box(new Rect(l,t,w,1),Color.red);Box(new Rect(l,t,1,h),Color.red);Box(new Rect(l,t+h,w,1),Color.red);Box(new Rect(l+w,t,1,h),Color.red);}
    }
}

