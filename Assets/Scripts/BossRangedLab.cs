using System;
using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        BossRangedAttack bossRanged;Texture2D kogShot;bool rangedDamage=true;
        void InitBossRanged(){if(bossRanged==null)bossRanged=new BossRangedAttack(JsonUtility.FromJson<BossFanMotion>(Resources.Load<TextAsset>("BossArena/KOG_FanMotion").text));kogShot=Resources.Load<Texture2D>(BossMergedMoves.OrbTexture);}
        void TickBossRanged(){TickBossRage();if(bossRanged==null)return;if(battle.BossTarget!=null&&(battle.BossTarget.Groggy||battle.BossTarget.Dead||battle.PlayerDead)){CancelBossActions();return;}bossRanged.Tick(motor.X,motor.Y,map.Left,map.Right);
            bossUltimate.ResolveHits(battle,rangedDamage);ResolveBossSlamHits();bossRushSlash?.ResolveHits(battle,rangedDamage);
            bossUltimateShots?.Tick(motor.X,motor.Y,map.Left,map.Right);bossUltimateShots?.ResolveHits(battle,BossScale,rangedDamage);
            bossRanged.ResolveHits(battle,BossScale,rangedDamage);TickBossLaser();TickBossPillar();TickBossMelee();TickBossAudio();hp=battle.HP;sp=battle.SP;mental=battle.PowerGauge;
            battle.SetBossActionInProgress(BossActionInProgress);if(battle.BossTarget!=null&&battle.BossTarget.Groggy)CancelBossActions();
        }
        void DrawBossOrb(int age,float x,float y,float rotation,float facing,float size,float alpha){
            int frame=Mathf.Max(0,age)%3;var prior=GUI.matrix;var color=GUI.color;
            GUI.matrix=prior*Matrix4x4.TRS(new Vector3(x-(float)character.CameraX,y,0),Quaternion.Euler(0,0,rotation),new Vector3((facing<0?-1:1)*size,size,1));GUI.color=new Color(1,1,1,alpha);
            GUI.DrawTextureWithTexCoords(new Rect(-41.5f,-42.1f,84,85),kogShot,new Rect((frame*86+1)/1024f,42/128f,84/1024f,85/128f),true);GUI.color=color;GUI.matrix=prior;
        }
        void DrawBossShots(){if(bossUltimateShots!=null)foreach(var s in bossUltimateShots.Shots)DrawBossOrb(s.Age,(float)s.X,(float)s.Y,(float)s.Rotation,(float)s.Facing,BossScale*(float)s.VisualScale,(float)s.Alpha);if(bossRanged==null)return;foreach(var s in bossRanged.Shots)DrawBossOrb(s.Age,(float)s.X,(float)s.Y,(float)s.Rotation,(float)s.Facing,BossScale*(float)s.VisualScale,(float)s.Alpha);}
    }
}
