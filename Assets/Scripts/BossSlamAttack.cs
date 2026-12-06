using System;
namespace LogRush.Original {
    // Target is captured at takeoff. Every column keeps its own fixed world origin.
    public sealed class BossSlamAttack {
        public string TelemetryCast;
        public bool Rage{get;private set;}
        public const int Takeoff=24,RaiseSword=44,Dive=52,Impact=64,PillarStart=Impact+6,PairDelay=4,ColumnLife=27,Duration=Impact+56,SwordSwingTicks=(Impact-Dive)*3/4;
        public const int QuickFollowupFrame=Impact+10,ChainWarningStart=Takeoff-11;
        public int WarningStartFrame{get;private set;}=1;
        public double WarningProgress=>Math.Max(0,Math.Min(1,(Frame-WarningStartFrame)/(double)(Takeoff-WarningStartFrame)));
        public bool CanQuickFollowup=>Playing&&Frame>=QuickFollowupFrame;
        public BossSlamAttack DetachPillars(){if(!CanQuickFollowup)throw new InvalidOperationException("Slam has not landed");return (BossSlamAttack)MemberwiseClone();}
        public int Frame{get;private set;}public int Phase{get;private set;}public double X{get;private set;}public double Y{get;private set;}public double TargetX{get;private set;}public double Facing{get;private set;}public double Scale{get;private set;}
        double startX,ground,left,right;int nextHit,lastSerial=-1,rageSpeedTick;bool impactConsumed;
        public bool Playing=>Frame>0&&Frame<=(Rage?Impact+10:Duration);
        public bool Airborne=>Playing&&Frame>=Takeoff&&Frame<Impact;
        public bool PillarsVisible=>!Rage&&Playing&&Frame>=PillarStart;
        public bool Warning=>Playing&&Frame<Takeoff;
        public bool AirPose=>Playing&&Frame>=Takeoff&&Frame<RaiseSword;
        public int PoseFrame {
            get {
                if(Frame<RaiseSword)return 1;
                if(Frame<Dive)return 68+(Frame-RaiseSword)*12/(Dive-RaiseSword);
                if(Frame<Impact){int elapsed=Frame-Dive;return elapsed<SwordSwingTicks?80+elapsed*6/SwordSwingTicks:86+(elapsed-SwordSwingTicks)*14/(Impact-Dive-SwordSwingTicks);}
                return Frame<Impact+28?100:1;
            }
        }
        public int Count=>Rage?0:3+2*Phase;
        public double Spacing=>60*Scale;
        public bool ImpactThisTick=>Playing&&Frame==Impact;
        public void Start(double x,double y,double facing,double scale,int phase,double min,double max,bool chained=false,bool rage=false){Cancel();Rage=rage;startX=X=x;ground=Y=y;Facing=facing<0?-1:1;Scale=scale;Phase=BossPhaseRules.Clamp(phase);left=min+19.05*scale;right=max-19.05*scale;TargetX=x;WarningStartFrame=chained?ChainWarningStart:1;Frame=WarningStartFrame;}
        public void Cancel(){Frame=0;nextHit=rageSpeedTick=0;lastSerial=-1;impactConsumed=false;}
        public void Tick(double playerX){if(!Playing)return;int next=Frame+(Rage&&++rageSpeedTick%2==0?2:1);int marker=Frame<Takeoff?Takeoff:Frame<RaiseSword?RaiseSword:Frame<Dive?Dive:Impact;if(Frame<marker&&next>marker)next=marker;Frame=next;if(!Playing)return;
            if(Frame==Takeoff)TargetX=Math.Max(left,Math.Min(right,playerX));
            if(Frame>=Takeoff&&Frame<Dive){double t=(Frame-Takeoff)/(double)(Dive-Takeoff);X=startX+(TargetX-startX)*.5*t;Y=ground-190*Scale*(1-(1-t)*(1-t));}
            else if(Frame>=Dive&&Frame<Impact){double t=(Frame-Dive)/(double)(Impact-Dive);X=startX+(TargetX-startX)*(.5+.5*t);Y=ground-190*Scale*(1-t*t);}
            else if(Frame>=Impact){X=TargetX;Y=ground;}
        }
        // index0=center, then left/right in pairs.
        public int Ring(int index)=>(index+1)/2;
        public double ColumnX(int index)=>TargetX+(index==0?0:(index%2==1?-1:1)*Ring(index)*Spacing);
        public int ColumnAge(int index)=>Frame-PillarStart-Ring(index)*PairDelay;
        public FlashBounds ColumnBounds(int index){int age=ColumnAge(index);double x=ColumnX(index);return new FlashBounds{Left=x-44.44*Scale,Right=x+44.44*Scale,Top=BossArenaLayout.Floor-634*Scale,Bottom=BossArenaLayout.Floor,Valid=!Rage&&Playing&&age>=0&&age<21};}
        public FlashBounds ImpactBounds=>new FlashBounds{Left=TargetX-42*Scale,Right=TargetX+42*Scale,Top=ground-65*Scale,Bottom=BossArenaLayout.Floor,Valid=ImpactThisTick};
        public void ResolveHits(OriginalBattle world,bool enabled){if(!enabled||!Playing)return;
            if(!impactConsumed&&ImpactBounds.Valid&&ImpactBounds.Intersects(world.PlayerBody)){impactConsumed=true;world.ReceiveBossResponseHit(TelemetryCast,BossDamageTuning.SlamImpactRaw,world.Player.Motor.X<TargetX?-5*Scale:5*Scale,false,2,TargetX,true,-1,BossDamageTuning.GuardMultiplier(world,BossDamageTuning.SlamImpactRaw,BossDamageTuning.SlamGuardFraction));nextHit=Frame+BossPhaseRules.SustainedHitInterval;lastSerial=world.PlayerHitSerial;}
            if(Frame<nextHit)return;
            for(int i=0;i<Count;i++){var b=ColumnBounds(i);if(b.Valid&&b.Intersects(world.PlayerBody)){if(world.ReceiveBossResponseHit(TelemetryCast,BossDamageTuning.SlamPillarRaw,world.Player.Motor.X<TargetX?-5*Scale:5*Scale,false,2,TargetX,true,lastSerial)){nextHit=Frame+BossPhaseRules.SustainedHitInterval;lastSerial=world.PlayerHitSerial;}break;}}
        }
    }
}
