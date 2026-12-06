using System;
namespace LogRush.Original {
    [Serializable] public sealed class BossLaserHit {public bool kog;public int frame;public double left,right,top,bottom;}
    [Serializable] public sealed class BossLaserData {public BossLaserHit[] frames;}
    // Source shape bounds and authored frames, with LOG damage/guard handling.
    public sealed class BossLaserAttack {
        public string TelemetryCast;
        public static FlashBounds LocalBounds(BossLaserHit hit)=>new FlashBounds{Left=hit.left,Right=hit.right,Top=hit.top+BossPoseSpace.OffsetY(hit.kog),Bottom=hit.bottom+BossPoseSpace.OffsetY(hit.kog),Valid=true};
        public int Phase{get;private set;}=1;
        public static double EffectPivotY(bool kog)=>41.95+(kog?11.4:-43.6)+BossPoseSpace.OffsetY(kog);
        readonly BossLaserData data;bool earlyHit,beamHit;int nextBeamHitFrame,lastHitSerial=-1,windupTicks;public bool MultiHit{get;private set;}public bool FastWindup{get;private set;}public const int HitInterval=BossPhaseRules.SustainedHitInterval;
        public int Frame{get;private set;}public bool Kog{get;private set;}public double X{get;private set;}public double Y{get;private set;}public double Facing{get;private set;}public double Scale{get;private set;}
        public bool Playing=>Frame>=1&&Frame<=140;
        public BossLaserAttack(BossLaserData data){this.data=data;}
        public void Reset(){Frame=0;Phase=1;earlyHit=beamHit=false;MultiHit=FastWindup=false;nextBeamHitFrame=windupTicks=0;lastHitSerial=-1;}
        public void Start(bool kog,double x,double y,double facing,double scale,int phase=1,bool multiHit=false,bool fastWindup=false){Reset();MultiHit=multiHit;FastWindup=fastWindup;Phase=BossPhaseRules.Clamp(phase);Kog=kog;X=x;Y=y;Facing=facing<0?-1:1;Scale=scale;Frame=1;}
        public void Tick(){if(!Playing)return;int next=Frame+(FastWindup&&Frame<69?(++windupTicks%2==0?2:1):1);
            // Never skip the red warning, donut hit, or beam-onset source frames.
            int marker=Frame<17?17:Frame<52?52:69;if(Frame<marker&&next>marker)next=marker;
            Frame=next;if(Frame>140){Reset();return;}}
        public FlashBounds Bounds {
            get {if(!Playing)return new FlashBounds();foreach(var h in data.frames)if(h.kog==Kog&&h.frame==Frame){var local=LocalBounds(h);double pivot=EffectPivotY(Kog),thickness=Frame>=69?BossPhaseRules.LaserThickness(Phase):1;double a=X+local.Left*Facing*Scale,b=X+local.Right*Facing*Scale;return new FlashBounds{Left=Math.Min(a,b),Right=Math.Max(a,b),Top=Y+(pivot+(local.Top-pivot)*thickness)*Scale,Bottom=Y+(pivot+(local.Bottom-pivot)*thickness)*Scale,Valid=true};}return new FlashBounds();}
        }
        public void ResolveHits(OriginalBattle world,bool enabled=true){
            if(!enabled||!Playing)return;bool early=Frame==52;if(early?earlyHit:Frame<nextBeamHitFrame||beamHit&&!MultiHit)return;
            if(!Bounds.Intersects(world.PlayerBody))return;
            // Repeats bypass only this cast's own post-hit immunity; unrelated hits retain protection.
            if(world.ReceiveBossResponseHit(TelemetryCast,early?BossDamageTuning.LaserEarlyRaw:MultiHit?BossDamageTuning.LaserTickRaw:40,-Facing*8*Scale,false,2,X,true,!early&&MultiHit?lastHitSerial:-1)){if(early)earlyHit=true;else {beamHit=true;lastHitSerial=world.PlayerHitSerial;nextBeamHitFrame=Frame+HitInterval;}}
        }
    }
}
