using System;
namespace LogRush.Original {
    public enum BossEncounterStage { Approach, Introduction, Fighting, Dead, Cleared }
    public static class BossApproachLayout {
        public const double Scale=.88,Left=60,Right=1140,Floor=400;
        public const double BackgroundX=Left-207*Scale,BackgroundY=Floor-684*Scale;
        public const double BackgroundWidth=1599*Scale,BackgroundHeight=856*Scale;
        public const double DoorX=BackgroundX+1258.65*Scale,CameraMax=Right+Left-800;
        public static double Camera(double x)=>Math.Max(0,Math.Min(CameraMax,x-400));
    }
    // Encounter transitions are independent of player and boss attack timelines.
    public sealed class BossEncounterFlow {
        public const double DoorX=BossApproachLayout.DoorX,DoorRadius=80,InitialSpawn=DoorX-180;
        public const int IntroDelayTicks=30,IntroFadeInTicks=90,IntroHoldTicks=90,IntroFadeOutTicks=90;
        public const int IntroTicks=IntroDelayTicks+IntroFadeInTicks+IntroHoldTicks+IntroFadeOutTicks,DeathPromptTicks=25;
        public static double IntroductionOpacity(int frame){
            double t;if(frame<=IntroDelayTicks||frame>=IntroTicks)return 0;
            if(frame<IntroDelayTicks+IntroFadeInTicks){t=(frame-IntroDelayTicks)/(double)IntroFadeInTicks;return t*t*(3-2*t);}
            if(frame<=IntroDelayTicks+IntroFadeInTicks+IntroHoldTicks)return 1;
            t=(frame-IntroDelayTicks-IntroFadeInTicks-IntroHoldTicks)/(double)IntroFadeOutTicks;return 1-t*t*(3-2*t);
        }
        public const string EnglishName="JEOLMEUNI",KoreanName="절므니";
        public const string RevivalText="'D'를 누르면 부활합니다";
        public BossEncounterStage Stage{get;private set;}=BossEncounterStage.Approach;
        public int Frame{get;private set;}
        public double ReturnX{get;private set;}=InitialSpawn;
        public bool CanEnter(double x,bool grounded)=>Stage==BossEncounterStage.Approach&&grounded&&Math.Abs(x-DoorX)<=DoorRadius;
        public bool Enter(double x,bool grounded){if(!CanEnter(x,grounded))return false;ReturnX=x;Stage=BossEncounterStage.Introduction;Frame=0;return true;}
        public bool TickIntroduction(bool ready){if(Stage!=BossEncounterStage.Introduction||!ready)return false;if(++Frame<IntroTicks)return false;Stage=BossEncounterStage.Fighting;Frame=0;return true;}
        public void DefeatPlayer(){if(Stage==BossEncounterStage.Dead)return;Stage=BossEncounterStage.Dead;Frame=0;}
        public void DefeatBoss(){if(Stage!=BossEncounterStage.Fighting)return;Stage=BossEncounterStage.Cleared;Frame=0;}
        public void TickDeath(){if(Stage==BossEncounterStage.Dead)Frame++;}
        public bool CanRevive=>Stage==BossEncounterStage.Dead&&Frame>=DeathPromptTicks;
        public bool Return(){if(!CanRevive&&Stage!=BossEncounterStage.Cleared)return false;Stage=BossEncounterStage.Approach;Frame=0;return true;}
        public void Restart(){Stage=BossEncounterStage.Introduction;Frame=0;}
    }
}
