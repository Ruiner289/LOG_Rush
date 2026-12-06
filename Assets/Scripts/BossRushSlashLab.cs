using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        BossRushSlash bossRushSlash;BossAttackPreview bossRunView,bossRushView;double bossTravel;
        void InitBossRushSlash(){bossRushSlash=new BossRushSlash(JsonUtility.FromJson<BossRushHitData>(Resources.Load<TextAsset>("BossArena/RushSlash/HitFrames").text));}
        void ResetBossRushSlash(){bossRushSlash?.Cancel();}
        bool StartBossRushSlash(){var b=battle.BossTarget;if(!bossAssetsReady||b==null||b.Dead||b.Groggy||battle.PlayerDead||bossSlam.Playing||bossBackstep.Playing||bossUltimate.Casting||bossRushSlash.Playing)return false;if(!TryUseBossAbility(7))return false;CancelBossActions(true);bossRushSlash.Start(b.X,BossGroundY,motor.X,BossScale,map.Left,map.Right,b.RageActive);bossAttackFacing=(float)bossRushSlash.Facing;bossRushSlash.TelemetryCast=StartBossResponse("rush_slash",BossPhaseRules.FromHealth(b.Actor.Model.HP,b.Actor.Model.MaxHP),1);StartBossAudio(7,false,BossPhaseRules.FromHealth(b.Actor.Model.HP,b.Actor.Model.MaxHP));return true;}
        void TickBossRushSlash(){if(bossRushSlash==null||!bossRushSlash.Playing)return;var b=battle.BossTarget;if(b==null||b.Dead||b.Groggy||battle.PlayerDead){ResetBossRushSlash();return;}int priorRaise=bossRushSlash.RaiseStart;bossRushSlash.Tick(motor.X,motor.Y);bossAttackFacing=(float)bossRushSlash.Facing;if(bossRushSlash.Playing&&priorRaise!=bossRushSlash.RaiseStart)bossAttackAudio.RetargetRush(bossRushSlash.Duration,BossRushSlash.WarningTicks,bossRushSlash.RaiseStart,bossRushSlash.SlashStart);battle.MoveBossTarget(bossRushSlash.X,bossRushSlash.Y);}
        bool DrawBossRushSlash(){if(bossRushSlash==null||!bossRushSlash.Playing)return false;
            if(bossRushSlash.Warning){DrawBossStandingFrame(0,(float)bossRushSlash.Facing);DrawBossRushWarning();}
            else if(bossRushSlash.Running)bossRunView?.DrawAtFrame(bossRushSlash.RunPose,BossPositionX-(float)character.CameraX,BossPositionY,(float)bossRushSlash.Facing,BossScale*.5f);
            else bossRushView?.DrawAtFrame(bossRushSlash.PoseFrame,BossPositionX-(float)character.CameraX,BossPositionY,(float)bossRushSlash.Facing,BossScale);
            if(showHitboxes){var b=bossRushSlash.Bounds;if(b.Valid){float x=(float)(b.Left-character.CameraX),y=(float)b.Top,w=(float)(b.Right-b.Left),h=(float)(b.Bottom-b.Top);Box(new Rect(x,y,w,1),Color.red);Box(new Rect(x,y,1,h),Color.red);Box(new Rect(x,y+h,w,1),Color.red);Box(new Rect(x+w,y,1,h),Color.red);}}return true;
        }
        void DrawBossRushWarning(){if(bossSlamWarning==null)return;var prior=GUI.color;float t=(bossRushSlash.Frame-1f)/(BossRushSlash.WarningTicks-1);GUI.color=new Color(1,1,1,(1-t)*(1-t));GUI.DrawTexture(new Rect(BossPositionX-(float)character.CameraX-26*BossScale,BossPositionY-66*BossScale,52*BossScale,52*BossScale),bossSlamWarning,ScaleMode.StretchToFill,true);GUI.color=prior;}
    }
}
