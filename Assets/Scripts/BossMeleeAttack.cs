using System;
namespace LogRush.Original {
    public sealed class BossMeleeAttack {
        public string TelemetryCast;
        readonly BossLaserData data;bool consumed;
        public int Frame{get;private set;}public bool Kog{get;private set;}public double X{get;private set;}public double Y{get;private set;}public double Facing{get;private set;}public double Scale{get;private set;}
        public bool Playing=>Frame>=1&&Frame<=(Kog?37:46);
        public BossMeleeAttack(BossLaserData data){this.data=data;}
        public void Reset(){Frame=0;consumed=false;}
        public void Start(bool kog,double x,double y,double facing,double scale){Reset();Kog=kog;X=x;Y=y;Facing=facing<0?-1:1;Scale=scale;Frame=1;}
        public void Tick(){if(!Playing)return;Frame++;if(!Playing)Reset();}
        public FlashBounds Bounds{get{if(!Playing)return new FlashBounds();foreach(var h in data.frames)if(h.kog==Kog&&h.frame==Frame){double a=X+h.left*Facing*Scale,b=X+h.right*Facing*Scale;return new FlashBounds{Left=Math.Min(a,b),Right=Math.Max(a,b),Top=Y+(h.top+BossPoseSpace.OffsetY(Kog))*Scale,Bottom=Y+(h.bottom+BossPoseSpace.OffsetY(Kog))*Scale,Valid=true};}return new FlashBounds();}}
        public void ResolveHits(OriginalBattle world,bool enabled=true){if(!enabled||!Playing||consumed||!Bounds.Intersects(world.PlayerBody))return;if(world.ReceiveBossResponseHit(TelemetryCast,BossDamageTuning.MeleeRaw,world.Player.Motor.X<X?-5*Scale:5*Scale,false,2,X,false,-1,BossDamageTuning.GuardMultiplier(world,BossDamageTuning.MeleeRaw,BossDamageTuning.MeleeGuardFraction)))consumed=true;}
    }
}
