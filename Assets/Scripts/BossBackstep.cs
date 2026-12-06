using System;
namespace LogRush.Original {
    // Voluntary movement is separate from incoming-hit knockback immunity.
    public sealed class BossBackstep {
        public string TelemetryCast;
        public const int WindupTicks=6,AirTicks=48,Duration=WindupTicks+AirTicks;public const double SourceDistance=420;
        public int Frame{get;private set;}public double X{get;private set;}public double Y{get;private set;}public double Facing{get;private set;}
        double startX,groundY,distance,height;public bool Playing=>Frame>=1&&Frame<=Duration;
        public bool AirPose=>Playing&&Frame>WindupTicks;
        public void Reset(){Frame=0;}
        public void Start(double x,double y,double targetX,double scale,double left,double right){startX=X=x;groundY=Y=y;Facing=targetX<=x?1:-1;double end=Math.Max(left+19.05*scale,Math.Min(right-19.05*scale,x+Facing*SourceDistance*scale));distance=end-startX;height=36*scale;Frame=1;}
        public void Tick(){if(!Playing)return;Frame++;double t=Math.Max(0,Math.Min(1,(Frame-WindupTicks)/(double)AirTicks));X=startX+distance*t;Y=groundY-height*4*t*(1-t);if(Frame>Duration){Y=groundY;Reset();}}
        public void Cancel(){Y=groundY;Reset();}
    }
}
