using System;
using System.Collections.Generic;
namespace LogRush.Original {
    [Serializable] public sealed class BossPillarHit {public bool kog;public int frame;public string instance;public double left,right,top,bottom;}
    [Serializable] public sealed class BossPillarData {public BossPillarHit[] frames;}
    public sealed class BossPillarAttack {
        public string TelemetryCast;
        public const double SpacingFactor=1.25;
        readonly BossPillarData data;readonly List<FlashBounds> bounds=new List<FlashBounds>();bool consumed;int nextHitFrame,lastHitSerial=-1;public bool MultiHit{get;private set;}public const int HitInterval=BossPhaseRules.SustainedHitInterval;
        public int Frame{get;private set;}public bool Kog{get;private set;}public double X{get;private set;}public double Y{get;private set;}public double Facing{get;private set;}public double Scale{get;private set;}
        public bool Playing=>Frame>=1&&Frame<=(Kog?260:242);
        public int Phase{get;private set;}=3;
        public IReadOnlyList<FlashBounds> Bounds=>bounds;
        public BossPillarAttack(BossPillarData data){this.data=data;}
        public void Reset(){Frame=0;Phase=3;consumed=false;MultiHit=false;nextHitFrame=0;lastHitSerial=-1;bounds.Clear();}
        public void Start(bool kog,double x,double y,double facing,double scale,int phase=3,bool multiHit=false){Reset();MultiHit=multiHit;Phase=BossPhaseRules.Clamp(phase);Kog=kog;X=x;Y=y;Facing=facing<0?-1:1;Scale=scale;Frame=1;RefreshBounds();}
        public void Tick(){if(!Playing)return;Frame++;if(!Playing){Reset();return;}RefreshBounds();}
        void RefreshBounds(){bounds.Clear();foreach(var h in data.frames)if(h.kog==Kog&&h.frame==Frame&&BossPhaseRules.PillarEnabled((h.left+h.right)*.5,Phase)){double offset=(h.left+h.right)*.5*(SpacingFactor-1);double a=X+(h.left+offset)*Facing*Scale,b=X+(h.right+offset)*Facing*Scale;bounds.Add(new FlashBounds{Left=Math.Min(a,b),Right=Math.Max(a,b),Top=Y+(h.top+BossPoseSpace.OffsetY(Kog))*Scale,Bottom=Y+(h.bottom+BossPoseSpace.OffsetY(Kog))*Scale,Valid=true});}}
        public void ResolveHits(OriginalBattle world,bool enabled=true){
            if(!enabled||!Playing||Frame<nextHitFrame||consumed&&!MultiHit)return;
            foreach(var b in bounds)if(b.Intersects(world.PlayerBody)){
                // All columns share a cooldown; repeats bypass only this cast's own post-hit immunity.
                if(world.ReceiveBossResponseHit(TelemetryCast,MultiHit?BossDamageTuning.PillarTickRaw:35,world.Player.Motor.X<X?-5*Scale:5*Scale,false,2,X,true,MultiHit?lastHitSerial:-1)){consumed=true;lastHitSerial=world.PlayerHitSerial;nextHitFrame=Frame+HitInterval;}
                return;
            }
        }
    }
}
