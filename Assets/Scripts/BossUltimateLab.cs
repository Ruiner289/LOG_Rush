using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        BossRangedAttack bossUltimateShots;
        readonly BossUltimateAttack bossUltimate=new BossUltimateAttack();
        void InitBossUltimate(){bossUltimateShots=new BossRangedAttack(JsonUtility.FromJson<BossFanMotion>(Resources.Load<TextAsset>("BossArena/KOG_FanMotion").text));}
        void PlayUltimateSound(string name,float gain){if(name=="gog-orb-windup")MarkBossResponseWarning(bossUltimate.TelemetryCast);PlayBossSound(bossDetachedAudio,name,gain,bossUltimate.Frame);}
        bool StartBossUltimate(bool automatic=false){
            var b=battle.BossTarget;if(!bossAssetsReady||b==null||b.Groggy||b.Dead||battle.PlayerDead||bossRushSlash.Playing||bossUltimate.Playing||bossSlam.Playing||bossBackstep.Playing)return false;
            if(!TryUseBossAbility(5))return false;
            CancelBossActions(true);bossAttackFacing=(motor.X<=b.X?1:-1)*(bossMirror?-1:1);
            bossPreview.Select(BossMergedMoves.UltimatePoseIndex,battle.Tick);
            bossUltimate.Start(true,b.X,BossGroundY,bossAttackFacing,BossScale,map.Left,map.Right,motor.X,motor.Y);bossBrain.BeginUltimate();bossUltimate.TelemetryCast=StartBossResponse("ultimate_orb",BossPhaseRules.FromHealth(b.Actor.Model.HP,b.Actor.Model.MaxHP),1);bossUltimateShots.TelemetryCast=bossUltimate.TelemetryCast;
            return true;
        }
        void ResetBossUltimate(){bossUltimate.Cancel();bossUltimateShots?.Reset();if(bossDetachedAudio!=null)bossDetachedAudio.Stop();}
        void TickBossUltimate(){
            if(!bossUltimate.Playing)return;var b=battle.BossTarget;
            if(b==null||b.Groggy||b.Dead||battle.PlayerDead){CancelBossActions();return;}
            bossUltimate.Tick();
            if(bossUltimate.Frame==17)PlayUltimateSound("gog-orb-windup",.3f);
            if(bossUltimate.Frame==BossUltimateAttack.LaunchFrame)PlayUltimateSound(bossUltimate.Kog?"kog-orb":"orb-fire",.45f);
            if(bossUltimate.WaveThisTick){
                bossUltimateShots.EmitRadial(bossUltimate.Kog,bossUltimate.OrbX,bossUltimate.OrbY,BossUltimateAttack.OrbsPerWave,bossUltimate.WaveAngle,5,BossScale);
                PlayUltimateSound(bossUltimate.Kog?"kog-orb":"orb-fire",.5f);
            }
            if(bossUltimate.ReleasedThisTick)bossPreview.Reset();
        }
        void DrawBossUltimateOrb(){
            if(bossUltimate.OrbVisible){
                float charge=Mathf.Clamp01((bossUltimate.Frame-BossUltimateAttack.ChargeStart)/(float)(BossUltimateAttack.LaunchFrame-BossUltimateAttack.ChargeStart));
                float pulse=1+Mathf.Sin(bossUltimate.Frame*.32f)*.035f;
                float fade=bossUltimate.Frame>=bossUltimate.LastWaveFrame?Mathf.Clamp01((bossUltimate.Duration-bossUltimate.Frame)/24f):1;
                DrawBossOrb(bossUltimate.Frame/3,(float)bossUltimate.OrbX,(float)bossUltimate.OrbY,0,1,BossScale*(.7f+charge*2.7f)*pulse*fade,fade);
            }
        }
        bool DrawBossUltimate(){
            if(!bossUltimate.Casting)return false;
            bossPreview.DrawAtFrame(bossUltimate.PoseFrame,BossPositionX-(float)character.CameraX,BossPositionY,(float)bossUltimate.Facing,BossScale);
            return true;
        }
    }
}
