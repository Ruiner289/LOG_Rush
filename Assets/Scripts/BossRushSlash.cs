using System;
namespace LogRush.Original {
    [Serializable] public sealed class BossRushHit {public double left,right,top,bottom;public bool valid;}
    [Serializable] public sealed class BossRushHitData {public BossRushHit[] frames;}
    public sealed class BossRushSlash {
        public string TelemetryCast;
        public const int WarningTicks=18,RaiseTicks=12,SlashTicks=14,RecoveryTicks=24;
        public const double SourceSpeed=7.5,RageSpeedMultiplier=1.4,StopDistance=95;
        public const int MaxChaseTicks=210;
        public const int RunPoseCount=48;
        public const double RunStride=360,WalkStride=120;
        public static int GaitPose(double travel,double scale,bool walking=false)=>(int)(travel/((walking?WalkStride:RunStride)*scale)*RunPoseCount)%RunPoseCount+1;
        public const int SlashPoseCount=15;
        public static readonly int[] SourcePoseKeys={75,79,83,86,88,90,92,94,96,98,100,103,106,109,112};
        readonly BossRushHitData data;double leftEdge,rightEdge,lastTargetX,lastTargetY,velocity,travel;bool consumed,pursuing;
        public int Frame{get;private set;}public int RunTicks{get;private set;}public double X{get;private set;}public double Y{get;private set;}public double Facing{get;private set;}public double Scale{get;private set;}
        public int RaiseStart=>WarningTicks+RunTicks;public int SlashStart=>RaiseStart+RaiseTicks;public int RecoveryStart=>SlashStart+SlashTicks;public int Duration=>RecoveryStart+RecoveryTicks;
        public bool Playing=>Frame>=1&&Frame<=Duration;public bool Warning=>Playing&&Frame<WarningTicks;public bool Running=>Playing&&Frame>=WarningTicks&&Frame<RaiseStart;public bool Slashing=>Playing&&Frame>=SlashStart&&Frame<RecoveryStart;
        public bool Rage{get;private set;}public double TravelSpeed=>SourceSpeed*(Rage?RageSpeedMultiplier:1);
        public double Travel=>travel;public int RunPose=>GaitPose(Travel,Scale);
        public int PoseFrame {get{int source=Frame<SlashStart?75+Math.Max(0,Frame-RaiseStart)*15/RaiseTicks:Frame<RecoveryStart?90+Frame-SlashStart:104+Math.Min(8,Math.Max(0,Frame-RecoveryStart)*9/RecoveryTicks);int i=0;while(i+1<SourcePoseKeys.Length&&SourcePoseKeys[i+1]<=source)i++;return i+1;}}
        public BossRushSlash(BossRushHitData data){this.data=data;}
        public void Start(double x,double groundY,double targetX,double scale,double left,double right,bool rage=false){Cancel();Rage=rage;Scale=scale;X=x;Y=groundY;Facing=targetX<=x?1:-1;leftEdge=left+19.05*scale;rightEdge=right-19.05*scale;lastTargetX=targetX;lastTargetY=groundY;pursuing=true;RunTicks=MaxChaseTicks;Frame=1;}
        public void Cancel(){Frame=0;consumed=pursuing=false;velocity=travel=0;}
        public void Tick()=>Tick(lastTargetX,lastTargetY);
        public void Tick(double targetX,double targetY){
            if(!Playing)return;
            if(pursuing&&!double.IsNaN(targetX)&&!double.IsInfinity(targetX)&&!double.IsNaN(targetY)&&!double.IsInfinity(targetY)){lastTargetX=targetX;lastTargetY=targetY;}
            Frame++;if(Frame>Duration){Cancel();return;}
            if(!pursuing)return;
            double delta=lastTargetX-X,distance=Math.Abs(delta);if(distance>.001)Facing=delta<0?1:-1;
            if(Frame<WarningTicks)return;
            // Begin the existing windup only when the live target is actually near.
            // This freezes both origin and facing through preparation/slash/recovery.
            if(distance<=StopDistance*Scale&&Math.Abs(lastTargetY-Y)<=70*Scale){pursuing=false;velocity=0;RunTicks=Frame-WarningTicks;return;}
            if(Frame>=WarningTicks+MaxChaseTicks){Cancel();return;}
            double desired=Math.Sign(delta)*TravelSpeed*Scale,acceleration=TravelSpeed*Scale/6;
            velocity+=Math.Max(-acceleration,Math.Min(acceleration,desired-velocity));
            double before=X;X=Math.Max(leftEdge,Math.Min(rightEdge,X+velocity));travel+=Math.Abs(X-before);
        }
        public FlashBounds Bounds {get{if(!Slashing||data?.frames==null)return new FlashBounds();var h=data.frames[PoseFrame-1];if(!h.valid)return new FlashBounds();double a=X+h.left*Facing*Scale,b=X+h.right*Facing*Scale;return new FlashBounds{Left=Math.Min(a,b),Right=Math.Max(a,b),Top=Y+h.top*Scale,Bottom=Y+h.bottom*Scale,Valid=true};}}
        public bool ResolveHits(OriginalBattle battle,bool enabled=true){if(!enabled||consumed||!Bounds.Intersects(battle.PlayerBody))return false;double guardMultiplier=BossDamageTuning.GuardMultiplier(battle,BossDamageTuning.RushRaw,BossDamageTuning.RushGuardFraction);if(!battle.ReceiveBossResponseHit(TelemetryCast,BossDamageTuning.RushRaw,-Facing*10*Scale,true,5,X,false,-1,guardMultiplier))return false;consumed=true;return true;}
    }
}

