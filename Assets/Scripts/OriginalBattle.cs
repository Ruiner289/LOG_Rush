using System;
using System.Collections.Generic;
using System.Linq;
using LogRush.Character;

namespace LogRush.Original {
    // LOG camera_control.PlusDayInit: diffType0=Easy60,1=Normal30,2=Hardcore0.
    public enum OriginalHitDifficulty {Easy=0,Normal=1,Hardcore=2}

    public struct FlashBounds {
        public double Left,Top,Right,Bottom;public bool Valid;
        public bool Intersects(FlashBounds b)=>Valid&&b.Valid&&Right>b.Left&&Left<b.Right&&Bottom>b.Top&&Top<b.Bottom;
        public void Include(double x,double y){if(!Valid){Left=Right=x;Top=Bottom=y;Valid=true;}else{Left=Math.Min(Left,x);Right=Math.Max(Right,x);Top=Math.Min(Top,y);Bottom=Math.Max(Bottom,y);}}
    }
    public sealed class FlashCollision {
        readonly Dictionary<int,Geometry[]> geometry;
        public FlashCollision(GeometryData data){geometry=data.meshes.GroupBy(x=>x.id).ToDictionary(x=>x.Key,x=>x.ToArray());}
        // Flash hitTestObject tests transformed axis-aligned bounds, including invisible dummy clips.
        public FlashBounds Bounds(Clip root,double x,double y,double facing,params string[] path){
            return BoundsMatrix(root,new[]{facing,0,0,1,x,y},path);
        }
        // Flash hitTestPoint(...,true), including invisible dummy geometry.
        public bool Contains(Clip root,double x,double y,double facing,double px,double py,params string[] path){
            var matrix=new[]{facing,0.0,0,1,x,y};var clip=root;
            foreach(var name in path){var item=clip.Children.Values.FirstOrDefault(c=>c.Name==name);if(item?.Child==null)return false;matrix=CharacterPlayer.Multiply(matrix,item.Matrix);clip=item.Child;}
            return ContainsClip(clip,matrix,px,py);
        }
        bool ContainsClip(Clip clip,double[] matrix,double px,double py){foreach(var item in clip.Children.Values){var m=CharacterPlayer.Multiply(matrix,item.Matrix);if(item.Child!=null){if(ContainsClip(item.Child,m,px,py))return true;continue;}
            Geometry[] variants;if(!geometry.TryGetValue(item.Id,out variants))continue;var mesh=variants.OrderBy(v=>Math.Abs((long)Math.Max(0,v.ratio)-Math.Max(0,item.Ratio))).First();
            double det=m[0]*m[3]-m[1]*m[2];if(Math.Abs(det)<1e-12)continue;double dx=px-m[4],dy=py-m[5],lx=(m[3]*dx-m[2]*dy)/det,ly=(-m[1]*dx+m[0]*dy)/det;
            for(int i=0;i+2<mesh.indices.Length;i+=3){int ai=mesh.indices[i]*2,bi=mesh.indices[i+1]*2,ci=mesh.indices[i+2]*2;double ax=mesh.vertices[ai],ay=mesh.vertices[ai+1],bx=mesh.vertices[bi],by=mesh.vertices[bi+1],cx=mesh.vertices[ci],cy=mesh.vertices[ci+1];
                double area=(bx-ax)*(cy-ay)-(by-ay)*(cx-ax);if(Math.Abs(area)<1e-12)continue;double a=(bx-ax)*(ly-ay)-(by-ay)*(lx-ax),b=(cx-bx)*(ly-by)-(cy-by)*(lx-bx),c=(ax-cx)*(ly-cy)-(ay-cy)*(lx-cx);if(a>=-1e-8&&b>=-1e-8&&c>=-1e-8||a<=1e-8&&b<=1e-8&&c<=1e-8)return true;}
        }return false;}
        public FlashBounds BoundsMatrix(Clip root,double[] matrix,params string[] path){var clip=root;
            foreach(var name in path){var item=clip.Children.Values.FirstOrDefault(c=>c.Name==name);if(item==null||item.Child==null)return new FlashBounds();matrix=CharacterPlayer.Multiply(matrix,item.Matrix);clip=item.Child;}
            var bounds=new FlashBounds();Collect(clip,matrix,ref bounds);return bounds;
        }
        void Collect(Clip clip,double[] matrix,ref FlashBounds bounds){foreach(var item in clip.Children.Values){var m=CharacterPlayer.Multiply(matrix,item.Matrix);if(item.Child!=null){Collect(item.Child,m,ref bounds);continue;}Geometry[] variants;if(!geometry.TryGetValue(item.Id,out variants))continue;Geometry mesh=variants.OrderBy(x=>Math.Abs((long)Math.Max(0,x.ratio)-Math.Max(0,item.Ratio))).First();
            for(int i=0;i<mesh.vertices.Length;i+=2){double x=mesh.vertices[i],y=mesh.vertices[i+1];bounds.Include(m[0]*x+m[2]*y+m[4],m[1]*x+m[3]*y+m[5]);}
        }}
    }
    public sealed class OriginalGoblin {
        public double X,Y,Speed,JumpSpeed,MaxHP,HP,MoveSpeed,Facing=1,AI;public int State=1,Recover=-1,HitReduction;
        public bool Airborne,Dead;public readonly bool[] HitFlags=new bool[16];
        public OriginalGoblin(Random random,double x,double floor,double foot){X=x;Y=floor-foot-.25;MoveSpeed=1.1+FlashMath.Round(random.NextDouble()*3)/10;MaxHP=HP=45+FlashMath.Round(random.NextDouble()*5);AI=random.NextDouble()*60;}
    }
    public sealed class GoblinActor {
        public OriginalGoblin Model;public CharacterPlayer Display;public FlashBounds Body,Hit;
    }
    public sealed class BattleEffect {
        public bool BehindPlayer;public CharacterPlayer Display;public double X,Y,Facing=1,Scale=1,Rotation,StretchX=1,StretchY=1;public int Age,Life;
    }
    public sealed class BattleCancelEcho {public CharacterPlayer Pose;public double X,Y,Facing;}
    public sealed class BattleMagicShot {public OriginalMagicShot Model;public CharacterPlayer Display;}
    public sealed class BattleArrow {public OriginalArrow Model;public CharacterPlayer Display;}
    public sealed class BattleParticle {
        public CharacterPlayer Display;public double X,Y,Scale,DrawScale,SpeedX,SpeedY,Gravity,Rotation;public int Age,SettledAge;public bool Spark,Magic,Settled,Initialised;
    }
    public sealed class BattleEvent {
        public string Kind,Sound;public double X,Y,Damage,SpeedX,SpeedY;public bool Critical;
    }
    // Daytime, unbuffed mob_goble basic-combat path. No new armor, passive, elemental or skill rules.
    public sealed partial class OriginalBattle {
        public Action<string,double,double,bool,bool,bool> BossResponseContact;
        public bool ReceiveBossResponseHit(string cast,double raw,double knock,bool down=false,double lift=2,double sourceX=double.NaN,bool ignoreGuard=false,int repeat=-1,double guardMultiplier=1){
            double hp=HP,sp=SP;bool alreadyDead=PlayerDead;bool guardAttempt=Player.Motor.Frame==40||Player.DashGuardReady;
            bool accepted=ReceivePlayerHit(raw,knock,down,lift,sourceX,ignoreGuard,repeat,guardMultiplier);
            if(!alreadyDead&&cast!=null&&BossResponseContact!=null){bool guarded=accepted&&HP==hp&&SP<sp;try{BossResponseContact(cast,Math.Max(0,hp-HP),guarded?Math.Max(0,sp-SP):0,accepted,guarded,accepted&&!guarded&&guardAttempt);}catch{}}
            return accepted;
        }

