using UnityEngine;
using System.Collections.Generic;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        readonly BossSlamAttack bossSlam=new BossSlamAttack();BossAttackPreview bossSlamView;Texture2D bossSlamWarning;
        sealed class SlamTail {public BossSlamAttack Attack;public BossAttackAudio Audio;}
        readonly List<SlamTail> bossSlamTails=new List<SlamTail>();
        bool bossSlamPreviewActive,bossSlamPreviewForced;int bossSlamPreviewCasts;
        void InitBossSlam(){bossSlamWarning=Resources.Load<Texture2D>("BossArena/Slam/RedWarning");}
        void ResetBossSlam(bool preservePillars=false){if(bossSlam.Playing)battle.MoveBossTarget(BossPositionX,BossGroundY);bossSlam.Cancel();if(!preservePillars){if(bossSlamAudio!=null)bossSlamAudio.Stop();bossSlamTails.Clear();bossSlamPreviewActive=false;bossSlamPreviewCasts=0;}}
        bool StartBossSlamPreview(bool forced){var b=battle.BossTarget;if(!bossAssetsReady||b==null||b.Dead||b.Groggy||b.GroggyPending||battle.PlayerDead||bossUltimate.Playing)return false;
            bossSlamPreviewActive=false;CancelBossActions(true);bossAbilities.SetPhase(BossPhaseRules.FromHealth(b.Actor.Model.HP,b.Actor.Model.MaxHP));bossAbilities.RearmForPreview(6);
            if(!StartBossSlam())return false;bossAiEnabled=false;bossBrain.BeginSlamPreview(b.RageActive);if(b.RageActive)bossTactics?.SetPreviewChainPlan(bossBrain.RageSlamRemaining+1);bossSlamPreviewActive=true;bossSlamPreviewForced=forced;bossSlamPreviewCasts=1;
#if UNITY_EDITOR
            Debug.Log("SlamPreview forced="+forced+" cast=1 phase="+bossSlam.Phase);
#endif
            return true;
        }
        void TickBossSlamPreview(){if(!bossSlamPreviewActive)return;var b=battle.BossTarget;
            if(bossAiEnabled||!bossAssetsReady||b==null||b.Dead||b.Groggy||b.GroggyPending||battle.PlayerDead||!bossSlam.Playing){bossSlamPreviewActive=false;return;}
            if(!bossSlam.CanQuickFollowup)return;
            var d=bossBrain.TrySlamFollowup(BossPhaseRules.FromHealth(b.Actor.Model.HP,b.Actor.Model.MaxHP),false,bossSlamPreviewForced);
            if(d.Action==6&&StartBossSlam(true)){bossSlamPreviewCasts++;
#if UNITY_EDITOR
                Debug.Log("SlamPreview forced="+bossSlamPreviewForced+" cast="+bossSlamPreviewCasts+" phase="+bossSlam.Phase);
#endif
            }else bossSlamPreviewActive=false;
        }
        bool StartBossSlam(bool chainSlam=false){var b=battle.BossTarget;if(!bossAssetsReady||b==null||b.Dead||b.Groggy||battle.PlayerDead||bossRushSlash.Playing||bossSlam.Playing&&(!chainSlam||!bossSlam.CanQuickFollowup)||bossBackstep.Playing||bossUltimate.Casting)return false;
            if(!TryUseBossAbility(6,chainSlam))return false;
            if(bossSlam.Playing&&!bossSlam.Rage){var tail=bossSlam.DetachPillars();var audio=new BossAttackAudio();audio.StartSlam(BossSlamAttack.Duration,BossSlamAttack.Dive,BossSlamAttack.Impact,BossSlamAttack.PillarStart,BossSlamAttack.PairDelay,tail.Count);audio.AdvanceTo(tail.Frame,c=>{});bossSlamTails.Add(new SlamTail{Attack=tail,Audio=audio});}
            CancelBossActions(true);bossAttackFacing=(motor.X<=b.X?1:-1)*(bossMirror?-1:1);bossPreview.Select(2,battle.Tick,1);
            bossSlam.Start(b.X,BossGroundY,bossAttackFacing,BossScale,BossPhaseRules.FromHealth(b.Actor.Model.HP,b.Actor.Model.MaxHP),map.Left,map.Right,chainSlam,b.RageActive);
            bossResponseSlamChain=chainSlam?bossResponseSlamChain+1:1;bossSlam.TelemetryCast=StartBossResponse("slam_pillars",bossSlam.Phase,bossResponseSlamChain);
            StartBossAudio(6,false,bossSlam.Phase);return true;
        }
        void TickBossSlam(){if(!bossSlam.Playing&&bossSlamTails.Count==0)return;var b=battle.BossTarget;if(b==null||b.Dead||b.Groggy||battle.PlayerDead){ResetBossSlam();return;}
            for(int i=bossSlamTails.Count-1;i>=0;i--){var tail=bossSlamTails[i];tail.Attack.Tick(motor.X);if(!tail.Attack.Playing){bossSlamTails.RemoveAt(i);continue;}tail.Audio.AdvanceTo(tail.Attack.Frame,c=>PlaySlamSound(c,tail.Attack.Frame));}
            if(!bossSlam.Playing)return;
            bossSlam.Tick(motor.X);battle.MoveBossTarget(bossSlam.X,bossSlam.Y);
            if(!bossSlam.Playing)bossPreview.Reset();
        }
        bool DrawBossSlamPose(){if(!bossSlam.Playing)return false;
            if(bossSlam.Warning){
                if(bossSlam.WarningStartFrame>1){var p=backstepPoses.frames[0];var prior=GUI.matrix;GUI.matrix=prior*Matrix4x4.TRS(new Vector3(BossPositionX-(float)character.CameraX,BossPositionY,0),Quaternion.identity,new Vector3((float)bossSlam.Facing*BossScale,BossScale,1));GUI.DrawTexture(new Rect(p.left,p.top,p.width,p.height),backstepCrouch,ScaleMode.StretchToFill,true);GUI.matrix=prior;}
                else DrawBossStandingFrame(0,(float)bossSlam.Facing);
                DrawBossSlamWarning();
            }
            else if(bossSlam.AirPose){var p=backstepPoses.frames[1];var prior=GUI.matrix;
                GUI.matrix=prior*Matrix4x4.TRS(new Vector3(BossPositionX-(float)character.CameraX,BossPositionY,0),Quaternion.identity,new Vector3((float)bossSlam.Facing*BossScale,BossScale,1));GUI.DrawTexture(new Rect(p.left,p.top,p.width,p.height),backstepAir,ScaleMode.StretchToFill,true);GUI.matrix=prior;
            }else{
                bossPreview.DrawAtFrame(bossSlam.PoseFrame,BossPositionX-(float)character.CameraX,BossPositionY,(float)bossSlam.Facing,BossScale);}
            return true;
        }
        void DrawBossSlamWarning(){
            if(bossSlamWarning==null)return;
            float t=(float)bossSlam.WarningProgress,scale=1+.4f*t;
            var prior=GUI.matrix;var color=GUI.color;
            GUI.matrix=prior*Matrix4x4.TRS(new Vector3(BossPositionX-(float)character.CameraX,BossPositionY,0),Quaternion.identity,new Vector3((float)bossSlam.Facing*BossScale,BossScale,1));
            GUI.matrix*=Matrix4x4.TRS(new Vector3(-4.65f,-40.3f,0),Quaternion.Euler(0,0,-12*t),new Vector3(scale,scale,1));
            GUI.color=new Color(color.r,color.g,color.b,color.a*(1-t)*(1-t));
            GUI.DrawTexture(new Rect(-33.45f,-33.45f,66.9f,66.9f),bossSlamWarning,ScaleMode.StretchToFill,true);
            GUI.color=color;GUI.matrix=prior;
        }
        void ResolveBossSlamHits(){foreach(var tail in bossSlamTails)tail.Attack.ResolveHits(battle,rangedDamage);bossSlam.ResolveHits(battle,rangedDamage);}
        void DrawBossSlamColumns(){foreach(var tail in bossSlamTails)DrawBossSlamColumns(tail.Attack);DrawBossSlamColumns(bossSlam);}
        void DrawBossSlamColumns(BossSlamAttack attack){if(!attack.PillarsVisible||bossSlamView==null)return;var prior=GUI.color;
            for(int i=0;i<attack.Count;i++){int age=attack.ColumnAge(i);if(age<0||age>=BossSlamAttack.ColumnLife)continue;
                GUI.color=new Color(prior.r,prior.g,prior.b,prior.a*Mathf.Clamp01((BossSlamAttack.ColumnLife-age)/6f));
                bossSlamView.DrawAtFrame(Mathf.Min(age+1,21),(float)(attack.ColumnX(i)-character.CameraX),(float)BossArenaLayout.Floor,1,BossScale);
                if(showHitboxes){var b=attack.ColumnBounds(i);if(b.Valid){float x=(float)(b.Left-character.CameraX);Box(new Rect(x,(float)b.Top,(float)(b.Right-b.Left),1),Color.magenta);Box(new Rect(x,(float)b.Top,1,(float)(b.Bottom-b.Top)),Color.magenta);}}
            }GUI.color=prior;
        }
    }
}

