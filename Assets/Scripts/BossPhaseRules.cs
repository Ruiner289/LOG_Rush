using System;
namespace LogRush.Original {
    // One encounter: GOG locomotion/melee/pillars, KOG laser, both magic1 trajectories.
    public sealed class BossMergedMoves {
        public const int UltimatePoseIndex=3;
        public const string OrbTexture="BossArena/KOG_Shot";
        public static readonly int[] SourceIndices={0,2,3,5,7};
        bool nextFan=true;
        public void Reset(){nextFan=true;}
        public bool NextOrbFan(bool? forced=null){if(forced.HasValue)return forced.Value;bool fan=nextFan;nextFan=!nextFan;return fan;}
        public static int SourceIndex(int attack,bool fan){return attack==1?5:attack==3?(fan?7:3):attack;}
    }
    // Trial balance values. Read the real HP once when an attack starts, never the smoothed HUD value.
    public static class BossDamageTuning {
        public const double MeleeRaw=24,MeleeGuardFraction=.08;
        public const double Magic1Raw=20,FanGuardFraction=.12,AimedGuardFraction=.10;
        public const double LaserEarlyRaw=16,LaserTickRaw=22,PillarTickRaw=22;
        public const double SlamImpactRaw=36,SlamGuardFraction=.18,SlamPillarRaw=22;
        public const double UltimateContactRaw=24,UltimateGuardFraction=.15,RadialRaw=18,RadialGuardFraction=.08;
        public const int UltimateContactInterval=18;
        public const double RushRaw=38,RushGuardFraction=2.0/3;
        // Retain LOG's guard/defense resolver; choose the intended SP cost separately
        // from HP damage so lowering a multi-hit's damage does not trivialize guard.
        public static double GuardMultiplier(OriginalBattle world,double raw,double fraction)=>Math.Max(1,world.EffectiveMaxSP*fraction/Math.Max(.001,OriginalStats.IncomingDamage(raw,world.Stats.Defense)));
    }
    public static class BossPhaseRules {
        public const int TrialArmor=5,SustainedHitInterval=12;public const double TrialBossHP=20000,TrialBossGuard=8000;
        public static int FromHealth(double hp,double maxHP){if(maxHP<=0||double.IsNaN(hp)||double.IsNaN(maxHP))return 1;return hp*3<=maxHP?3:hp*3<=maxHP*2?2:1;}
        public static int Clamp(int phase)=>Math.Max(1,Math.Min(3,phase));
        public static double LaserThickness(int phase)=>1+(Clamp(phase)-1)*.25;
        public const int AimedOrbInterval=5;
        public const double AimedOrbSpreadDegrees=7;
        public static int Magic1RearCount(int phase)=>Clamp(phase)-1;
        public static int Magic1FanCount(int phase)=>4+Magic1RearCount(phase);
        public static double Magic1FanSpeed(int phase)=>1+(Clamp(phase)-1)*.25;
        public static double AimedOrbOffset(int shot)=>shot==0?0:((shot+1)/2)*(shot%2==1?-AimedOrbSpreadDegrees:AimedOrbSpreadDegrees);
        public static int OrbCount(bool kog,int phase)=>kog?2+Clamp(phase)*2:1+Clamp(phase)*2;
        public static bool PillarEnabled(double sourceCenter,int phase){phase=Clamp(phase);return phase==3||(phase==1?sourceCenter>=-220&&sourceCenter<=60:sourceCenter>=-420&&sourceCenter<=240);}
    }
}