        readonly OriginalCatalog catalog;readonly TimelineData timelines;Random random;Random visualRandom;Random feedbackRandom;
        public readonly OriginalHitFeedback HitFeedback=new OriginalHitFeedback();public Func<double> HitFeedbackRandom01;
        public readonly OriginalController Player;public readonly CharacterPlayer PlayerDisplay;public readonly FlashCollision Collision;
        readonly List<GoblinActor> enemies=new List<GoblinActor>();GoblinActor selected;
        public IReadOnlyList<GoblinActor> Enemies=>enemies;
        public OriginalGoblin Enemy=>selected.Model;public CharacterPlayer EnemyDisplay=>selected.Display;
        public int LivingEnemyCount=>enemies.Count(e=>!e.Model.Dead);
        public bool AllEnemiesDefeated=>LivingEnemyCount==0;
        public readonly List<BattleEffect> Effects=new List<BattleEffect>();public readonly List<BattleEvent> Events=new List<BattleEvent>();
        public readonly List<BattleMagicShot> MagicShots=new List<BattleMagicShot>();
        public readonly List<BattleArrow> Arrows=new List<BattleArrow>();
        public readonly List<BattleParticle> Particles=new List<BattleParticle>();
        public OriginalStats Stats;public OriginalRecord Weapon;public double HP,SP;public int PlayerInvulnerable,PlayerStun,SlowTicks,Tick,Defeats;
        public double PowerGauge {get=>Player.PowerGauge;set=>Player.PowerGauge=value;}
        public double EffectiveAttack=>Player.Boost.ModifiersThisTick&&Weapon._wpname=="jurm4"?FlashMath.Round(Stats.Attack*1.5):Stats.Attack;
        public double EffectiveAttackSpeed=>Stats.AttackSpeed+(Player.Boost.ModifiersThisTick?5:0);
        public double EffectiveCritical=>Stats.Critical*(Player.Boost.ModifiersThisTick?2:1);
        public double EffectiveMaxSP=>Stats.HitFeedbackSet7&&Player.Boost.ModifiersThisTick?666:Stats.MaxSP;
        public OriginalHitDifficulty HitDifficulty=OriginalHitDifficulty.Normal;
        public int PostHitInvulnerabilityTicks=>HitDifficulty==OriginalHitDifficulty.Hardcore?0:HitDifficulty==OriginalHitDifficulty.Easy?60:30;
        public double PlayerOpacity=1;public bool HitBlinkEnabled=true;public int PlayerHitSerial{get;private set;}
        public bool PlayerDead=>HP<=0;public bool EnemyPassive;public int BaseLevel=1;int lastSwingFrame;bool wasAttack;
        public int SlowRate=30;public double StepSeconds=>SlowTicks>0?1.0/SlowRate:1.0/60;
        public bool CounterReady=>!PlayerDead&&Player.Motor.Frame==40&&(PlayerDisplay.Root.Named("guard")?.Frame??1)>=4;
        public bool PlayerHitActive=>Player.Attack.Active&&(Player.Attack.Kind==AttackKind.Charge?Player.Attack.Frame==11:Player.Attack.IsDive?Player.Attack.Kind!=AttackKind.DiveWindup&&Player.Attack.Frame==1:Player.Attack.Kind==AttackKind.SpinLoop?Player.Attack.Frame>=2:Player.Attack.Kind==AttackKind.UpperRise?new[]{1,4,7,10}.Contains(Player.Attack.Frame):Player.Attack.Kind==AttackKind.Dash?Player.Attack.Frame>=2&&Player.Attack.Frame<=19:Player.Attack.Kind==AttackKind.Air?Player.Attack.Frame==2:Player.Attack.Kind==AttackKind.Counter||Player.Attack.Kind==AttackKind.Thrust?Player.Attack.Frame==4:new[]{3,8,13,21}.Contains(Player.Attack.Frame));
        public FlashBounds PlayerBody,PlayerHit,EnemyBody,EnemyHit;
        public OriginalBattle(OriginalCatalog catalog,TimelineData timelines,GeometryData geometry,FlatOriginalMap map,int seed=211){
            this.catalog=catalog;this.timelines=timelines;Reseed(seed);Player=new OriginalController(catalog,map);Player.DashContactResponse=ApplyDashContactResponse;Player.DiveEnemyProbe=DiveEnemyContact;PlayerDisplay=new CharacterPlayer(timelines);selected=new GoblinActor{Display=new CharacterPlayer(timelines,3537)};Collision=new FlashCollision(geometry);var foot=Collision.Bounds(PlayerDisplay.Root,0,0,1,"dummy");if(foot.Valid)Player.DiveFootOffset=foot.Bottom;
        }
        public void Equip(OriginalStats stats,OriginalRecord weapon){Stats=stats;Weapon=weapon;Player.StaminaRegen=stats.CrusaderSet?1.5:1;Player.WeaponAttackSpeed=weapon._as;Player.Motor.MaxSpeed=stats.MoveSpeed;Player.Motor.RushFree=stats.FreeRush;Player.UpperWeaponBonus=weapon._olch;Player.SpinWeaponBonus=weapon._bing;Player.WeaponRw3=weapon._wpname=="rw3";Player.WeaponRw4=weapon._wpname=="rw4";Player.ExtraUpperUse=stats.ExtraAirSkill;BeamPiercesEnemies=stats.PiercesMagicBeam;HitFeedback.HealOnChange=stats.HitFeedbackHeal;HitFeedback.Set7=stats.HitFeedbackSet7;HitFeedback.WeaponRw8=weapon._wpname=="rw8";PlayerDisplay.SetWeapon(weapon._wpname);HP=Math.Min(HP,stats.MaxHP);SP=Math.Min(SP,stats.MaxSP);}
        public BattleCancelEcho CancelEcho;public int VisualEpoch;
        public void Reset(){PlayerHitSerial++;VisualEpoch++;CancelEcho=null;HitFeedback.Reset();HitFeedback.Boosted=false;Player.Reset();PlayerDisplay.Reset();HP=Stats.MaxHP;SP=Stats.MaxSP;Tick=SlowTicks=PlayerInvulnerable=PlayerStun=Defeats=0;PlayerOpacity=1;Effects.Clear();Particles.Clear();Arrows.Clear();MagicShots.Clear();ClearMagic2();MagicPillars.Clear();SlowRate=30;Events.Clear();wasAttack=false;lastSwingFrame=0;Spawn();}
        public void Reseed(int seed){random=new Random(seed);visualRandom=new Random(seed^0x5ef17);feedbackRandom=new Random(seed^0x1a2b3c4d);HitFeedbackRandom01=feedbackRandom.NextDouble;}
        public void Spawn(){SpawnGroup(new[]{500.0});}
        public void SpawnGroup(double[] positions){BossTarget=null;enemies.Clear();foreach(double x in positions){var actor=new GoblinActor{Display=new CharacterPlayer(timelines,3537)};var dummy=Collision.Bounds(actor.Display.Root,0,0,1,"dummy");actor.Model=new OriginalGoblin(random,x,400,dummy.Bottom);enemies.Add(actor);}SelectNearest();}
        public void ClearEnemies(){BossTarget=null;foreach(var e in enemies){e.Model.Dead=true;e.Model.HP=0;}enemies.Clear();}
        public void BeginArena(double[] positions){PlayerHitSerial++;VisualEpoch++;CancelEcho=null;double gauge=PowerGauge;Player.Reset(true);PowerGauge=gauge;PlayerDisplay.Reset();SlowTicks=PlayerInvulnerable=PlayerStun=0;PlayerOpacity=1;Effects.Clear();Particles.Clear();Arrows.Clear();MagicShots.Clear();ClearMagic2();MagicPillars.Clear();SlowRate=30;Events.Clear();lastSwingFrame=0;SpawnGroup(positions);}
        public void SelectNearest(){if(enemies.Count>0)selected=enemies.Where(e=>!e.Model.Dead).OrderBy(e=>Math.Abs(e.Model.X-Player.Motor.X)).FirstOrDefault()??enemies[0];}
        public void Step(int direction,bool jump,bool guard,bool attack,bool jumpReleased=false,bool crouchHeld=false,bool thrust=false,bool attackHeld=false,bool upper=false,bool spin=false,bool bowHeld=false,bool bowCancel=false,bool boostHeld=false){
            HP=Math.Min(HP,Stats.MaxHP);Tick++;CancelEcho=null;Events.Clear();if(SlowTicks>0)SlowTicks--;if(SlowTicks==0)SlowRate=30;
            if(PlayerInvulnerable>0){PlayerInvulnerable--;if(HitBlinkEnabled&&(PostHitInvulnerabilityTicks-PlayerInvulnerable)%2==0)PlayerOpacity=PlayerOpacity==0?1:0;if(!HitBlinkEnabled)PlayerOpacity=1;}else PlayerOpacity=1;
            if(Player.Motor.GuardImpactTicks>0)Player.Motor.GuardImpactTicks--;
            for(int i=Effects.Count-1;i>=0;i--){var e=Effects[i];e.Age++;e.Display.Root.Tick();if(e.Age>=e.Life)Effects.RemoveAt(i);}
            TickMagicPillars();TickParticles();TickArrows();TickMagicShots();Player.Magic.Level=Player.Magic.BaseLevel+Weapon._magong;Player.Magic.BeginTick(Player.Motor);Player.Magic2.BeginTick(Player.Motor);Player.Magic3.BeginTick(Player.Motor,Player.Map,Player.Magic.Level);Player.Boost.MagicNumber=Player.Magic.Active?1:Player.Magic3.Active?3:Player.Magic2.Number;
            Player.Boost.Frozen=Player.Recovery.Frozen;double powerBefore=PowerGauge;Player.Boost.Step(boostHeld,!PlayerDead,Player.Motor.Frame,Stats.HitFeedbackSet7,Stats.MaxSP,ref powerBefore,ref SP);PowerGauge=powerBefore;Player.Bow.Boosted=Player.Boost.Active;
            if(Player.Boost.ReleaseRequestedThisTick){Player.Motor.Combat=0;double magicPower=PowerGauge;if(!Player.Magic2.Active&&!Player.Magic3.Active&&(Player.Magic3.TryStart(Player.Motor,direction,crouchHeld,Player.Magic.BaseLevel,ref magicPower)||Player.Magic2.TryStart(Player.Motor,direction,Player.Magic.BaseLevel,ref magicPower)||Player.Magic.TryStart(Player.Motor,direction,crouchHeld,ref magicPower))){Player.Attack.Cancel();Player.Recovery.GuardCancel();Player.Motor.SpinFreeze=Player.Motor.UpperWindup=false;Player.Boost.MagicNumber=Player.Magic3.Active?3:Player.Magic2.Active?2:1;}PowerGauge=magicPower;}
            if(Player.Boost.StartedThisTick){AddEffect(739,Player.Motor.X,Player.Motor.Y,null,visualRandom.NextDouble()*360);Effects[Effects.Count-1].Scale=1.4;Events.Add(new BattleEvent{Kind="boost-start",Sound="boost",X=Player.Motor.X,Y=Player.Motor.Y});}
            if(Player.Boost.EndedThisTick)Events.Add(new BattleEvent{Kind="boost-end",X=Player.Motor.X,Y=Player.Motor.Y});
            if(PlayerDead&&Player.Recovery.Phase!=RecoveryPhase.Launched&&Player.Recovery.Phase!=RecoveryPhase.Down)Player.Recovery.Hit(false,true,-3*Player.Motor.Facing,2,false);
            {if(!Player.Recovery.Active&&PlayerStun>0&&--PlayerStun==0){Player.Motor.Action=Player.Motor.AirAction=false;Player.Motor.Frame=Player.Motor.Airborne?70:50;}
                if(Player.Motor.Frame==40)Player.Motor.GuardPoseFrame=PlayerDisplay.Root.Named("guard")?.Frame??1;
                Player.Step(PlayerDead?0:direction,jump,guard,attack,EffectiveAttackSpeed,jumpReleased,crouchHeld,SP,EffectiveMaxSP,!PlayerDead,thrust,attackHeld,upper,spin,bowHeld,bowCancel);SP=Player.Stamina;
                if(Player.Cancels.VisualRequested){var c=Player.Cancels;CancelEcho=new BattleCancelEcho{Pose=PlayerDisplay.Snapshot(),X=c.VisualX,Y=c.VisualY,Facing=c.VisualFacing};}
                if(Player.Cancels.LinkTarget!=null)Events.Add(new BattleEvent{Kind="cancel-link",Damage=Player.CancelCostThisTick,X=Player.Motor.X,Y=Player.Motor.Y});
                var recovery=Player.Recovery;
                PlayerDisplay.SetBowType(Player.Bow.Type);
                PlayerDisplay.Step(Player.Motor.Frame,Player.Attack.Frame,Player.Motor.JumpSpeed,Player.Attack.VisualMode,Player.Motor.CrouchFrame,recovery.Active?recovery.PoseFrame:0,recovery.Phase==RecoveryPhase.AirHit);
                if(Player.Magic.Active||Player.Magic.AirFinishedThisTick)PlayerDisplay.ApplyMagic(Player.Magic.Frame,Player.Magic.Air);
                foreach(var shot in Player.Magic.Shots)MagicShots.Add(new BattleMagicShot{Model=shot,Display=new CharacterPlayer(timelines,526)});
                if(Player.Magic.FireSoundThisTick){var shot=Player.Magic.Shots[0];AddEffect(524,shot.X,shot.Y,null);Effects[Effects.Count-1].Facing=Player.Motor.Facing;Events.Add(new BattleEvent{Kind="magic1-fire",Sound="magic1-fire",X=shot.X,Y=shot.Y});}
                TickMagic2();TickMagic3();var bow=Player.Bow;
                if(bow.Active)PlayerDisplay.ApplyBow(bow.Frame,bow.LegState,bow.LegFrame,bow.Angle,bow.OffsetX,bow.OffsetY);
                if(bow.DrawSoundThisTick)Events.Add(new BattleEvent{Kind="bow-draw",Sound="bow-draw"});
                if(bow.FiredThisTick){Arrows.Add(new BattleArrow{Model=new OriginalArrow{StageRight=Player.Map is FlatOriginalMap wide&&wide.Right>800?wide.Right+55:800,X=bow.ShotX,Y=bow.ShotY,Angle=bow.ShotAngle,Speed=bow.ShotSpeed,Scale=bow.ShotScale},Display=new CharacterPlayer(timelines,422)});Events.Add(new BattleEvent{Kind="bow-fire",Sound="bow-fire"});}
                if(Player.Motor.Frame==190&&(PlayerDisplay.Root.Named("p_rush")?.Frame??0)==1)Events.Add(new BattleEvent{Kind="rush",Sound="rush",X=Player.Motor.X,Y=Player.Motor.Y});
                if(Player.Attack.Active&&Player.Attack.Kind==AttackKind.Charge&&Player.Attack.EnteredFrame){var a=Player.Attack;var m=Player.Motor;if(a.Frame==9){AddEffect(1012,a.BurstX-12*m.Facing,a.BurstY+30,null);Effects[Effects.Count-1].Facing=m.Facing;Effects[Effects.Count-1].StretchX=1.5;AddEffect(1039,a.BurstX-12*m.Facing,a.BurstY,null);Effects[Effects.Count-1].Facing=m.Facing;Events.Add(new BattleEvent{Kind="charge-burst",Sound="charge",X=m.X,Y=m.Y});}else if(a.Frame==11)Events.Add(new BattleEvent{Kind="charge-stab",Sound="charge-stab",X=m.X,Y=m.Y});}
                if(Player.Attack.Active&&Player.Attack.IsDive){var a=Player.Attack;var m=Player.Motor;if(a.Kind==AttackKind.DiveImpact)ResizeDiveImpact();if(a.EnteredFrame&&a.Frame==1){if(a.Kind==AttackKind.DiveWindup)Events.Add(new BattleEvent{Kind="dive-swing",Sound="swing1"});else if(a.Kind==AttackKind.DiveImpact){bool heavy=a.DiveHeight>=100;Events.Add(new BattleEvent{Kind="dive-land",Sound=heavy?"dive-heavy":"dive-land",X=m.X,Y=m.Y});if(heavy){AddEffect(646,m.X+45*m.Facing,m.Y+33,null);Effects[Effects.Count-1].Scale=Math.Min(1.75,.5+a.DiveHeight/500);}AddEffect(641,m.X+35*m.Facing,m.Y-a.DiveHeight+25,null);var trail=Effects[Effects.Count-1];trail.Facing=m.Facing;var bounds=Collision.Bounds(trail.Display.Root,0,0,1);trail.StretchY=bounds.Bottom>bounds.Top?a.DiveHeight/(bounds.Bottom-bounds.Top):1;for(int i=0;i<2;i++){AddEffect(1012,m.X+(i==0?35:45)*m.Facing,m.Y+30,null);var e=Effects[Effects.Count-1];e.Scale=.9;e.StretchX=1.2/.9;e.Facing=i==0?m.Facing:-m.Facing;}}}}
                if(Player.Attack.Active&&Player.Attack.IsSpin&&Player.Attack.EnteredFrame){var a=Player.Attack;if(a.Kind==AttackKind.SpinGround&&a.Frame==8)Events.Add(new BattleEvent{Kind="spin-launch",Sound="step"});if(a.SpinSoundThisTick)Events.Add(new BattleEvent{Kind="spin-swing",Sound=Weapon._wpname=="beam1"||Weapon._wpname=="beam2"||Weapon._wpname=="beam3"?"spin-beam":Weapon._as>=8?"swing2":"dash"});}
                if(Player.Attack.Active&&Player.Attack.IsUpper&&Player.Attack.EnteredFrame){var a=Player.Attack;var m=Player.Motor;if(a.Frame==4&&a.Kind!=AttackKind.UpperRise)Events.Add(new BattleEvent{Kind="upper-swing",Sound="upper",X=m.X,Y=m.Y});if(a.Kind==AttackKind.UpperRise&&a.Frame==1){AddEffect(719,m.X+30*m.Facing,m.Y-50,null);Effects[Effects.Count-1].Facing=m.Facing;}if(a.Kind==AttackKind.UpperGround&&a.Frame==6){AddEffect(1012,m.X+25*m.Facing,m.Y+25,null);var e=Effects[Effects.Count-1];e.Scale=.9;e.Facing=m.Facing;AddEffect(1012,m.X+35*m.Facing,m.Y+25,null);e=Effects[Effects.Count-1];e.Scale=.9;e.Facing=-m.Facing;}}
                if(Player.Motor.DashRecoil)PlayerDisplay.Root.Named("jumped")?.Go(120);
                if(Player.Attack.Kind==AttackKind.Dash&&Player.Attack.EnteredFrame&&Player.Attack.Frame==1){var m=Player.Motor;Events.Add(new BattleEvent{Kind="dash",Sound="dash",X=m.X,Y=m.Y});AddEffect(1012,m.X-12*m.Facing,m.Y+30,null);Effects[Effects.Count-1].Facing=m.Facing;Effects[Effects.Count-1].StretchX=1.5;}
                if(recovery.EscapedThisTick){AddEffect(1001,recovery.EscapeX,recovery.EscapeY,null);Events.Add(new BattleEvent{Kind="escape",Sound="escape",X=recovery.EscapeX,Y=recovery.EscapeY});}
                if(Player.Motor.RollStartedThisTick)Events.Add(new BattleEvent{Kind="roll",Sound="roll",X=Player.Motor.X,Y=Player.Motor.Y});
                if(Player.Motor.DustThisTick){var m=Player.Motor;AddEffect(1012,m.DustX,m.DustY,null);Effects[Effects.Count-1].Facing=m.DustFacing;}
                if(Player.Attack.Active&&Player.Attack.Kind==AttackKind.Thrust&&Player.Attack.Frame==4&&Player.Attack.EnteredFrame){var m=Player.Motor;AddEffect(1012,m.X-12*m.Facing,m.Y+30,null);Effects[Effects.Count-1].Facing=m.Facing;Effects[Effects.Count-1].StretchX=1.5;}
                if(PlayerStun>0&&Player.Motor.Airborne){var airborne=PlayerDisplay.Root.Named("jumped");airborne?.Go(30);}
            }
            foreach(var actor in enemies){selected=actor;if(!Enemy.Dead)EnemyStep();UpdateBounds();if(!PlayerDead&&!Enemy.Dead){HitPlayer();HitEnemy();HitArrow();HitMagic();HitMagic2();HitMagic3();}if(IsBoss(actor))BossAfterCombat();if(!PlayerDead&&!Enemy.Dead)SeparateBodies();
                if(!Player.Attack.Active||Player.Attack.Kind!=AttackKind.Ground)Array.Clear(Enemy.HitFlags,0,4);
                if(!Player.Attack.Active||Player.Attack.Kind!=AttackKind.Air||Player.Attack.Frame!=2)Enemy.HitFlags[4]=false;
                if(!Player.Attack.Active||Player.Attack.Kind!=AttackKind.Counter||Player.Attack.Frame!=4)Enemy.HitFlags[5]=false;if(!Player.Attack.Active||Player.Attack.Kind!=AttackKind.Thrust||Player.Attack.Frame!=4)Enemy.HitFlags[6]=false;if(!Player.Attack.Active||Player.Attack.Kind!=AttackKind.Dash||Player.Attack.Frame<2||Player.Attack.Frame>19)Enemy.HitFlags[7]=false;if(!Player.Attack.Active||Player.Attack.Kind!=AttackKind.UpperRise)Array.Clear(Enemy.HitFlags,8,4);if(!Player.Attack.Active||Player.Attack.Kind!=AttackKind.SpinLoop||Player.Attack.Frame<2)Enemy.HitFlags[12]=false;if(!Player.Attack.Active||Player.Attack.Kind!=AttackKind.Charge||Player.Attack.Frame!=11)Enemy.HitFlags[15]=false;}
            Player.Motor.ConstrainSides(Player.Map);SelectNearest();UpdateBounds();
            if(!Player.Attack.Active)lastSwingFrame=0;
            else {int stamp=100*(int)Player.Attack.Kind+Player.Attack.Frame;if(stamp!=lastSwingFrame){lastSwingFrame=stamp;int f=Player.Attack.Frame;string sound=Player.Attack.Kind==AttackKind.Air?(f==2?"swing3":null):Player.Attack.Kind==AttackKind.Counter?null:Player.Attack.Kind==AttackKind.Thrust?(f==3?"swing2":null):Player.Attack.Kind==AttackKind.Dash||Player.Attack.IsUpper||Player.Attack.IsSpin||Player.Attack.IsDive||Player.Attack.Kind==AttackKind.Charge?null:f==3?"swing3":f==8?"swing2":f==13?"swing1":f==21?"swing4":null;if(sound!=null)Events.Add(new BattleEvent{Kind="swing",Sound=sound});}}
            HitFeedback.SuppressPowerGain=BossTarget!=null;HitFeedback.Boosted=Player.Boost.Active;double power=PowerGauge;HitFeedback.Observe(Player.Motor.Frame,ref power,ref HP,HitFeedbackRandom01);PowerGauge=power;if(HitFeedback.LastChanges>0)Events.Add(new BattleEvent{Kind="hit-feedback",Damage=HitFeedback.LastGain,X=Player.Motor.X,Y=Player.Motor.Y});
            wasAttack=Player.Attack.Active;
        }
        void TickMagicShots(){// Source camera forward splice deliberately skips the shifted next item on removal.
            for(int i=0;i<MagicShots.Count;i++){var a=MagicShots[i];a.Model.Tick(Player.Map);if(a.Model.WallThisTick){AddEffect(1152,a.Model.X,a.Model.Y,null);Effects[Effects.Count-1].Scale=1;}if(a.Model.Removed)MagicShots.RemoveAt(i);}
        }
        public FlashBounds MagicBounds(BattleMagicShot shot){var m=shot.Model;return Collision.BoundsMatrix(shot.Display.Root,new[]{m.Scale,0.0,0,m.Scale,m.X,m.Y},"hit");}
        void HitMagic(){for(int i=0;i<MagicShots.Count;i++){var a=MagicShots[i];if(!MagicBounds(a).Intersects(EnemyBody))continue;double raw=OriginalMagic1.Damage(EffectiveAttack,Weapon._edmg,Player.Magic.Level,Weapon._hitef=="hit2"),knock=4;double chance=EffectiveCritical*((Enemy.X>Player.Motor.X&&Enemy.Facing==-1||Enemy.X<=Player.Motor.X&&Enemy.Facing==1)?2:1);bool crit=chance>random.NextDouble()*70;if(crit){raw*=1.5;knock*=1.2;}double damage=OriginalStats.IncomingDamage(raw,0);SlowTicks=crit?8:4;Enemy.HP=Math.Max(0,Enemy.HP-damage);HitFeedback.MobRatio=Enemy.HP/Enemy.MaxHP;Enemy.JumpSpeed=1;Enemy.State=30;Enemy.Recover=30;Enemy.Speed=(Enemy.X>Player.Motor.X?1:-1)*knock;EnemyDisplay.SetState(30);AddEffect(1152,a.Model.X,a.Model.Y,null);Effects[Effects.Count-1].Scale=1;AddEffect(496,a.Model.X,a.Model.Y,null);Effects[Effects.Count-1].Facing=Enemy.X<Player.Motor.X?-1:1;AddEffect(739,a.Model.X,a.Model.Y,null,visualRandom.NextDouble()*360);for(int n=0;n<7;n++)AddMagicParticle(a.Model.X,a.Model.Y);Events.Add(new BattleEvent{Kind="enemy-hit",Sound="cut2",X=Enemy.X,Y=Enemy.Y-25,Damage=damage,Critical=crit});a.Model.Removed=true;MagicShots.RemoveAt(i);if(Enemy.HP<=0){Enemy.Dead=true;Enemy.State=70;EnemyDisplay.SetState(70);Defeats++;AddEffect(1152,Enemy.X,Enemy.Y,null);Events.Add(new BattleEvent{Kind="enemy-die",X=Enemy.X,Y=Enemy.Y,SpeedX=Enemy.Speed,SpeedY=Enemy.JumpSpeed});}break;}}
        void AddMagicParticle(double x,double y){visualRandom.NextDouble();double xs=-Math.Floor(visualRandom.NextDouble()*30)/2.5,ys=Math.Floor(visualRandom.NextDouble()*10)-4;visualRandom.NextDouble();visualRandom.NextDouble();Particles.Add(new BattleParticle{Display=new CharacterPlayer(timelines,498),Magic=true,X=x,Y=y,Scale=.8,DrawScale=.8,SpeedX=xs,SpeedY=ys,Gravity=.8/2.5});}
        void TickArrows(){for(int i=Arrows.Count-1;i>=0;i--){var a=Arrows[i];if(!a.Model.Visible)a.Model.BowType=Player.Bow.Type;a.Model.Tick(Player.Map);if(a.Model.WallThisTick)Events.Add(new BattleEvent{Kind="arrow-wall",Sound="arrow-wall"});a.Display.SetState(a.Model.Frame);if(a.Model.Removed)Arrows.RemoveAt(i);}}
        public FlashBounds ArrowBounds(BattleArrow a){var m=a.Model;double r=m.Rotation*Math.PI/180,c=Math.Cos(r),s=Math.Sin(r);var item=a.Display.Root.Children.Values.FirstOrDefault(x=>x.Name=="hit");if(item==null)return new FlashBounds();double size=.0661773681640625,h=m.HitRotation*Math.PI/180,ch=Math.Cos(h),sh=Math.Sin(h);item.Matrix=new[]{ch*size,sh*size,-sh*size,ch*size,-12.15,-.25};return Collision.BoundsMatrix(a.Display.Root,new[]{c*m.Scale,s*m.Scale,-s*m.Scale,c*m.Scale,m.X,m.Y},"hit");}
        void HitArrow(){foreach(var a in Arrows){var m=a.Model;if(!m.Visible||m.Frame!=1||m.Speed<10||!ArrowBounds(a).Intersects(EnemyBody))continue;
            Player.Cancels.ConfirmHit();double raw=IsBoss(selected)?EffectiveAttack*(.45+.05*(BaseLevel+Weapon._base))/(Player.Bow.Type>=5?4:1):Player.Bow.DamageLevel*5,knock=1;double chance=EffectiveCritical*((Enemy.X>Player.Motor.X&&Enemy.Facing==-1||Enemy.X<=Player.Motor.X&&Enemy.Facing==1)?2:1);bool crit=chance>random.NextDouble()*75;if(crit){raw*=1.5;knock*=1.3;}SlowTicks=crit?5:2;
            double damage=OriginalStats.IncomingDamage(raw,20);if(IsBoss(selected))bossMentalDamage+=Math.Min(damage,Enemy.HP)*.5;Enemy.HP=Math.Max(0,Enemy.HP-damage);HitFeedback.MobRatio=Enemy.HP/Enemy.MaxHP;Enemy.JumpSpeed=0;Enemy.State=Enemy.Airborne?30:20;Enemy.Recover=Math.Max(1,30-Enemy.HitReduction);Enemy.HitReduction++;Enemy.Speed=(Enemy.X>Player.Motor.X?1:-1)*knock;EnemyDisplay.SetState(Enemy.State);
            double dx=Enemy.X-Player.Motor.X,dy=Enemy.Y-Player.Motor.Y,r=Math.Atan2(dy,dx),fx=Player.Motor.X+Math.Cos(r)*Math.Abs(dx/1.5),fy=Player.Motor.Y+Math.Sin(r)*Math.Abs(dy/1.5);for(int i=0;i<2;i++)AddParticle(false,Enemy.X,Enemy.Y);AddEffect(668,fx,fy,"hit3",r*180/Math.PI);if(crit)AddEffect(1057,fx,fy,null,visualRandom.NextDouble()*360);
            Events.Add(new BattleEvent{Kind="enemy-hit",Sound="cut2",X=Enemy.X,Y=Enemy.Y-25,Damage=damage,Critical=crit});m.Hit();a.Display.SetState(2);
            if(Enemy.HP<=0){Enemy.Dead=true;Enemy.State=70;EnemyDisplay.SetState(70);Defeats++;AddEffect(1152,Enemy.X,Enemy.Y,null);Events.Add(new BattleEvent{Kind="enemy-die",X=Enemy.X,Y=Enemy.Y,SpeedX=Enemy.Speed,SpeedY=Enemy.JumpSpeed});}break;
        }}
        void EnemyStep(){if(IsBoss(selected)){BossBeforeCombat();return;}var e=Enemy;e.X=Math.Max(28,Math.Min(772,e.X));e.X+=e.Speed;e.Y-=e.JumpSpeed;
            if(e.State==1){if(++e.AI>=60){e.AI=0;int choice=(int)FlashMath.Round(random.NextDouble()*2);if(choice!=1||Math.Abs(e.X-Player.Motor.X)<=300)e.State=10;}}
            else if(e.State==10){e.AI++;e.Speed=-e.MoveSpeed*e.Facing;if(e.AI>=60){e.AI=0;e.Facing=e.X>Player.Motor.X?1:-1;}
                if(!EnemyPassive&&!PlayerDead&&Math.Abs(e.X-Player.Motor.X)<=75){e.Facing=e.X>Player.Motor.X?1:-1;e.State=60;}}
            else if(!e.Airborne){e.Speed+=e.Speed>0?-.2:.2;if(e.Speed<=.3&&e.Speed>=-.3)e.Speed=0;}
            EnemyDisplay.TickState(e.State);
            if(e.State==60){e.HitReduction=0;var a=EnemyDisplay.Root.Named("A1");if(a!=null&&a.Frame>=69){e.State=10;EnemyDisplay.SetState(10);}}
            if(!e.Airborne&&e.Recover>=0&&--e.Recover==0){if(e.State==40){e.State=50;e.Recover=Math.Max(1,20-e.HitReduction);}else e.State=1;EnemyDisplay.SetState(e.State);}
            var local=Collision.Bounds(EnemyDisplay.Root,0,0,1,"dummy");
            if(!Player.Map.Point(e.X,e.Y+local.Bottom+2))e.Airborne=true;if(e.Airborne)e.JumpSpeed-=.3;
            for(int i=0;i<20;i++){if(Player.Map.Point(e.X+local.Right,e.Y)){e.X-=.25;if(e.State!=10&&e.Speed>0)e.Speed*=-1;}else if(Player.Map.Point(e.X+local.Left,e.Y)){e.X+=.25;if(e.State!=10&&e.Speed<0)e.Speed*=-1;}else break;}
            for(int i=0;i<20;i++){if(Player.Map.Point(e.X,e.Y+local.Bottom)){e.Y-=.25;e.JumpSpeed=0;e.Airborne=false;if(e.State==30){e.State=40;e.Recover=Math.Max(1,30-e.HitReduction);EnemyDisplay.SetState(40);}}
                else if(Player.Map.Point(e.X,e.Y+local.Top)){e.Y+=.25;e.JumpSpeed=0;}else break;}
        }
        public void UpdateBounds(){var m=Player.Motor;PlayerBody=Collision.Bounds(PlayerDisplay.Root,m.X,m.Y,m.Facing,"mom");EnemyBody=ActorBody(selected);
            string[] path=Player.Attack.Kind==AttackKind.Charge?new[]{"player_dolbe","hit"}:Player.Attack.Kind==AttackKind.DiveFall?new[]{"jumped","nech3","hit"}:Player.Attack.Kind==AttackKind.DiveImpact?new[]{"player_jjicgi","hit"}:Player.Attack.Kind==AttackKind.SpinLoop?new[]{"jumped","bingle","hit"}:Player.Attack.Kind==AttackKind.UpperRise?new[]{"jumped","olch_2","hit"}:Player.Attack.Kind==AttackKind.Dash?new[]{"player_dash","hit"}:Player.Attack.Kind==AttackKind.Air?new[]{"jumped","jump_A","hit"}:Player.Attack.Kind==AttackKind.Counter?new[]{"player_counter","hit"}:Player.Attack.Kind==AttackKind.Thrust?new[]{"player_jjirgi","hit"}:new[]{"player_A","hit"};
            PlayerHit=Collision.Bounds(PlayerDisplay.Root,m.X,m.Y,m.Facing,path);EnemyHit=Collision.Bounds(EnemyDisplay.Root,Enemy.X,Enemy.Y,Enemy.Facing,"A1","hit");selected.Body=EnemyBody;selected.Hit=EnemyHit;}
        void HitEnemy(){if(!Player.Attack.Active)return;int f=Player.Attack.Frame;var kind=Player.Attack.Kind;int index=kind==AttackKind.Charge?(f==11?15:-1):kind==AttackKind.DiveFall?(f==1?13:-1):kind==AttackKind.DiveImpact?(f==1?14:-1):Player.Attack.IsDive?-1:kind==AttackKind.SpinLoop?(f>=2?12:-1):Player.Attack.IsSpin?-1:kind==AttackKind.UpperRise?(f==1?8:f==4?9:f==7?10:f==10?11:-1):Player.Attack.IsUpper?-1:kind==AttackKind.Dash?(f>=2&&f<=19?7:-1):kind==AttackKind.Air?(f==2?4:-1):kind==AttackKind.Counter?(f==4?5:-1):kind==AttackKind.Thrust?(f==4?6:-1):f==3?0:f==8?1:f==13?2:f==21?3:-1;if(index<0||(index<13||index==15)&&Enemy.HitFlags[index]||!PlayerHit.Intersects(EnemyBody))return;
            if(index<13||index==15)Enemy.HitFlags[index]=true;if(index==7){Player.DashContactPending=true;if(Stats.Defense<0)return;}Player.Cancels.ConfirmHit();double level=BaseLevel+Weapon._base;double factor=index==4?.65+.05*level:index==5?1.2+.1*level:index<2?.45+.05*level:index==2?1+.1*level:1.8+.2*level;
            double raw=index==15?EffectiveAttack*(3+Player.ChargeLevel+Weapon._dolbe)*(Weapon._hitef=="hit2"?.75:1):index==13||index==14?OriginalStats.SlamDamage(EffectiveAttack,Player.DiveLevel+Weapon._nech,index==13&&Player.Attack.DiveBoost)*(Weapon._hitef=="hit2"?.75:1)*(index==14?1.5:1):index==12?OriginalStats.SpinDamage(EffectiveAttack,Player.SpinLevel+Weapon._bing)*(Weapon._hitef=="hit2"?.75:1):index>=8&&index<=11?OriginalStats.UpperDamage(EffectiveAttack,Player.UpperLevel+Weapon._olch)*(Weapon._hitef=="hit2"?.75:1):index==7?OriginalStats.DashDamage(EffectiveAttack,Stats.Defense,Player.DashLevel+Weapon._dash):index==6?OriginalStats.ThrustDamage(EffectiveAttack,Player.ThrustLevel+Weapon._jjirgi):EffectiveAttack*factor,knock=(index==15?1:index==14?2:index==13?1:index==12?1:index>=8&&index<=11?1:index==7?7:index==6?4:index>=4?2:index<2?1:index==2?1.5:5)*Weapon._nug,launch=index==15?0:index==14?1:index==13?-2:index==12?0:index>=8&&index<=11?7:index==7?3:index>=4||index<2?0:index==2?5.5:-2;
            if(IsBoss(selected))raw*=index==7?BossPlayerBalance.DashDamageScale:index==15?BossPlayerBalance.ChargeDamageScale:1;
            double chance=EffectiveCritical*((Enemy.X>Player.Motor.X&&Enemy.Facing==-1||Enemy.X<=Player.Motor.X&&Enemy.Facing==1)?2:1);
            bool critical=chance>random.NextDouble()*(index==15?50:index==14?100:index==13?110:index==12?110:index==6?70:index==4||index<2?100:index==2?90:80);if(critical){raw*=1.5;knock*=1.3;SlowTicks=5;}else SlowTicks=(int)(Weapon._del+(index==15?5:index==14?2:index==13?1:index==12?0:index>=8&&index<=11?2:index==7?6:index==6?3:index==5?2:index==3?3:0));
            double damage=OriginalStats.IncomingDamage(raw,20);if(IsBoss(selected)){bossMentalDamage+=Math.Min(damage,Enemy.HP);bossGuardBonus+=Math.Min(damage,Enemy.HP)*(index==7?BossPlayerBalance.DashGuardMultiplier-1:index==15?BossPlayerBalance.ChargeGuardMultiplier-1:0);}Enemy.HP=Math.Max(0,Enemy.HP-damage);HitFeedback.MobRatio=Enemy.MaxHP>0?Enemy.HP/Enemy.MaxHP:0;Enemy.JumpSpeed=launch;Enemy.State=!Enemy.Airborne&&launch==0?20:30;Enemy.Recover=Math.Max(1,30-Enemy.HitReduction);Enemy.HitReduction++;Enemy.Speed=(Enemy.X>Player.Motor.X?1:-1)*knock;EnemyDisplay.SetState(Enemy.State);if(index==14){Enemy.Facing=Enemy.X>Player.Motor.X?1:-1;Enemy.Speed=2*Enemy.Facing;}
            for(int i=0;i<(index==15?3:index==14?0:index==13?1:index==12?1:index>=8&&index<=11?3:index==7?3:index==6?3:index==5||index==2?2:index==3?3:1);i++)AddParticle(false,Enemy.X,Enemy.Y);
            double dx=Enemy.X-Player.Motor.X,dy=Enemy.Y-Player.Motor.Y,angle=Math.Atan2(dy,dx);
            double effectX=Player.Motor.X+Math.Cos(angle)*Math.Abs(dx/1.5),effectY=Player.Motor.Y+Math.Sin(angle)*Math.Abs(dy/1.5);
            if(IsBoss(selected)&&BossTarget.Groggy){var body=BossTarget.Body;effectX=Math.Max(Math.Max(body.Left,PlayerHit.Left),Math.Min(Math.Min(body.Right,PlayerHit.Right),effectX));effectY=Math.Max(Math.Max(body.Top,PlayerHit.Top),Math.Min(Math.Min(body.Bottom,PlayerHit.Bottom),effectY));}
            AddEffect(668,effectX,effectY,index==14?"hit3":index==5||index==7?"hit2":Weapon._hitef,angle*180/Math.PI);
            if(Weapon._ele==5){AddEffect(739,effectX,effectY,null,visualRandom.NextDouble()*360);Effects[Effects.Count-1].Scale=.5+Weapon._elelv/10;}
            if(critical)AddEffect(1057,effectX,effectY,null,visualRandom.NextDouble()*360);
            Events.Add(new BattleEvent{Kind="enemy-hit",Sound=index==15?"cut4":index==14?"cut2":index>=8?"cut1":index==5||index==7?"cut2":index==4||index==1?"cut1":index==0||index==2||index==6?"cut3":"cut4",X=Enemy.X,Y=Enemy.Y-25,Damage=damage,Critical=critical});
            if(index==7){AddEffect(1050,Player.Motor.X+30*Player.Motor.Facing,Player.Motor.Y,null);Effects[Effects.Count-1].Facing=Player.Motor.Facing;}
            if(Enemy.HP<=0){Enemy.Dead=true;Enemy.State=70;EnemyDisplay.SetState(70);Defeats++;AddEffect(1152,Enemy.X,Enemy.Y,null);Events.Add(new BattleEvent{Kind="enemy-die",X=Enemy.X,Y=Enemy.Y,SpeedX=Enemy.Speed,SpeedY=Enemy.JumpSpeed});}
        }
        void HitPlayer(){var a=EnemyDisplay.Root.Named("A1");if(Enemy.State!=60||a==null||a.Frame!=30||PlayerDead||!EnemyHit.Intersects(PlayerBody)||PlayerInvulnerable>0)return;
            Events.Add(new BattleEvent{Kind="enemy-swing",Sound="enemy-swing"});
            double knock=Enemy.X>Player.Motor.X?-3:3;int eventStart=Events.Count;ReceivePlayerHit(20,knock,false,2,Enemy.X);
            if(Events.Skip(eventStart).Any(e=>e.Kind=="guard"))Enemy.Speed=-knock/1.3;
        }
        public bool ReceivePlayerHit(double rawDamage,double knock,bool knockdown=false,double lift=2,double sourceX=double.NaN,bool ignoreGuard=false,int repeatHitSerial=-1,double guardCostMultiplier=1){
            // Only a repeat of the most recently accepted hit may bypass its own post-hit immunity.
            bool sameHitSource=repeatHitSerial>=0&&repeatHitSerial==PlayerHitSerial;
            if(PlayerDead||PlayerInvulnerable>0&&rawDamage<9999&&!sameHitSource)return false;
            var m=Player.Motor;if(double.IsNaN(sourceX))sourceX=m.X-knock;
            double damage=OriginalStats.IncomingDamage(rawDamage,Stats.Defense);double guardCost=damage*Math.Max(1,guardCostMultiplier);bool front=sourceX>m.X?m.Facing==1:m.Facing==-1;bool blocked=!ignoreGuard&&m.Frame==40&&front&&SP>=guardCost;
            if(!ignoreGuard&&Player.DashGuardReady&&SP>=guardCost){if(!Player.Boost.Active)PowerGauge=Math.Min(100,PowerGauge+Math.Min(33,damage/2)*(BossTarget!=null?.75:1));SP-=guardCost;SlowTicks=2;for(int i=0;i<2+visualRandom.NextDouble()*3;i++)AddParticle(true,m.X+10*m.Facing,m.Y);Events.Add(new BattleEvent{Kind="guard",Sound="guard",X=m.X,Y=m.Y-25});return true;}
            Player.DashGuardReady=false;if(!Player.Boost.Active||blocked)Player.Attack.Cancel();m.Combat=0;
            if(blocked){if(!Player.Boost.Active)PowerGauge=Math.Min(100,PowerGauge+Math.Min(33,damage/3)*(BossTarget!=null?.75:1));m.ActionTicks=0;SP-=guardCost;m.Speed=knock/1.5;m.Action=true;m.Frame=40;m.GuardTicks=29;m.GuardImpactTicks=19;m.GuardPoseFrame=2;SlowTicks=2;PlayerDisplay.SetState(40);var g=PlayerDisplay.Root.Named("guard");if(g!=null){g.Go(2);g.Playing=true;}
                for(int i=0;i<2+visualRandom.NextDouble()*3;i++)AddParticle(true,m.X+10*m.Facing,m.Y);
                Events.Add(new BattleEvent{Kind="guard",Sound="guard",X=m.X,Y=m.Y-25});
            }else {PlayerHitSerial++;if(!Player.Boost.Active)PowerGauge=Math.Min(100,PowerGauge+Math.Min(33,damage/4)*(BossTarget!=null?.5:1));HP=Math.Max(0,HP-damage);if(PlayerDead){PowerGauge=0;Player.Boost.Death();Player.Attack.Cancel();}PlayerInvulnerable=PlayerDead?0:PostHitInvulnerabilityTicks;PlayerOpacity=1;PlayerStun=0;
                if(!Player.Boost.Active){Player.Magic.Cancel();Player.Magic2.Cancel();Player.Magic3.Cancel();Player.Cancels.JumpReady=false;Player.Recovery.Hit(!PlayerDead,knockdown,knock,lift,!knockdown&&!PlayerDead&&FlashMath.Round(random.NextDouble()*2)==1);
                PlayerDisplay.SetState(m.Frame);PlayerDisplay.ApplyRecoveryPose(Player.Recovery.PoseFrame,Player.Recovery.Phase==RecoveryPhase.AirHit);}
                else if(m.Frame<=229||m.Frame>=250){m.Speed=m.IceSpeed=knock;}
                Events.Add(new BattleEvent{Kind="player-hit",Sound="cut2",X=m.X,Y=m.Y-35,Damage=damage});}
            return true;
        }
        bool DiveEnemyContact(double x,double y){
            PlayerDisplay.SetState(70);var j=PlayerDisplay.Root.Named("jumped");j?.Go(110);var d=j?.Named("nech3");if(d!=null){d.Playing=false;d.Go(Player.Attack.Frame);}var local=Collision.Bounds(PlayerDisplay.Root,0,0,1);double probe=x+(local.Right-local.Left)/2*Player.Motor.Facing;
            foreach(var a in enemies){if(a.Model.Dead||a.Model.HP<=0)continue;var b=ActorBody(a);if(b.Valid&&probe>=b.Left&&probe<=b.Right&&y>=b.Top&&y<=b.Bottom)return true;}return false;
        }
        void ResizeDiveImpact(){var clip=PlayerDisplay.Root.Named("player_jjicgi");if(clip==null)return;var item=clip.Children.Values.FirstOrDefault(x=>x.Name=="hit");if(item==null)return;var b=Collision.Bounds(clip,0,0,1,"hit");if(!b.Valid||b.Right<=b.Left)return;double scale=OriginalAttack.DiveImpactWidth(Player.Attack.DiveHeight)/(b.Right-b.Left);item.Matrix=(double[])item.Matrix.Clone();item.Matrix[0]*=scale;item.Matrix[1]*=scale;}
        void ApplyDashContactResponse(){
            double raw=OriginalStats.DashDamage(EffectiveAttack,Stats.Defense,Player.DashLevel+Weapon._dash);double damage=OriginalStats.DashRecoilDamage(raw,Stats.Defense,Player.DashLevel+Weapon._dash,Stats.HalfDashRecoil);
            if(BossTarget!=null)damage*=BossPlayerBalance.DashRecoilScale;
            Player.Attack.Cancel();if(HP>damage){HP-=damage;Player.Cancels.JumpReady=false;Player.Recovery.BeginDashRecoil();Events.Add(new BattleEvent{Kind="dash-recoil",X=Player.Motor.X,Y=Player.Motor.Y,Damage=damage});}
            else ReceivePlayerHit(9999,-3*Player.Motor.Facing,true,3,double.NaN,true);
        }
        void SeparateBodies(){if(Player.Motor.PassesEnemyBody)return;for(int i=0;i<20&&PlayerBody.Intersects(EnemyBody);i++){if(Enemy.State==1)Enemy.Speed=0;double d=Enemy.X>Player.Motor.X?.25:-.25;if(IsBoss(selected))Player.Motor.X-=d*2;else{Enemy.X+=d;Player.Motor.X-=d;}UpdateBounds();}}
        void AddEffect(int id,double x,double y,string label,double rotation=0){var display=new CharacterPlayer(timelines,id);int frame=label==null?1:display.Root.Label(label);if(frame>1)display.Root.Go(frame);display.Root.Playing=true;int terminal=id==524?13:id==496?34:id==739?54:id==1039?37:id==641?12:id==646?40:id==719?timelines.definitions.First(d=>d.id==719).total:id==1050?37:id==1001?30:id==1012?46:id==1152?28:id==1057?35:label=="hit3"?46:label=="hit2"?42:19;Effects.Add(new BattleEffect{Display=display,X=x,Y=y,Rotation=rotation,Life=terminal-Math.Max(1,frame),Scale=id==1152?.8:1});}
        void AddParticle(bool spark,double x,double y){
            double scale=spark?visualRandom.NextDouble()+.5:Math.Floor(visualRandom.NextDouble())+.8;
            double xs=spark?Math.Floor(visualRandom.NextDouble()*30)/-4:(Math.Floor(visualRandom.NextDouble()*30)-16)/2.5;
            double ys=spark?visualRandom.NextDouble()*10-4:Math.Floor(visualRandom.NextDouble()*6)+1;
            visualRandom.NextDouble();visualRandom.NextDouble(); // Authored dd and d constructor draws, even though this path never uses their values.
            Particles.Add(new BattleParticle{Display=new CharacterPlayer(timelines,spark?688:1159),Spark=spark,X=x,Y=y,Scale=scale,DrawScale=scale,SpeedX=xs,SpeedY=ys,Gravity=scale/(spark?3:2.5)});
        }
        void TickParticles(){foreach(var p in Particles.ToArray()){
            p.Age++;if(p.Magic&&!p.Initialised){if(p.X>Player.Motor.X)p.SpeedX*=-1;p.Initialised=true;}if(p.Spark&&!p.Initialised){if(p.X+15*Player.Motor.Facing>Player.Motor.X)p.SpeedX*=-1;p.Initialised=true;}
            p.DrawScale=p.Scale;
            if(!p.Settled){p.Rotation=-Math.Atan2(p.SpeedY,p.SpeedX)*180/Math.PI;p.Y-=p.SpeedY;p.SpeedY-=p.Gravity;
                if(Player.Map.Point(p.X,p.Y-p.SpeedY))ParticleContact(p,0,true);
                else if(Player.Map.Point(p.X,p.Y+p.SpeedY))ParticleContact(p,180,true);
                else {p.X+=p.SpeedX;if(Player.Map.Point(p.X+p.SpeedX,p.Y))ParticleContact(p,90,false);else if(Player.Map.Point(p.X-p.SpeedX,p.Y))ParticleContact(p,270,false);}
            }else p.SettledAge++;
            if(p.Spark||p.Magic)p.Scale-=.02;
            if(p.Spark||p.Magic?(p.Age>=90||p.Scale<=0):(p.SettledAge>=90||p.X<0||p.X>(Player.Map is FlatOriginalMap wide&&wide.Right>800?wide.Right+55:800)||p.Y<0))Particles.Remove(p);
        }}
        void ParticleContact(BattleParticle p,double rotation,bool vertical){if(p.Spark||p.Magic){if(vertical)p.SpeedY*= -.7;else p.SpeedX*= -.7;}else{p.Display.Root.Go((int)Math.Floor(visualRandom.NextDouble()*3)+10);p.Rotation=rotation;p.Settled=true;p.SpeedX=p.SpeedY=0;}}
    }
    [Serializable] public sealed class BattleSmokeReport {public bool passed;public int assertions,steps,hits;public double playerHP,enemyHP;public string scope;public string[] checks;}
    public static class BattleSmoke {
        public static BattleSmokeReport Run(OriginalBattle world){var checks=new List<string>();int assertions=0,hits=0,steps=0;Action<bool,string> check=(ok,name)=>{assertions++;if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            world.Reset();world.UpdateBounds();check(world.PlayerBody.Valid&&world.EnemyBody.Valid,"native invisible collision dummies loaded");
            for(int tick=0;tick<1200&&!world.Enemy.Dead&&!world.PlayerDead;tick++){double distance=world.Enemy.X-world.Player.Motor.X;int direction=Math.Abs(distance)>48?Math.Sign(distance):0;bool press=world.Player.Attack.ComboWindow||!world.Player.Attack.Active&&tick%35==0;world.Step(direction,false,false,press);hits+=world.Events.Count(e=>e.Kind=="enemy-hit");steps++;}
            check(hits>=4,"approach and combo hit goblin repeatedly");check(world.Enemy.Dead&&world.Defeats==1,"goblin defeated exactly once");check(world.HP>0,"player survives deterministic combat scenario");
            double playerHP=world.HP,enemyHP=world.Enemy.HP;world.Reset();world.Enemy.X=255;world.Enemy.State=60;world.EnemyDisplay.SetState(60);double hp=world.HP;bool blocked=false;for(int i=0;i<45;i++){world.Step(0,false,true,false);blocked|=world.Events.Any(e=>e.Kind=="guard");}
            check(blocked&&world.HP==hp&&world.SP<world.Stats.MaxSP,"front guard consumes SP and preserves HP");
            world.Reset();world.Player.Motor.Facing=-1;world.Enemy.X=255;world.Enemy.State=60;world.EnemyDisplay.SetState(60);hp=world.HP;for(int i=0;i<35;i++)world.Step(0,false,true,false);check(world.HP<hp,"back attack bypasses directional guard");
            world.Reset();world.Enemy.X=250;world.Enemy.State=20;world.EnemyDisplay.SetState(20);world.Enemy.Recover=-1;world.Player.Motor.Y=330;world.Player.Motor.Frame=70;world.Player.Motor.Airborne=true;int airHits=0;
            for(int i=0;i<18;i++){world.Step(0,false,false,i==0);airHits+=world.Events.Count(e=>e.Kind=="enemy-hit"&&world.Player.Attack.Kind==AttackKind.Air);}check(airHits==1,"native air hit clip connects once");
            world.Reset();world.Enemy.X=255;world.Enemy.State=60;world.EnemyDisplay.SetState(60);bool counterHit=false;
            for(int i=0;i<150;i++){world.Step(0,false,true,world.CounterReady);counterHit|=world.Events.Any(e=>e.Kind=="enemy-hit"&&world.Player.Attack.Kind==AttackKind.Counter);}check(counterHit,"blocked native attack opens a working counter hit");
            return new BattleSmokeReport{passed=true,assertions=assertions,steps=steps,hits=hits,playerHP=playerHP,enemyHP=enemyHP,checks=checks.ToArray(),scope="Built-game native data and deterministic battle scenarios. Flat daytime physical melee only; full Flash event ordering and special effects are not verified."};
        }
    }
}






