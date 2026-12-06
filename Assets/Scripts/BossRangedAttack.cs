using System;
using System.Collections.Generic;
namespace LogRush.Original {
    [Serializable] public sealed class BossFanSlot {public int index;public double x,y,alpha;}
    [Serializable] public sealed class BossFanFrame {public BossFanSlot[] slots;}
    [Serializable] public sealed class BossFanMotion {public BossFanFrame[] frames;}
    public sealed class BossShot {public string TelemetryCast;public bool Kog,Removed,Linear,Rear;public int Slot,Age=-1,LastAttackSerial=-1,Lifetime;public double X,Y,Rotation,Alpha=1,HP=200,SourceSpeed,Damage=BossDamageTuning.Magic1Raw,VisualScale=1,MotionRate=1,GuardCostMultiplier=1,GuardFraction,VelocityX,VelocityY,Gravity;internal double StartX,StartY,Facing,Scale,FanRotation;}
    // Original projectile motion; player damage is adapted separately through LOG's hit resolver.
    public sealed class BossRangedAttack {
        public string TelemetryCast;
        readonly BossFanMotion fan;readonly Random random;bool firing,kog,revisedMagic1;int frame;double x,y,facing,scale;
        public readonly List<BossShot> Shots=new List<BossShot>();public int Emitted{get;private set;}public bool Casting=>firing;public int Frame=>frame;
        public int Phase{get;private set;}=1;
        public BossRangedAttack(BossFanMotion fan,int seed=321){this.fan=fan;random=new Random(seed);}
        public void CancelCast(){firing=false;frame=0;Phase=1;Emitted=0;revisedMagic1=false;}
        public void Reset(){CancelCast();Shots.Clear();}
        void BeginCast(bool kog,double x,double y,double facing,double scale,int phase){Phase=BossPhaseRules.Clamp(phase);this.kog=kog;this.x=x;this.y=y;this.facing=facing;this.scale=scale;frame=1;firing=true;}
        public void Start(bool kog,double x,double y,double facing,double scale,int phase=1){Reset();BeginCast(kog,x,y,facing,scale,phase);}
        // Released shots own their origin, direction, motion rate and lifetime independently of this cast.
        public void StartMergedMagic1(bool fanPattern,double x,double y,double facing,double scale,int phase){CancelCast();BeginCast(fanPattern,x,y,facing,scale,phase);revisedMagic1=true;}
        int CastCount=>revisedMagic1&&kog?BossPhaseRules.Magic1FanCount(Phase):BossPhaseRules.OrbCount(kog,Phase);
        void EmitFan(){
            for(int i=0;i<CastCount;i++){
                bool rear=revisedMagic1&&i>=4;
                Shots.Add(new BossShot{TelemetryCast=TelemetryCast,Kog=true,Rear=rear,Slot=revisedMagic1?(rear?i-4:i):i<4?i:Phase==2?(i-4)*2:i-4,FanRotation=revisedMagic1||i<4?0:Math.PI/4,StartX=x,StartY=y+24.5*scale,Facing=rear?-facing:facing,Scale=scale,MotionRate=revisedMagic1?BossPhaseRules.Magic1FanSpeed(Phase):1,GuardFraction=revisedMagic1?BossDamageTuning.FanGuardFraction:0,GuardCostMultiplier=1});Emitted++;
            }
        }
        void EmitAimed(double targetX,double targetY){
            double ax=targetX-x,ay=targetY-y;
            if(!revisedMagic1){ax+=random.Next(30)-15;ay+=random.Next(30)-15;}
            Shots.Add(new BossShot{TelemetryCast=TelemetryCast,X=x,Y=y,Rotation=Math.Atan2(ay,ax)*180/Math.PI+(revisedMagic1?BossPhaseRules.AimedOrbOffset(Emitted):0),SourceSpeed=revisedMagic1?9:7+random.Next(4),Scale=scale,Facing=1,GuardFraction=revisedMagic1?BossDamageTuning.AimedGuardFraction:0,GuardCostMultiplier=1});Emitted++;
        }
        void MoveFan(BossShot shot){
            double sourceFrame=shot.Age*shot.MotionRate;
            if(sourceFrame>=Math.Min(91,fan.frames.Length)){shot.Removed=true;return;}
            int first=(int)sourceFrame,last=Math.Min(first+1,fan.frames.Length-1);double t=sourceFrame-first;BossFanSlot a=null,b=null;
            foreach(var point in fan.frames[first].slots)if(point.index==shot.Slot){a=point;break;}
            foreach(var point in fan.frames[last].slots)if(point.index==shot.Slot){b=point;break;}
            if(a==null){shot.Removed=true;return;}if(b==null)b=a;
            double px=a.x+(b.x-a.x)*t,py=a.y+(b.y-a.y)*t,c=Math.Cos(shot.FanRotation),sn=Math.Sin(shot.FanRotation);
            shot.X=shot.StartX+(px*c-py*sn)*shot.Facing*shot.Scale;shot.Y=shot.StartY+(px*sn+py*c)*shot.Scale;shot.Alpha=a.alpha+(b.alpha-a.alpha)*t;
        }
        public void EmitRadial(bool kog,double x,double y,int count,double offset,double speed,double scale){
            if(count<1)return;for(int i=0;i<count;i++){Shots.Add(new BossShot{TelemetryCast=TelemetryCast,Kog=kog,Linear=true,X=x,Y=y,Rotation=offset+i*360.0/count,SourceSpeed=speed,Scale=scale,Facing=1,Lifetime=210,Damage=BossDamageTuning.RadialRaw,GuardFraction=BossDamageTuning.RadialGuardFraction});Emitted++;}
        }
        // Continuous downward scatter with small, individually sized ballistic projectiles.
        public void EmitSpray(bool kog,double x,double y,int count,double scale){
            for(int i=0;i<count;i++){
                double angle=20+(i+random.NextDouble())*140/count,rad=angle*Math.PI/180,speed=(2.5+random.NextDouble()*3.5)*scale;
                Shots.Add(new BossShot{TelemetryCast=TelemetryCast,Kog=kog,Linear=true,X=x+(random.NextDouble()-.5)*14*scale,Y=y+(random.NextDouble()-.5)*8*scale,Rotation=angle,Scale=scale,Facing=1,VisualScale=.12+random.NextDouble()*.10,VelocityX=Math.Cos(rad)*speed,VelocityY=Math.Sin(rad)*speed,Gravity=.025*scale,Lifetime=180,Damage=12});Emitted++;
            }
        }
        public void Tick(double targetX,double targetY,double left,double right){
            if(firing){frame++;if(kog&&frame==53)EmitFan();
                else if(!kog&&frame>=53&&(frame-53)%(revisedMagic1?BossPhaseRules.AimedOrbInterval:2)==0&&Emitted<CastCount)EmitAimed(targetX,targetY);
                if(frame>=92)firing=false;
            }
            foreach(var s in Shots){s.Age++;if(s.Lifetime>0&&s.Age>=s.Lifetime){s.Removed=true;continue;}if(s.Kog&&!s.Linear){MoveFan(s);}
                else if(s.Gravity>0){s.X+=s.VelocityX;s.Y+=s.VelocityY;s.VelocityY+=s.Gravity;s.Rotation=Math.Atan2(s.VelocityY,s.VelocityX)*180/Math.PI;if(s.X<=left||s.X>=right||s.Y>=BossArenaLayout.Floor)s.Removed=true;}
                else {double rad=s.Rotation*Math.PI/180;s.X+=Math.Cos(rad)*s.SourceSpeed*s.Scale;s.Y+=Math.Sin(rad)*s.SourceSpeed*s.Scale;if(s.X<=left||s.X>=right||s.Y<=-2000||s.Y>=600)s.Removed=true;}
            }
            Shots.RemoveAll(s=>s.Removed);
        }
        public static FlashBounds Bounds(BossShot s,double scale){double rad=s.Rotation*Math.PI/180,c=Math.Abs(Math.Cos(rad)),si=Math.Abs(Math.Sin(rad));double hx=(21.525*c+22.125*si)*scale,hy=(21.525*si+22.125*c)*scale;return new FlashBounds{Left=s.X-hx,Right=s.X+hx,Top=s.Y-hy,Bottom=s.Y+hy,Valid=true};}
        public void ResolveHits(OriginalBattle battle,double scale,bool damageEnabled=true){foreach(var s in Shots){var b=Bounds(s,scale*s.VisualScale);var attack=battle.Player.Attack;var m=battle.Player.Motor;
            if(damageEnabled&&b.Intersects(battle.PlayerBody)){battle.ReceiveBossResponseHit(s.TelemetryCast,s.Damage,s.X>m.X?-3:3,false,2,s.X,false,-1,s.GuardFraction>0?BossDamageTuning.GuardMultiplier(battle,s.Damage,s.GuardFraction):s.GuardCostMultiplier);s.Removed=true;continue;}
            if(!s.Kog&&attack.IsUpper&&attack.Active&&s.LastAttackSerial!=attack.Serial&&b.Intersects(battle.PlayerHit)){s.LastAttackSerial=attack.Serial;s.HP-=battle.EffectiveAttack;if(s.HP<=0)s.Removed=true;}
        }Shots.RemoveAll(s=>s.Removed);}
    }
    public static class BossRangedChecks {
        public static ArenaReport Run(BossFanMotion fan,OriginalBattle world=null){var checks=new List<string>();Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            var a=new BossRangedAttack(fan);a.Start(false,800,350,1,.8);for(int i=0;i<51;i++)a.Tick(420,367,0,1300);check(a.Emitted==0,"GOG has no early shot before53");a.Tick(420,367,0,1300);check(a.Emitted==1,"GOG first shot at53");a.Tick(420,367,0,1300);a.Tick(420,367,0,1300);check(a.Emitted==2,"GOG second shot at55");a.Tick(420,367,0,1300);a.Tick(420,367,0,1300);check(a.Emitted==3,"GOG third shot at57");
            foreach(var s in a.Shots)check(s.SourceSpeed>=7&&s.SourceSpeed<=10&&s.HP==200,"GOG source speed and projectile HP");
            var shot=a.Shots[0];double angle=shot.Rotation,oldX=shot.X;for(int i=0;i<4;i++)a.Tick(1200,100,0,1300);check(shot.Rotation==angle&&shot.X<oldX,"GOG aim locks per shot rather than homing");
            var b=BossRangedAttack.Bounds(shot,.8);check(b.Valid&&b.Right>b.Left&&b.Bottom>b.Top,"rotated projectile collision bounds");
            a.Reset();check(a.Shots.Count==0&&a.Emitted==0,"reset clears shots and emission counter");
            a.Start(true,800,350,1,.8);for(int i=0;i<51;i++)a.Tick(420,367,0,1300);check(a.Emitted==0,"KOG has no early fan before53");a.Tick(420,367,0,1300);check(a.Emitted==4&&a.Shots.Count==4,"KOG emits four independent slots at53");
            for(int n=0;n<4;n++){var s=a.Shots[n];var p=fan.frames[0].slots[n];check(Math.Abs(s.X-(800+p.x*.8))<1e-7&&Math.Abs(s.Y-(350+(24.5+p.y)*.8))<1e-7,"KOG slot initial source placement");}
            for(int i=0;i<30;i++)a.Tick(420,367,0,1300);foreach(var s in a.Shots){var p=fan.frames[30].slots[s.Slot];check(Math.Abs(s.X-(800+p.x*.8))<1e-7&&Math.Abs(s.Y-(350+(24.5+p.y)*.8))<1e-7,"KOG source fan motion at31");}
            a.Start(true,800,350,-1,.8);for(int i=0;i<52;i++)a.Tick(420,367,0,1300);check(a.Shots[1].X<800,"KOG mirrored slot placement");for(int i=0;i<100;i++)a.Tick(420,367,0,1300);check(a.Shots.Count==0&&a.Emitted==4,"KOG authored92-frame group expires without repeat");
            if(world!=null){Action reset=()=>{world.Reset();world.ClearEnemies();world.UpdateBounds();a.Reset();};Func<BossShot> contact=()=>new BossShot{X=world.Player.Motor.X+3,Y=(world.PlayerBody.Top+world.PlayerBody.Bottom)/2};
                reset();double hp=world.HP;a.Shots.Add(contact());a.ResolveHits(world,.8);check(world.HP<hp&&a.Shots.Count==0,"GOG projectile hits LOG player and is consumed");check(Math.Abs(hp-world.HP-OriginalStats.IncomingDamage(20,world.Stats.Defense))<1e-7,"LOG defense formula handles trial projectile damage");
                reset();world.Player.Motor.Frame=40;world.Player.Motor.Action=true;world.Player.Motor.Facing=1;world.PlayerDisplay.SetState(40);world.UpdateBounds();hp=world.HP;double sp=world.SP;a.Shots.Add(contact());a.ResolveHits(world,.8);check(world.HP==hp&&world.SP<sp,"front guard spends stamina and preserves HP");
                reset();world.Player.Motor.Frame=40;world.Player.Motor.Action=true;world.Player.Motor.Facing=-1;world.PlayerDisplay.SetState(40);world.UpdateBounds();hp=world.HP;a.Shots.Add(contact());a.ResolveHits(world,.8);check(world.HP<hp,"back-facing guard does not block projectile");
                reset();world.PlayerInvulnerable=30;hp=world.HP;a.Shots.Add(contact());a.ResolveHits(world,.8);check(world.HP==hp&&a.Shots.Count==0,"contact consumes projectile during hit invulnerability without extra damage");
                reset();hp=world.HP;a.Shots.Add(contact());a.ResolveHits(world,.8,false);check(world.HP==hp&&a.Shots.Count==1,"visual-only toggle disables projectile contact damage");
                reset();world.Player.Attack.Kind=AttackKind.UpperRise;world.Player.Attack.Active=true;var target=new BossShot{X=world.Player.Motor.X+100,Y=300,HP=1};world.PlayerHit=BossRangedAttack.Bounds(target,.8);a.Shots.Add(target);a.ResolveHits(world,.8,false);check(a.Shots.Count==0,"LOG upper attack can destroy a GOG projectile");
                reset();var kogTarget=new BossShot{Kog=true,X=world.Player.Motor.X+100,Y=300,HP=1};world.Player.Attack.Kind=AttackKind.UpperRise;world.Player.Attack.Active=true;world.PlayerHit=BossRangedAttack.Bounds(kogTarget,.8);a.Shots.Add(kogTarget);a.ResolveHits(world,.8,false);check(a.Shots.Count==1,"KOG fan does not inherit GOG-only projectile HP destruction");
            }
            return new ArenaReport{passed=true,assertions=checks.Count,checks=checks.ToArray(),scope="KOG fan source transforms, GOG emission/locked aim/source speed/lifecycle and LOG hit/guard/invulnerability adapters. Full Flash callback ordering and original KOG first-slot hit alias are not reproduced."};
        }
    }
}


