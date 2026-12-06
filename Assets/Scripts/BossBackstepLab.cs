using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        BossBackstep bossBackstep=new BossBackstep();Texture2D backstepCrouch,backstepAir;BossGroggyPoses backstepPoses;
        float BossPositionX=>(float)(battle?.BossTarget?.X??BossX);
        float BossPositionY=>(float)(battle?.BossTarget?.Y??(BossArenaLayout.Floor-63.380932*BossScale));
        double BossGroundY=>BossArenaLayout.Floor-63.380932*BossScale;
        void InitBossBackstep(){backstepCrouch=Resources.Load<Texture2D>("BossArena/BackstepCrouch");backstepAir=Resources.Load<Texture2D>("BossArena/BackstepAir");backstepPoses=JsonUtility.FromJson<BossGroggyPoses>(Resources.Load<TextAsset>("BossArena/BackstepPoses").text);}
        void ResetBossBackstep(){if(bossBackstep.Playing){bossBackstep.Cancel();battle.MoveBossTarget(BossPositionX,BossGroundY);}}
        void StartBossBackstep(){var b=battle.BossTarget;if(b==null||b.Dead||b.Groggy||bossRushSlash.Playing||bossSlam.Playing||bossBackstep.Playing||bossUltimate.Casting||battle.PlayerDead)return;if(!TryUseBossAbility(4))return;bossPreview?.Reset();bossRanged.CancelCast();ResetBossLaser();ResetBossPillar();ResetBossMelee();bossBackstep.Start(b.X,BossGroundY,motor.X,BossScale,map.Left,map.Right);bossBackstep.TelemetryCast=StartBossResponse("backstep",BossPhaseRules.FromHealth(b.Actor.Model.HP,b.Actor.Model.MaxHP),1,bossBackstep.Facing);}
        void TickBossBackstep(){if(!bossBackstep.Playing)return;var b=battle.BossTarget;if(b==null||b.Groggy||b.Dead){ResetBossBackstep();return;}bossBackstep.Tick();battle.MoveBossTarget(bossBackstep.X,bossBackstep.Y);}
        bool DrawBossBackstep(){if(!bossBackstep.Playing)return false;var p=backstepPoses.frames[bossBackstep.AirPose?1:0];var prior=GUI.matrix;GUI.matrix=prior*Matrix4x4.TRS(new Vector3(BossPositionX-(float)character.CameraX,BossPositionY,0),Quaternion.identity,new Vector3((float)bossBackstep.Facing*BossScale,BossScale,1));GUI.DrawTexture(new Rect(p.left,p.top,p.width,p.height),bossBackstep.AirPose?backstepAir:backstepCrouch,ScaleMode.StretchToFill,true);GUI.matrix=prior;return true;}
    }
}
