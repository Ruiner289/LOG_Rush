using System;


namespace LogRush.Original {
    // player_control.as:744..763,804..854 and hero_magic2_253.as.
    public sealed class OriginalMagic2 {
        public bool Active;public int Frame;
        public bool BeamWindow=>Active&&Frame>=67&&Frame<=100;
        public int Number=>Active&&Frame<101?2:0;
        public void Reset(){Active=false;Frame=0;}
        public void Cancel(){Active=false;}
        public bool TryStart(OriginalMotor motor,int direction,int baseLevel,ref double power){
            if(motor.Airborne||direction==0||baseLevel<2||power<75)return false;
            power-=75;motor.Facing=direction;motor.Action=true;motor.Rush=false;motor.Speed=0;motor.Frame=230;motor.Combat=0;Active=true;Frame=1;return true;
        }
        public void BeginTick(OriginalMotor motor){if(!Active)return;if(motor.Frame!=230){Active=false;return;}if(++Frame>=119){Active=false;motor.Action=false;motor.Frame=50;}}
        public static double Damage(double attack,double element,double level,bool hit2){double a=Math.Min(attack+element/3,50*level);return(a+a*.4*level)*(hit2?.75:1);}
        // The source checks 50 discrete endpoints; the maximum reach is 13*49, not650.
        public static double Reach(double x,double y,double facing,Func<double,double,bool> contact){double length=0;for(int i=0;i<50;i++){length=13*i;if(contact(x+length*facing,y))break;}return length;}
    }
}

