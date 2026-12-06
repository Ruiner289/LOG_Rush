using System;
using System.Collections.Generic;
namespace LogRush.Original {
    public sealed class OriginalMagicPillar {public double X,Y,Scale;}
    // hero_magic3_254: preserve the authored150-frame clock and world-space side offsets.
    public sealed class OriginalMagic3 {
        public bool Active,SlamThisTick;public int Frame;public double Factor;
        public readonly List<OriginalMagicPillar> Spawned=new List<OriginalMagicPillar>();
        public void Reset(){Active=false;Frame=0;Factor=0;SlamThisTick=false;Spawned.Clear();}
        public void Cancel(){Active=false;}
        public bool TryStart(OriginalMotor m,int direction,bool down,int baseLevel,ref double mental){
            if(m.Airborne||direction!=0||!down||baseLevel<3||mental<100)return false;
            mental=0;Active=true;Frame=1;Factor=0;m.Action=true;m.Rush=false;m.Speed=0;m.Frame=240;m.Combat=0;return true;
        }
        public void BeginTick(OriginalMotor m,IOriginalMap map,double level){
            Spawned.Clear();SlamThisTick=false;if(!Active)return;if(m.Frame!=240){Active=false;return;}Frame++;
            double move=Frame==31?41:Frame==43||Frame==62?7:Frame==91?11:Frame==141?-4:Frame==150?-10:0;
            if(move!=0&&!map.Point(m.X+move*m.Facing,m.Y))m.X+=move*m.Facing;
            if(Frame==90)SlamThisTick=true;
            if(Frame==91){Factor=level*.1;Spawn(m,0);}
            if(Frame==105){Spawn(m,-200);Spawn(m,200);}
            if(Frame==121){Spawn(m,-400);Spawn(m,400);}
            if(Frame>=150){Active=false;m.Action=false;m.Frame=50;}
        }
        void Spawn(OriginalMotor m,double offset){Spawned.Add(new OriginalMagicPillar{X=m.X+35*m.Facing+offset,Y=m.Y+20,Scale=.3+Factor});}
        public static bool Hits(int frame)=>frame>=23&&frame<=55&&frame%2==1;
        public static double Damage(double attack,double element,double level,bool hit2){double a=Math.Min(attack+element/3,50*level);return(a+a*.2*level)*(hit2?.75:1);}
    }
}
