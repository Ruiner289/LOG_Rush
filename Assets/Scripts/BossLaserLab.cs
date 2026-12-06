using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        BossLaserAttack bossLaser;float bossAttackFacing=1;
        void ResetBossLaser(){bossLaser?.Reset();ResetBossAudio();}
        void InitBossLaser(){bossLaser=new BossLaserAttack(JsonUtility.FromJson<BossLaserData>(Resources.Load<TextAsset>("BossArena/LaserHits").text));}
        void TickBossLaser(){
            if(bossLaser==null)return;var b=battle.BossTarget;if(b==null||b.Groggy||b.Dead){ResetBossLaser();return;}
            bool wasPlaying=bossLaser.Playing;bossLaser.Tick();
            if(wasPlaying&&!bossLaser.Playing&&bossAudioAttack==1)bossPreview?.Reset();
            bossLaser.ResolveHits(battle,rangedDamage);
        }
        void DrawBossLaser(){
            if(bossLaser==null||!bossLaser.Playing)return;
            var hit=bossLaser.Bounds;if(showHitboxes&&hit.Valid){float l=(float)(hit.Left-character.CameraX),t=(float)hit.Top,w=(float)(hit.Right-hit.Left),h=(float)(hit.Bottom-hit.Top);Box(new Rect(l,t,w,1),Color.red);Box(new Rect(l,t,1,h),Color.red);Box(new Rect(l,t+h,w,1),Color.red);Box(new Rect(l+w,t,1,h),Color.red);}
        }
    }
}
