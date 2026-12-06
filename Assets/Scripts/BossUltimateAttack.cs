using System;
namespace LogRush.Original {
    // Magic1 launches a damaging orb at a fixed player position; arrival triggers radial waves.
    public sealed class BossUltimateAttack {
        public string TelemetryCast;
        public const int ChargeStart=36,LaunchFrame=53,ReleaseFrame=92,WaveInterval=36,WaveCount=3,OrbsPerWave=12;
        public const double TravelSpeed=6,ContactDamage=BossDamageTuning.UltimateContactRaw;
        public const int ContactInterval=BossDamageTuning.UltimateContactInterval;
        public int Frame{get;private set;}public int Waves{get;private set;}public int ArrivalFrame{get;private set;}public int Duration{get;private set;}
        public bool Kog{get;private set;}public bool WaveThisTick{get;private set;}public bool CompletedThisTick{get;private set;}public bool ReleasedThisTick{get;private set;}
        public double X{get;private set;}public double Y{get;private set;}public double GroundY{get;private set;}public double Facing{get;private set;}public double Scale{get;private set;}
        public double TargetX{get;private set;}public double TargetY{get;private set;}
        double startX,startY;int nextContactFrame;
        public bool Playing=>Frame>=1&&Frame<=Duration;
        public bool Casting=>Playing&&Frame<ReleaseFrame;
        public bool OrbVisible=>Playing&&Frame>=ChargeStart&&Frame<Duration;
        public bool InFlight=>Playing&&Frame>=LaunchFrame&&Frame<ArrivalFrame;
        public int LastWaveFrame=>ArrivalFrame+(WaveCount-1)*WaveInterval;
        double Progress=>Math.Max(0,Math.Min(1,(Frame-LaunchFrame)/(double)(ArrivalFrame-LaunchFrame)));
        public double OrbX=>startX+(TargetX-startX)*Progress;
        public double OrbY=>startY+(TargetY-startY)*Progress;
        public double WaveAngle=>(Waves-1)*10*Facing;
        public double HitRadius=>21.5*Scale*3.4*(Frame>=LastWaveFrame?Math.Max(0,Math.Min(1,(Duration-Frame)/24.0)):1);
        public int PoseFrame=>Math.Min(92,Math.Max(1,Frame));
        public void Start(bool kog,double x,double groundY,double facing,double scale,double left=double.NegativeInfinity,double right=double.PositiveInfinity,double targetX=double.NaN,double targetY=double.NaN){
            Cancel();Kog=kog;X=x;GroundY=Y=groundY;Facing=facing<0?-1:1;Scale=scale;
            startX=Math.Max(left+24*scale,Math.Min(right-24*scale,x-Facing*50*scale));startY=groundY-14*scale;
            TargetX=Math.Max(left+24*scale,Math.Min(right-24*scale,double.IsNaN(targetX)?x-Facing*300:targetX));
            TargetY=Math.Min(BossArenaLayout.Floor-40*scale,double.IsNaN(targetY)?groundY:targetY);
            double dx=TargetX-startX,dy=TargetY-startY;
            ArrivalFrame=LaunchFrame+Math.Max(12,(int)Math.Ceiling(Math.Sqrt(dx*dx+dy*dy)/TravelSpeed));Duration=Math.Max(ReleaseFrame+1,LastWaveFrame+24);Frame=1;
        }
        public void Cancel(){Frame=0;Y=GroundY;Waves=nextContactFrame=0;WaveThisTick=CompletedThisTick=ReleasedThisTick=false;}
        public void Tick(){
            WaveThisTick=CompletedThisTick=ReleasedThisTick=false;if(!Playing)return;
            if(++Frame>Duration){Frame=0;Y=GroundY;CompletedThisTick=true;return;}
            ReleasedThisTick=Frame==ReleaseFrame;
            if(Frame>=ArrivalFrame&&Frame<=LastWaveFrame&&(Frame-ArrivalFrame)%WaveInterval==0){Waves++;WaveThisTick=true;}
        }
        public bool ResolveHits(OriginalBattle world,bool enabled=true){
            if(!enabled||!OrbVisible||Frame<LaunchFrame||Frame>LastWaveFrame+12||Frame<nextContactFrame)return false;
            var b=world.PlayerBody;if(!b.Valid)return false;
            double dx=OrbX-Math.Max(b.Left,Math.Min(b.Right,OrbX)),dy=OrbY-Math.Max(b.Top,Math.Min(b.Bottom,OrbY));
            if(dx*dx+dy*dy>HitRadius*HitRadius)return false;
            if(!world.ReceiveBossResponseHit(TelemetryCast,ContactDamage,OrbX>world.Player.Motor.X?-4:4,false,2,OrbX,false,-1,BossDamageTuning.GuardMultiplier(world,ContactDamage,BossDamageTuning.UltimateGuardFraction)))return false;
            nextContactFrame=Frame+ContactInterval;return true;
        }
    }
}
