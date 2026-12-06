using System;
namespace LogRush {
    // LOG achievFade sprite7275: frame2..300, 60fps, same fade/hold/fade timing.
    public sealed class BossAchievementToast {
        public const string Name="썩시딩 유 파더";
        public const string Heading="* 도전과제 달성! ";
        public const int Width=257,Height=23,RightMargin=0,BottomMargin=9;
        public bool Awarded{get;private set;}
        public bool Visible{get;private set;}
        public double Elapsed{get;private set;}
        public int Frame=>Visible?Math.Min(300,2+(int)Math.Floor(Elapsed*60+1e-7)):1;
        public double Alpha=>Visible?AlphaAtFrame(Frame):0;
        public static double AlphaAtFrame(int frame){
            if(frame<=1||frame>=300)return 0;
            return frame<30?Math.Floor((frame-1)*256.0/29+.5)/256:
                frame>270?Math.Floor((300-frame)*256.0/30+.5)/256:1;
        }
        public void BeginEncounter(){Awarded=Visible=false;Elapsed=0;}
        public bool NotifyVictory(){if(Awarded)return false;Awarded=Visible=true;Elapsed=0;return true;}
        public void Tick(double seconds,bool paused){
            if(!Visible||paused||seconds<=0||double.IsNaN(seconds)||double.IsInfinity(seconds))return;
            Elapsed+=seconds;if(Elapsed*60>=298)Visible=false;
        }
    }
}
