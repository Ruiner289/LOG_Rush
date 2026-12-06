using System;
using System.Collections.Generic;
using System.Linq;

namespace LogRush.Original {
    // Doubles preserve AS3 Number operations. Coordinates use Flash's downward Y axis.
    public static class FlashMath {
        public static double Round(double value) => Math.Floor(value + .5);
    }
    public interface IOriginalMap { bool Point(double x,double y); }
    public sealed class FlatOriginalMap : IOriginalMap {
        public double Floor=400,Left=-10000,Right=10000;
        public bool ClosedSides;
        public bool Point(double x,double y) => y>=Floor||x<=Left||x>=Right;
    }
    [Serializable] public sealed class OriginalRecord {
        public string key,kind,_wpname,_wpname2,_item,_text1,_text2,_text3,_text4,_hitef;
        public double _dmg,_nug,_zin,_as,_cri,_ele,_elelv,_edmg,_del,_olch,_bing,_jjirgi,_nech,_dash,_dolbe,_base,_magong,_ebonus,_ebdmg,_sell;
        public double _num,_dp,_ap,_php,_pmp,_luck,_ats,_speed;public bool _get;
    }
    [Serializable] public sealed class OriginalSet {
        public int head,body,feet;public double _ap,_php,_pmp,_luck,_ats,_speed,_dp,_cri;
    }
    [Serializable] public sealed class OriginalName { public string name;public int number; }
    [Serializable] public sealed class AttackFrame { public int frame;public double delay,move;public bool release; }
    [Serializable] public sealed class OriginalCatalog {
        public string source,sha256;public OriginalRecord[] records;public OriginalSet[] sets;public OriginalName[] names;public AttackFrame[] attackFrames,airFrames,counterFrames;
        public OriginalRecord Get(string key)=>records.First(r=>r.key==key);
        public OriginalRecord Weapon(string id)=>records.First(r=>r._wpname==id);
    }
    public sealed class OriginalStats {
        public double MaxHP,MaxSP,Attack,Defense,Luck,AttackSpeed,MoveSpeed,Critical;public bool CrusaderSet,PiercesMagicBeam,FreeRush,HalfDashRecoil,ExtraAirSkill,HitFeedbackHeal,HitFeedbackSet7;
        public static OriginalStats Calculate(OriginalRecord weapon,OriginalRecord head,OriginalRecord body,OriginalRecord feet,OriginalRecord accessory,OriginalSet set) {
            set=set??new OriginalSet();
            // player_control.as:895-905: preserve the original multiplication order, including the repeated multiplier.
            double hpBonus=(100*(accessory._php-1)+head._php+body._php+feet._php+set._php)*accessory._php;
            double spBonus=(100*(accessory._pmp-1)+head._pmp+body._pmp+feet._pmp+set._pmp)*accessory._pmp;
            return new OriginalStats {
                CrusaderSet=head._num==5&&body._num==5&&feet._num==5,PiercesMagicBeam=accessory._item=="item10",MaxHP=100+hpBonus,MaxSP=100+spBonus,FreeRush=accessory._item=="item5",HalfDashRecoil=accessory._item=="item8",ExtraAirSkill=accessory._item=="item9",HitFeedbackHeal=accessory._item=="item12",HitFeedbackSet7=head._num==7&&body._num==7&&feet._num==7,
                Attack=weapon._dmg+accessory._ap+head._ap+body._ap+feet._ap+set._ap,
                Defense=head._dp+body._dp+feet._dp+accessory._dp+set._dp,
                Luck=5+accessory._luck+head._luck+body._luck+feet._luck+set._luck,
                AttackSpeed=weapon._as+accessory._ats+head._ats+body._ats+feet._ats+set._ats,
                MoveSpeed=5+accessory._speed+head._speed+body._speed+feet._speed+set._speed,
                Critical=weapon._cri+head._cri+body._cri+feet._cri+set._cri+(accessory._item=="item11"?5:0)
            };
        }
        public static double IncomingDamage(double raw,double defense)=>raw*100/(defense+100);
        public static double UpperDamage(double attack,double level)=>attack+attack*(.13*level);
        public static double SpinDamage(double attack,double level)=>attack*.5+attack*(.08*level);
        public static double DashDamage(double attack,double defense,double level)=>(attack/2+defense)*(1+.3*level);
        public static double DashRecoilDamage(double raw,double defense,double level,bool half)=>raw*50/(defense*(1.5+.6*level)+100)*(half?.5:1);
        public static double ThrustDamage(double attack,double level)=>attack*1.5+attack*(.2*level);
        // The original only multiplies the level-dependent term for the Guillotine link.
        public static double SlamDamage(double attack,double level,bool guillotine)=>attack*.5+attack*(.1*level)*(guillotine?1.35:1);
        public static void Food(string id,double maxHP,ref double hp,ref double mental){
            switch(id){case "muk2":hp+=maxHP/5;break;case "muk3":hp+=maxHP/5;mental=Math.Min(100,mental+25);break;case "muk4":hp+=maxHP/2;break;case "muk5":hp=maxHP;break;default:throw new ArgumentException(id);}
            hp=Math.Max(0,Math.Min(maxHP,hp));
        }
    }
    // camera_control.as:5103-5178 compares the last written mob bar and a separate boss channel.
    public sealed class OriginalHitFeedback {
        public double MobRatio,PreviousMobRatio,BossRatio,PreviousBossRatio,LastGain;
        public bool Boosted,Set7,HealOnChange,WeaponRw8,SuppressPowerGain;public int CheatNumber,Rw8Count,LastChanges;
        public void Reset(){MobRatio=PreviousMobRatio=BossRatio=PreviousBossRatio=LastGain=0;Rw8Count=LastChanges=0;}
        public void Observe(int playerState,ref double power,ref double hp,Func<double> random01){
            double before=power;LastChanges=0;
            if(MobRatio!=PreviousMobRatio){Changed(playerState,ref power,ref hp,random01);PreviousMobRatio=MobRatio;}
            if(BossRatio!=PreviousBossRatio){Changed(playerState,ref power,ref hp,random01);PreviousBossRatio=BossRatio;}
            power=Math.Max(0,Math.Min(100,power));LastGain=power-before;
        }
        void Changed(int state,ref double power,ref double hp,Func<double> random01){
            LastChanges++;if(HealOnChange&&hp>0)hp+=2;
            if(!SuppressPowerGain&&(state<220||state>=250)&&!Boosted)power+=1+random01()*1.5;
            else if(!SuppressPowerGain&&Set7)power+=1+random01()*1.5;
            if(CheatNumber==21)power+=(1+random01()*1.5)*2;
            if(WeaponRw8)Rw8Count=Rw8Count>=10?0:Rw8Count+1;else Rw8Count=0;
        }
    }
    public sealed class OriginalMotor {
        public double X=200,Y=367.5,Speed,JumpSpeed,Gravity=.3,MaxSpeed=5,Facing=1;
        // Arena tuning affects locomotion only, leaving attack and knockback velocities intact.
        public double LocomotionScale=1;public double MovementMaxSpeed=>MaxSpeed*LocomotionScale;
        public double IceSpeed;public bool Airborne,Action,AirAction,Ice,Underwater,Push,Knockdown;
        public int Combat=-1,Frame=1,JumpPreparation,FrameNumber,GuardTicks;
        bool previousJumpHeld;
        public int GuardImpactTicks;
        public int GuardPoseFrame=1;
        public int ActionTicks;public int CrouchFrame,CrouchTicks;public bool CrouchJumpAllowed,RollStartedThisTick,DustThisTick;
        public bool PassesEnemyBody=>Frame==30&&CrouchFrame<=25;
        public double StanceCost,DustX,DustY,DustFacing;
        public bool SpinFreeze;public bool UpperWindup;public bool DashRecoil;public double KnockSpeed;public bool DownJumpAllowed,LandedThisTick;
        public double OldSpeed;public int RightTap=10,LeftTap=10;public bool RushLearned,Rush;
        public double SpeedDebuff;public bool RushFree;public double RushCostThisTick;
        public static double BasicStepSeconds=>1.0/60;
        public void Reset(double x=200,double floor=400){LocomotionScale=1;X=x;Y=floor-32.5;Facing=1;Speed=JumpSpeed=IceSpeed=0;Airborne=Action=AirAction=Ice=Underwater=Push=Knockdown=Rush=false;Frame=1;Combat=-1;JumpPreparation=GuardTicks=GuardImpactTicks=0;ActionTicks=CrouchFrame=CrouchTicks=0;CrouchJumpAllowed=RollStartedThisTick=DustThisTick=false;StanceCost=KnockSpeed=RushCostThisTick=0;DownJumpAllowed=LandedThisTick=false;SpinFreeze=UpperWindup=DashRecoil=false;previousJumpHeld=false;RightTap=LeftTap=10;FrameNumber=0;}
        public void DirectionPress(int direction){int timer=direction<0?LeftTap:RightTap;if(timer==10){if(!Action){if(direction<0)LeftTap=0;else RightTap=0;}}else if(!Action&&RushLearned){Rush=true;Facing=direction;}}
        // MainTimeline.keyup releases a rush for either horizontal key, even if the other is held.
        public void DirectionRelease(){if(Rush){Rush=false;Action=false;}}
        public void ApplyRush(ref double stamina){
            RushCostThisTick=0;if(!Rush||Airborne)return;
            Action=true;double rushSpeed=(9+SpeedDebuff)*LocomotionScale;Speed=rushSpeed*Facing;if(Math.Abs(IceSpeed)<rushSpeed)IceSpeed+=.5*LocomotionScale*Facing;Frame=190;
            if(!RushFree){stamina-=.5;RushCostThisTick=.5;}
            if(stamina<=.5){Action=false;Rush=false;}
        }
        public void Integrate(){X+=Ice&&!Airborne?IceSpeed:Speed;Y-=JumpSpeed;X=FlashMath.Round(X);Y=FlashMath.Round(Y);}
        public void AirGravity(){if(!Airborne)return;if(UpperWindup||SpinFreeze){JumpSpeed=0;Speed=.5*Facing;return;}JumpSpeed-=Gravity;if(!Underwater){if(JumpSpeed<=-10)JumpSpeed=-10;}else if(JumpSpeed<=-5)JumpSpeed=-5;}
        public void Accelerate(int direction,bool interact=false,bool talking=false){
            if(talking){Friction();return;}
            if(direction!=0&&!Action){
                if(!AirAction&&!Knockdown)Facing=direction;
                if(Push&&interact){Speed=direction<0?-2.5:1.5;IceSpeed=Speed;return;}
                if(direction<0){if(IceSpeed>=-MovementMaxSpeed){if(Combat!=-1)IceSpeed-=.2;IceSpeed-=.2;}if(Speed>=-MovementMaxSpeed){if(Combat!=-1)Speed-=.3;Speed-=.2;if(Speed>0)Speed-=.2;}else if(!Airborne)Speed=-MovementMaxSpeed;}
                else {if(IceSpeed<=MovementMaxSpeed){if(Combat!=-1)IceSpeed+=.2;IceSpeed+=.2;}if(Speed<=MovementMaxSpeed){if(Combat!=-1)Speed+=.3;Speed+=.2;if(Speed<0)Speed+=.2;}else if(!Airborne)Speed=MovementMaxSpeed;}
            }else Friction();
        }
        void Friction(){Push=false;if(Speed>0)Speed-=.2;else Speed+=.2;if(Speed<=.3&&Speed>=-.3)Speed=0;}
        // Arena walls must resolve before vertical probes: Point combines floor and side solids.
        public void ConstrainSides(IOriginalMap map){
            var flat=map as FlatOriginalMap;if(flat==null||!flat.ClosedSides)return;
            double lo=flat.Left+15.001,hi=flat.Right-15.001;
            if(X<lo||X>hi){bool left=X<lo;X=Math.Max(lo,Math.Min(hi,X));
                if(left?Speed<0:Speed>0)Speed=Knockdown?-Speed*.5:0;
                if(left?IceSpeed<0:IceSpeed>0)IceSpeed=0;
                if(left?KnockSpeed<0:KnockSpeed>0)KnockSpeed=Knockdown?-KnockSpeed*.5:0;
            }
        }
        public void Resolve(IOriginalMap map,Action beforeCollision=null){
            ConstrainSides(map);
            // player_control.as:2890-3108. No generic Rigidbody2D collision response is substituted.
            if(!map.Point(X,Y+35)){
                if(Frame!=60){if(Frame==80||Frame==140||Frame==160||Frame==200||Frame==210||Frame==230||Frame==240)JumpSpeed-=Gravity;else{Airborne=true;Action=false;LeftTap=RightTap=10;}}
                else {Airborne=true;Action=false;Speed=OldSpeed;Frame=70;JumpSpeed=7;}
            }else {if(!map.Point(X+20*Facing,Y+35))Y+=Math.Abs(Speed)/2;}
            beforeCollision?.Invoke();
            for(int i=0;i<20;i++){
                if(map.Point(X+15,Y)){if(Speed>0)Speed=Knockdown?Speed*-.5:Speed/1.5;if(IceSpeed>0)IceSpeed=0;X-=.3;}
                else if(map.Point(X-15,Y)){if(Speed<0)Speed=Knockdown?Speed*-.5:Speed/1.5;if(IceSpeed<0)IceSpeed=0;X+=.3;}
                else break;
            }
            for(int i=0;i<20;i++){
                if(map.Point(X,Y+32)){Y-=.5;if(JumpSpeed<0){LandedThisTick=Airborne;JumpSpeed=-2;Airborne=false;AirAction=false;if(Knockdown){Knockdown=false;if(Frame==120){Action=true;Frame=130;DownJumpAllowed=false;}}}}
                else if(map.Point(X,Y-32)){Y+=.5;if(JumpSpeed>1)JumpSpeed*= -.5;}
                else break;
            }
        }
        public void BeginStep(int direction,bool jumpHeld,bool jumpReleased=false,bool cancelJump=false,bool suspendGroundJump=false){
            FrameNumber++;
            RollStartedThisTick=DustThisTick=false;StanceCost=RushCostThisTick=0;
            LandedThisTick=false;
            if(Frame==30&&CrouchFrame<35)CrouchFrame++;
            // MainTimeline.keyup: releasing SPACE during preparation launches with 6, not 8.1.
            if((jumpReleased||previousJumpHeld&&!jumpHeld)&&Frame==60&&!Airborne)Launch(6);
            previousJumpHeld=jumpHeld;
            if(Frame==60&&++JumpPreparation>=8){Airborne=true;Action=false;Speed=OldSpeed;JumpSpeed=8.1;Frame=70;}
            Integrate();
            if(RushLearned){if(RightTap<10)RightTap++;if(LeftTap<10)LeftTap++;}else RightTap=LeftTap=10;
            if(!Airborne&&Frame==70)Action=false;
            if(Airborne){AirGravity();if(!Action)Frame=70;}
            else if(jumpHeld&&!suspendGroundJump&&(!Action||cancelJump||Frame==40||Frame==30&&CrouchJumpAllowed||Frame==130&&DownJumpAllowed)){OldSpeed=Ice?IceSpeed:Speed;Action=true;Rush=false;Frame=60;JumpPreparation=1;GuardTicks=0;CrouchJumpAllowed=DownJumpAllowed=false;}
            // player_enterf selects locomotion before input attacks and late acceleration.
            if(!Airborne&&!Action)Frame=Math.Abs(Speed)>=MovementMaxSpeed*.7?Rush?190:20:Speed==0?Combat!=-1?50:1:Combat!=-1?50:10;
            if(Knockdown&&Airborne){Frame=DashRecoil?70:120;Speed=IceSpeed=KnockSpeed;}
        }
        void Launch(double speed){Airborne=true;Action=false;Speed=OldSpeed;JumpSpeed=speed;Frame=70;}
        public void FinishStep(int direction,bool guardHeld,IOriginalMap map,bool crouchHeld=false,double stamina=double.PositiveInfinity,Action afterStance=null,Action beforeCollision=null){
            // player_control.as:2521 and 2583: ordinary guard locks for 30 ticks, even after a tap.
            if(guardHeld&&!Action&&!Airborne){Action=true;ActionTicks=GuardTicks=0;GuardPoseFrame=1;Combat=0;if(direction!=0)Facing=direction;Frame=40;}
            // player_control.as:2536-2576. No generic dodge or invulnerability rule is added.
            if(crouchHeld&&!Action&&!Airborne){
                Action=true;Frame=30;ActionTicks=CrouchTicks=0;CrouchFrame=1;CrouchJumpAllowed=false;
                if(direction==0&&Math.Abs(Speed)<=5){CrouchJumpAllowed=true;CrouchFrame=35;}
                else if(stamina>=7.5){if(direction!=0)Facing=direction;StanceCost=7.5;RollStartedThisTick=true;if(Math.Abs(Speed)<=7.5)Speed=7.5*Facing;}
                else {CrouchJumpAllowed=true;CrouchFrame=35;}
            }
            if(Frame==40){if(GuardPoseFrame!=1)GuardTicks=29;else GuardTicks++;ActionTicks=GuardTicks;if(GuardTicks>=30&&!guardHeld){Action=false;ActionTicks=GuardTicks=0;}}
            if(Frame==30){CrouchTicks++;ActionTicks=CrouchTicks;if(CrouchFrame==20){DustThisTick=true;DustX=X;DustY=Y+30;DustFacing=Facing;}if(CrouchTicks>=34&&!crouchHeld){Action=false;ActionTicks=CrouchTicks=0;}}
            afterStance?.Invoke();
            if(Math.Abs(IceSpeed)<=.05)IceSpeed=0;if(IceSpeed>0)IceSpeed-=.05;else IceSpeed+=.05;
            Accelerate(direction);
            if(Combat>=0&&++Combat>=600)Combat=-1;
            Resolve(map,beforeCollision);
        }
        public void Step(int direction,bool jumpHeld,bool guardHeld,IOriginalMap map){BeginStep(direction,jumpHeld);FinishStep(direction,guardHeld,map);}
    }
    public enum AttackKind {Ground,Air,Counter,Thrust,Dash,UpperGround,UpperAirWindup,UpperRise,SpinGround,SpinWait,SpinLoop,DiveWindup,DiveFall,DiveImpact,Charge}
    public sealed class OriginalAttack {
        public int Frame;public double Delay;public bool Active;public int CombatWindow;
        public AttackKind Kind;public int Serial;public bool FinishedThisTick;
        public bool EnteredFrame;
        public static readonly AttackFrame[] ThrustFrames={new AttackFrame{frame=1,delay=4},new AttackFrame{frame=2,delay=3},new AttackFrame{frame=3,delay=2,move=3},new AttackFrame{frame=4,delay=3,move=8},new AttackFrame{frame=5,delay=3,move=7},new AttackFrame{frame=6,delay=2,move=6},new AttackFrame{frame=7,delay=3,move=13},new AttackFrame{frame=8,delay=4,move=6},new AttackFrame{frame=9,delay=7},new AttackFrame{frame=10,delay=6},new AttackFrame{frame=11,delay=6,move=-24},new AttackFrame{frame=12,move=-9,release=true}};
        public int VisualMode=>Active||FinishedThisTick?(int)Kind:0;
        public double BurstX,BurstY;
        public double DiveOriginY,DiveHeight;public bool DiveRw4,DiveBoost;
        public bool IsDive=>Kind==AttackKind.DiveWindup||Kind==AttackKind.DiveFall||Kind==AttackKind.DiveImpact;
        public static double DiveImpactWidth(double height)=>height>=100?20*(3+height/30):55;
        public int SpinDelay,SpinCycles;public bool SpinSoundThisTick;
        public bool IsSpin=>Kind==AttackKind.SpinGround||Kind==AttackKind.SpinWait||Kind==AttackKind.SpinLoop;
        public static int SpinBranch(double speed)=>speed<=6?31:speed<=8?43:speed>=16?25:speed>=14?18:speed>=12?10:2;
        public bool IsUpper=>Kind==AttackKind.UpperGround||Kind==AttackKind.UpperAirWindup||Kind==AttackKind.UpperRise;
        public int ExpectedState=>Kind==AttackKind.Charge?210:IsDive?Kind==AttackKind.DiveImpact?180:70:IsSpin?Kind==AttackKind.SpinGround?170:70:Kind==AttackKind.Air||Kind==AttackKind.UpperAirWindup||Kind==AttackKind.UpperRise?70:Kind==AttackKind.Counter?150:Kind==AttackKind.Thrust?140:Kind==AttackKind.Dash?200:Kind==AttackKind.UpperGround?160:80;
        public bool ComboWindow=>Active&&Kind==AttackKind.Ground&&(Frame==5||Frame==9||Frame==14);
        public void PrepareTick(){FinishedThisTick=EnteredFrame=SpinSoundThisTick=false;}
        public void Cancel(){Active=FinishedThisTick=false;Frame=0;Delay=0;Kind=AttackKind.Ground;SpinDelay=SpinCycles=0;SpinSoundThisTick=false;}
        public void Start(OriginalMotor motor,AttackFrame[] frames){Serial++;Kind=AttackKind.Ground;Active=true;Frame=1;motor.Speed/=2;motor.Action=true;motor.AirAction=false;motor.Combat=0;motor.Frame=80;Delay=frames[0].delay;}
        public void StartAir(OriginalMotor motor,AttackFrame[] frames){Serial++;Kind=AttackKind.Air;Active=true;Frame=1;motor.AirAction=true;motor.Combat=0;motor.Frame=70;Delay=frames[0].delay;}
        public void StartCounter(OriginalMotor motor,AttackFrame[] frames){Serial++;Kind=AttackKind.Counter;Active=true;Frame=1;motor.Speed=0;motor.Action=true;motor.AirAction=false;motor.Combat=0;motor.Frame=150;motor.GuardImpactTicks=0;motor.GuardPoseFrame=1;Delay=frames[0].delay;}
        public void CounterToCombo(int direction,OriginalMotor motor,IOriginalMap map,AttackFrame[] frames){motor.Speed=0;Start(motor,frames);Enter(7,motor,direction,map,frames);}
        public void StartCharge(OriginalMotor m){Serial++;Kind=AttackKind.Charge;Active=true;Frame=1;EnteredFrame=true;Delay=0;m.Action=true;m.Rush=false;m.Combat=0;m.Frame=210;}
        public void TickCharge(OriginalMotor m,IOriginalMap map){if(m.Frame!=210){Cancel();return;}if(EnteredFrame&&Frame==1)return;Frame++;EnteredFrame=true;if(Frame==9||Frame==10){if(Frame==9){BurstX=m.X;BurstY=m.Y;}for(int i=0;i<10;i++){if(map.Point(m.X+6*m.Facing,m.Y))break;m.X+=6*m.Facing;}if(Frame==9)m.Speed=0;}else if(Frame==11)m.Speed=5*m.Facing;else if(Frame>=60){Frame=60;Active=false;FinishedThisTick=true;m.Action=false;if(!map.Point(m.X-8*m.Facing,m.Y))m.X-=8*m.Facing;}}
        public void StartDive(OriginalMotor m,bool rw4,bool boost){Serial++;Kind=AttackKind.DiveWindup;Active=true;Frame=1;EnteredFrame=true;Delay=0;DiveRw4=rw4;DiveBoost=boost;DiveOriginY=m.Y-(rw4?70:0);DiveHeight=0;m.Speed=0;m.JumpSpeed=1;m.AirAction=true;m.Combat=0;m.Frame=70;}
        public void LandDive(OriginalMotor m){Kind=AttackKind.DiveImpact;Frame=1;EnteredFrame=true;Delay=1;DiveHeight=Math.Abs(DiveOriginY-m.Y);m.Speed=0;m.Rush=false;m.Action=true;m.AirAction=false;m.Frame=180;}
        public void TickDive(double attackSpeed,OriginalMotor m,IOriginalMap map,double foot,Func<double,double,bool> enemyProbe){
            if(m.Frame!=ExpectedState){Cancel();return;}
            if(Kind==AttackKind.DiveImpact){if(Delay>0){Delay-=.5+attackSpeed/10;return;}Frame++;EnteredFrame=true;if(Frame<6)Delay=Frame==2||Frame==3?5:Frame==4?8:7;else{if(!map.Point(m.X-11*m.Facing,m.Y))m.X-=11*m.Facing;Active=false;FinishedThisTick=true;m.Action=false;m.Frame=50;}return;}
            if(!m.Airborne){Cancel();return;}
            if(Kind==AttackKind.DiveWindup){if(Frame<8){if(EnteredFrame&&Frame==1)return;Frame++;EnteredFrame=true;return;}Kind=AttackKind.DiveFall;Frame=1;EnteredFrame=true;}
            else{Frame=Frame>=5?1:Frame+1;EnteredFrame=true;}
            m.Frame=70;m.AirAction=true;m.JumpSpeed=-1;for(int i=0;i<20;i++){m.Y+=3;if(map.Point(m.X,m.Y+foot))break;if(enemyProbe!=null&&enemyProbe(m.X,m.Y)){if(!DiveRw4)DiveOriginY=m.Y;break;}}
        }
        public void StartSpin(OriginalMotor m){Serial++;Kind=m.Airborne?AttackKind.SpinWait:AttackKind.SpinGround;Active=true;Frame=1;EnteredFrame=true;Delay=0;SpinCycles=0;SpinDelay=m.Airborne?5:18;m.Speed=0;m.Combat=0;if(m.Airborne){m.AirAction=true;m.Frame=70;}else{m.Action=true;m.Frame=170;}}
        public void TickSpin(double attackSpeed,OriginalMotor m){
            if(m.Frame!=ExpectedState||Kind!=AttackKind.SpinGround&&!m.Airborne){m.SpinFreeze=false;Cancel();return;}
            if(Kind==AttackKind.SpinGround){if(Frame==8){Kind=AttackKind.SpinWait;Frame=1;EnteredFrame=true;}else{if(EnteredFrame&&Frame==1)return;Frame++;EnteredFrame=true;if(Frame==8){m.Airborne=true;m.Speed=5*m.Facing;m.JumpSpeed=4;}return;}}
            if(Kind==AttackKind.SpinWait){m.Frame=70;m.AirAction=true;if(--SpinDelay<=0){Kind=AttackKind.SpinLoop;Frame=1;EnteredFrame=true;m.SpinFreeze=true;}return;}
            Frame++;EnteredFrame=true;if(Frame==2){SpinSoundThisTick=true;Frame=SpinBranch(attackSpeed);}
            if(Frame==9||Frame==17||Frame==24||Frame==30||Frame==42||Frame==53){Frame=1;return;}
            if(Frame==8||Frame==16||Frame==23||Frame==29||Frame==41||Frame==52){SpinCycles++;if(SpinCycles>=3){Active=false;FinishedThisTick=true;m.AirAction=false;m.SpinFreeze=false;}}
        }
        public void StartUpper(OriginalMotor m,IOriginalMap map){Serial++;Kind=m.Airborne?AttackKind.UpperAirWindup:AttackKind.UpperGround;Active=true;Frame=1;EnteredFrame=true;Delay=4;m.Speed=0;m.Combat=0;if(m.Airborne){m.AirAction=true;m.UpperWindup=true;m.Frame=70;}else{m.Action=true;m.AirAction=false;m.Frame=160;}if(!map.Point(m.X+m.Facing,m.Y))m.X+=m.Facing;}
        public void TickUpper(double attackSpeed,OriginalMotor m,IOriginalMap map){
            if(m.Frame!=ExpectedState||Kind!=AttackKind.UpperGround&&!m.Airborne){m.UpperWindup=false;Cancel();return;}
            if(Kind==AttackKind.UpperRise)m.Speed=0;
            if(Frame==6&&Kind!=AttackKind.UpperRise){Kind=AttackKind.UpperRise;Frame=1;EnteredFrame=true;m.UpperWindup=false;m.Airborne=m.AirAction=true;m.Frame=70;m.Speed=0;m.JumpSpeed=5.8;return;}
            if(Delay>0){Delay-=.5+attackSpeed/10;return;}Frame++;EnteredFrame=true;
            if(Kind==AttackKind.UpperRise){if(Frame>=15){Frame=15;Active=false;FinishedThisTick=true;m.AirAction=false;}else if(Frame>=11)Delay=17-Frame;return;}
            bool ground=Kind==AttackKind.UpperGround;double move=Frame==2?1:Frame==3?ground?2:1:Frame==4?2:Frame==5?ground?22:18:0;
            if(move!=0&&!map.Point(m.X+move*m.Facing,m.Y))m.X+=move*m.Facing;
            if(Frame<6)Delay=Frame==2?ground?4:3:Frame==3?3:Frame==4?ground?3:2:4;
            else if(ground){m.Airborne=true;m.JumpSpeed=6;}
        }
        public void StartDash(OriginalMotor motor){Serial++;Kind=AttackKind.Dash;Active=true;Frame=1;EnteredFrame=true;Delay=0;motor.Action=true;motor.AirAction=false;motor.Rush=false;motor.Speed=15*motor.Facing;motor.IceSpeed=10*motor.Facing;motor.RightTap=motor.LeftTap=10;motor.Frame=200;}
        public void StartThrust(OriginalMotor motor){Serial++;Kind=AttackKind.Thrust;Active=true;Frame=1;EnteredFrame=true;Delay=4;motor.Speed=0;motor.Action=true;motor.Combat=0;motor.Frame=140;}
        public void ThrustToCombo(OriginalMotor motor,int direction,IOriginalMap map,AttackFrame[] frames){if(direction!=0)motor.Facing=direction;Start(motor,frames);Enter(16,motor,direction,map,frames);}
        public void Tick(bool press,double attackSpeed,int direction,OriginalMotor motor,IOriginalMap map,AttackFrame[] frames){
            if(!Active)return;
            if(Kind==AttackKind.Charge){TickCharge(motor,map);return;}
            if(IsSpin){TickSpin(attackSpeed,motor);return;}
            if(IsUpper){TickUpper(attackSpeed,motor,map);return;}
            if(Kind==AttackKind.Dash){if(motor.Frame!=200){Cancel();return;}if(EnteredFrame&&Frame==1)return;Frame++;EnteredFrame=true;if(Frame==11)motor.Speed=6*motor.Facing;if(Frame>=49){Frame=49;Active=false;FinishedThisTick=true;motor.Action=false;}return;}
            if(Kind==AttackKind.Thrust){if(motor.Frame!=140){Cancel();return;}if(Delay>0){Delay-=.5+attackSpeed/10;return;}Frame++;EnteredFrame=true;var step=ThrustFrames[Frame-1];if(step.move!=0&&!map.Point(motor.X+step.move*motor.Facing,motor.Y))motor.X+=step.move*motor.Facing;if(step.release){Active=false;FinishedThisTick=true;motor.Action=false;motor.Frame=50;}else Delay=step.delay;return;}
            if(Kind!=AttackKind.Ground){TickAuxiliary(attackSpeed,direction,motor,frames);return;}
            if(motor.Frame!=80){Active=false;return;}
            if(press){int next=Frame==5?7:Frame==9?11:Frame==14?16:0;if(next>0)Enter(next,motor,direction,map,frames);}
            if(Delay<=0)Enter(Frame+1,motor,direction,map,frames);else Delay-=.5+attackSpeed/10;
        }
        void TickAuxiliary(double attackSpeed,int direction,OriginalMotor motor,AttackFrame[] frames){
            if(Kind==AttackKind.Air?(!motor.Airborne||motor.Frame!=70||!motor.AirAction):motor.Frame!=150){Cancel();return;}
            if(Delay>0){Delay-=.5+attackSpeed/10;return;}
            Frame++;var info=frames[Frame-1];if(info.release){Active=false;FinishedThisTick=true;if(Kind==AttackKind.Air)motor.AirAction=false;else{motor.Action=false;motor.Frame=50;}return;}
            Delay=info.delay;if(Kind==AttackKind.Counter&&Frame==3&&direction==motor.Facing)motor.Speed=2*motor.Facing;
        }
        void Enter(int frame,OriginalMotor motor,int direction,IOriginalMap map,AttackFrame[] frames){Frame=frame;if(frame>frames.Length){Active=false;motor.Action=false;motor.Frame=50;return;}var info=frames[frame-1];if(!info.release)Delay=info.delay;
            if(info.move>0&&!map.Point(motor.X+info.move*motor.Facing,motor.Y))motor.X+=info.move*motor.Facing;
            if(frame==2&&direction==motor.Facing)motor.Speed=motor.Facing;
            if(frame==7&&direction==motor.Facing)motor.Speed=1.5*motor.Facing;
            if(frame==8&&direction==motor.Facing)motor.Speed=motor.Facing;
            if(frame==12&&direction==motor.Facing)motor.Speed=1.5*motor.Facing;
            if(frame==13&&direction==motor.Facing)motor.Speed=motor.Facing;
            if(info.release){Active=false;motor.Action=false;motor.Frame=50;}
        }
    }
    public sealed class OriginalCancels {
        public bool AttackTrained,JumpTrained,GuardTrained,HitWindow,JumpReady,GuardReady;
        public int HitAge;public bool JumpedThisTick,GuardedThisTick,LinkedThisTick;
        public bool VisualRequested;public double VisualX,VisualY,VisualFacing;public int LinkSourceState;public string LinkTarget;
        void ClearTransition(){VisualRequested=false;LinkSourceState=0;LinkTarget=null;}
        public void RecordLink(OriginalMotor m,bool rage,string target){if(!m.Action)return;LinkSourceState=m.Frame;LinkTarget=target;LinkedThisTick=target!="CG";VisualRequested=!rage&&(GuardReady||JumpReady||HitWindow);VisualX=m.X;VisualY=m.Y;VisualFacing=m.Facing;}
        public void Reset(){ClearTransition();HitWindow=JumpReady=GuardReady=false;HitAge=0;JumpedThisTick=GuardedThisTick=LinkedThisTick=false;}
        public void BeginTick(int state){ClearTransition();JumpedThisTick=GuardedThisTick=LinkedThisTick=false;if(HitWindow){HitAge++;if(HitAge>=18||!AttackTrained||state>=220&&state<=250)HitWindow=false;}else HitAge=0;}
        public void ConfirmHit(){HitWindow=true;HitAge=0;}
        public void AttackPermissions(int state,int frame){if(state==80){bool window=frame==5||frame==9||frame==14||frame==22;JumpReady=window&&JumpTrained;GuardReady=window&&GuardTrained;}else GuardReady=false;}
        public void LateRecoveryPermission(int state){if(state==110||state==120)GuardReady=GuardTrained;}
        public void ClearTraining(){AttackTrained=JumpTrained=GuardTrained=false;Reset();}
    }
    public sealed class OriginalActionLatch {
        public bool Locked;public void Release(){Locked=false;}
        public void Take(bool attack,bool thrust,bool upper,bool spin,bool directional,out bool a,out bool s,out bool w,out bool q){Take(attack,thrust,upper,directional,out a,out s,out w);q=false;if(spin&&!Locked){q=true;Locked=true;}}
        public void Take(bool attack,bool thrust,bool upper,bool directional,out bool a,out bool s,out bool w){if(directional){Take(attack,thrust,upper,out a,out s,out w);return;}Take(attack,false,upper,out a,out s,out w);if(thrust&&!Locked){s=true;Locked=true;}}
        public void Take(bool attack,bool thrust,bool upper,out bool a,out bool s,out bool w){Take(attack,thrust,out a,out s);w=false;if(upper&&!Locked){w=true;Locked=true;}}
        public void Take(bool attack,bool thrust,out bool a,out bool s){a=s=false;if(attack&&!Locked){a=true;Locked=true;}if(thrust&&!Locked){s=true;Locked=true;}}
    }
    public enum RecoveryPhase {None,GroundHit,AirHit,Launched,Down,DashRecoil}
    public sealed class OriginalRecovery {
        readonly OriginalMotor motor;
        public RecoveryPhase Phase;public int PoseFrame,AirHitTicks,EscapeUses,GetUpTicks;
        public bool EscapeTrained,Frozen,EscapedThisTick;public double EscapeX,EscapeY;
        public bool Active=>Phase!=RecoveryPhase.None;
        public bool JumpAllowed=>Phase==RecoveryPhase.Down&&motor.DownJumpAllowed;
        public OriginalRecovery(OriginalMotor motor){this.motor=motor;}
        public void Reset(){Phase=RecoveryPhase.None;PoseFrame=AirHitTicks=EscapeUses=GetUpTicks=0;EscapedThisTick=Frozen=false;motor.DownJumpAllowed=false;motor.SpinFreeze=motor.UpperWindup=motor.DashRecoil=false;}
        public void Hit(bool alive,bool forced,double horizontal,double vertical,bool firstHitPose){
            var m=motor;m.SpinFreeze=m.UpperWindup=m.DashRecoil=false;int carry=m.ActionTicks;GetUpTicks=carry;Phase=RecoveryPhase.None;PoseFrame=1;AirHitTicks=carry;EscapeUses=1;m.CrouchJumpAllowed=m.DownJumpAllowed=false;m.Rush=false;m.Combat=0;m.Speed=m.IceSpeed=horizontal;
            if(!alive){forced=true;if(Math.Abs(horizontal)<3)horizontal=-3*m.Facing;}
            if(forced){Phase=RecoveryPhase.Launched;m.Action=true;m.Frame=120;m.Y-=3;m.JumpSpeed=vertical;m.Knockdown=true;m.KnockSpeed=horizontal;}
            else {m.Knockdown=false;if(m.Airborne){Phase=RecoveryPhase.AirHit;m.AirAction=true;m.JumpSpeed=2.5;m.Frame=70;}else{Phase=RecoveryPhase.GroundHit;m.Action=true;m.Frame=firstHitPose?100:110;}}
        }
        public void BeginDashRecoil(){Phase=RecoveryPhase.DashRecoil;PoseFrame=1;motor.DashRecoil=true;motor.Knockdown=true;motor.KnockSpeed=-3*motor.Facing;motor.JumpSpeed=3;motor.Rush=false;motor.AirAction=motor.Action=motor.Airborne=true;motor.Y-=3;motor.Frame=70;}
        public void BeginTick(bool alive){
            EscapedThisTick=false;
            if(Phase==RecoveryPhase.GroundHit){if(++PoseFrame>=16){Phase=RecoveryPhase.None;motor.Action=false;motor.Frame=50;}}
            else if(Phase==RecoveryPhase.AirHit){AirHitTicks++;motor.ActionTicks=AirHitTicks;if(AirHitTicks>=15){Phase=RecoveryPhase.None;motor.AirAction=false;motor.ActionTicks=AirHitTicks=0;}}
            else if(Phase==RecoveryPhase.Down){PoseFrame=Math.Min(60,PoseFrame+1);if(alive&&PoseFrame>=10)motor.DownJumpAllowed=true;}
        }
        public void AfterBegin(){if(Phase==RecoveryPhase.Down&&motor.Frame!=130)Phase=RecoveryPhase.None;}
        public void GuardCancel(){if(!motor.Knockdown)Phase=RecoveryPhase.None;}
        public void AfterStance(bool alive){
            if(Phase==RecoveryPhase.Down&&PoseFrame==59&&alive){Phase=RecoveryPhase.None;motor.Frame=30;motor.Action=true;motor.CrouchFrame=35;motor.CrouchTicks=GetUpTicks=motor.ActionTicks;motor.CrouchJumpAllowed=motor.DownJumpAllowed;motor.DownJumpAllowed=false;}
        }
        public void BeforeCollision(bool alive,bool jump,ref double stamina){
            bool eligible=!Frozen&&(Phase==RecoveryPhase.GroundHit&&(motor.Frame==100||motor.Frame==110)||Phase==RecoveryPhase.AirHit&&motor.Frame==70||Phase==RecoveryPhase.Launched&&motor.Frame==120&&motor.Airborne);
            if(!eligible)return;
            // Hitrecover checks the old gongjun_num, then its caller resets it on SPACE release.
            if(alive&&EscapeTrained&&EscapeUses==0&&jump&&stamina>15){
                stamina-=15;EscapeUses=1;EscapeX=motor.X;EscapeY=motor.Y;EscapedThisTick=true;Phase=RecoveryPhase.None;
                motor.Speed/=2;motor.JumpSpeed=4;motor.Action=motor.AirAction=motor.Knockdown=false;motor.Frame=70;
            }
            if(!jump)EscapeUses=0;
        }
        public void AfterPhysics(){
            if(Phase==RecoveryPhase.DashRecoil&&!motor.Airborne){Phase=RecoveryPhase.None;motor.DashRecoil=motor.Knockdown=motor.Action=motor.AirAction=false;}
            if(Phase==RecoveryPhase.Launched&&motor.Frame==130){Phase=RecoveryPhase.Down;PoseFrame=1;motor.Action=true;motor.AirAction=false;}
            else if(Phase==RecoveryPhase.Launched&&!motor.Knockdown)Phase=RecoveryPhase.None;
            else if(Phase==RecoveryPhase.AirHit&&!motor.Airborne){Phase=RecoveryPhase.None;motor.AirAction=false;motor.Action=false;}
        }
    }
    // Shared by keyboard play, timed animation preview and recorded-input verification.
    public sealed class OriginalMagicShot {
        public double X,Y,Angle,Speed,Sign,Scale=1;public int Remaining=30;public bool Removed,WallThisTick;
        public void Tick(IOriginalMap map){WallThisTick=false;if(Removed)return;Speed-=.7*Sign;double r=Angle*Math.PI/180;X+=Math.Cos(r)*Speed;Y+=Math.Sin(r)*Speed;Remaining--;if(map.Point(X,Y)){Remaining=0;WallThisTick=true;}if(Remaining<=0)Removed=true;}
    }
    public sealed class OriginalMagic1 {
        public int BaseLevel,Frame;public double Level=1,Delay;public bool Active,Air,AirFinishedThisTick,CastThisTick,FireSoundThisTick;
        public readonly List<OriginalMagicShot> Shots=new List<OriginalMagicShot>();
        public static double Damage(double attack,double elementDamage,double level,bool hit2){double a=Math.Min(attack+elementDamage/3,50*level);return (a*1.5+a*.5*level)*(hit2?.75:1);}
        public void Reset(){Active=Air=AirFinishedThisTick=CastThisTick=FireSoundThisTick=false;Frame=0;Delay=0;Shots.Clear();}
        public void Cancel(){Active=false;}
        public bool TryStart(OriginalMotor m,int direction,bool down,ref double power){
            if(BaseLevel<1||power<25)return false;
            if(m.Airborne){if(m.Frame!=70||m.AirAction)return false;if(direction!=0)m.Facing=direction;Air=true;m.AirAction=true;Frame=1;Delay=13;}
            else {if(direction!=0||down)return false;Air=false;m.Action=true;m.Speed=0;m.Rush=false;m.Frame=220;Frame=1;Delay=0;}
            power-=25;Active=CastThisTick=true;m.Combat=0;return true;
        }
        void Emit(OriginalMotor m,int index,bool air){double[] offsets={20,23,24,26};double angle=air?(index==0?(Level>=4?22.5:Level>=3?15:Level>=2?7.5:0):index==1?(Level>=4?7.5:Level>=3?0:-7.5):index==2?(Level>=4?-7.5:-15):-22.5):index==0?(Level>=4?-45:Level>=3?-30:Level>=2?-15:0):index==1?(Level>=4?-30:Level>=3?-15:0):index==2?(Level>=4?-15:0):0;Shots.Add(new OriginalMagicShot{X=m.X+offsets[index]*m.Facing,Y=m.Y-5+5*index,Angle=angle*m.Facing,Speed=20*m.Facing,Sign=m.Facing,Scale=1+.1*Level});}
        public void BeginTick(OriginalMotor m){Shots.Clear();AirFinishedThisTick=CastThisTick=FireSoundThisTick=false;if(!Active||Air)return;if(m.Frame!=220){Active=false;return;}Frame++;if(Frame>=19&&Frame<=22&&(Frame==19||Level>=Frame-18)){Emit(m,Frame-19,false);if(Frame==19)FireSoundThisTick=true;}if(Frame>=42){Active=false;m.Action=false;m.Frame=50;}}
        public void TickAir(OriginalMotor m){if(!Active||!Air)return;if(m.Frame!=70){Active=false;return;}if(!m.Airborne)return;if(Delay>0){Delay--;return;}Frame++;if(Frame==2){Delay=0;for(int i=0;i<4;i++)if(i==0||Level>=i+1)Emit(m,i,true);FireSoundThisTick=true;}else if(Frame==3||Frame==4)Delay=3;else if(Frame==5)Delay=15;else if(Frame>=6){m.AirAction=false;Active=false;AirFinishedThisTick=true;}}
        public void AfterPhysics(OriginalMotor m){if(!Active||!Air||m.Airborne)return;if(Frame==1){Air=false;Frame=16;Delay=0;m.Action=true;m.Frame=220;m.Speed*=.7;}else Active=false;}
    }
    // player_control.as:669..715 and1157..1197. Magic on E release is a later subsystem.
    public sealed class OriginalBoost {
        public double Charge;public int Elapsed,MagicNumber;public bool Active,Latched,Frozen,StartedThisTick,EndedThisTick,ModifiersThisTick,ReleaseRequestedThisTick;
        public void Reset(){Charge=0;Elapsed=MagicNumber=0;Active=Latched=Frozen=StartedThisTick=EndedThisTick=ModifiersThisTick=ReleaseRequestedThisTick=false;}
        public void Death(){Active=false;}
        public void Step(bool held,bool alive,int state,bool set7,double baseMaxStamina,ref double power,ref double stamina){
            StartedThisTick=EndedThisTick=ModifiersThisTick=ReleaseRequestedThisTick=false;
            if(alive){
                if(Charge>=45){if(!Latched){Active=Latched=true;StartedThisTick=true;}Charge=0;}
                if(held&&!Frozen){if(MagicNumber==0&&power==100&&!Latched)Charge++;else Charge=.5;}
                else if(Charge>0&&!Latched&&(state<220||state>240)){Charge=0;ReleaseRequestedThisTick=true;}
                else Charge=0;
            }
            if(!alive)Death();
            ModifiersThisTick=Active;
            if(Active){Elapsed++;power-=set7?1.0/18:1.0/6;if(power<=0){Active=false;power=0;Elapsed=0;EndedThisTick=true;}stamina=set7?666:baseMaxStamina;}
            else if(Latched)Latched=false;
        }
    }
    // Bow types1..5. Accessory and boost branches require separate source verification.
    public sealed class OriginalBow {
        public bool Boosted,InfiniteArrows;public int Type,Arrows=20,MaxArrows=20,Level=1,SpeedLevel=1,ReloadLevel=10;
        public int Frame,LegState=1,LegFrame=1;public double Delay,Angle,OffsetX,OffsetY=-19.6,ShotX,ShotY,ShotAngle,ShotSpeed;
        public bool Active,FiredThisTick,DrawSoundThisTick;
        public double DamageLevel=>Level*(Type>=5?.8:Type>=3?1.3:Type>=2?1.1:1);
        public double ShotScale=>Type>=5?1.8:Type>=4?1.5:Type>=3?1.35:Type>=2?1.2:1;
        public double ReloadDecrement=>.5+(ReloadLevel*(Type==4?1.5:1)+(Boosted?5:0))*.1;
        public void Reset(){Active=FiredThisTick=DrawSoundThisTick=false;Frame=0;Angle=Delay=0;LegState=LegFrame=1;Arrows=MaxArrows;}
        void Enter(int frame){Frame=frame;if(frame==18||frame==37||frame==40)DrawSoundThisTick=true;if(frame==36)Delay=15;else if(frame>=37&&frame<=42)Delay=4;}
        public void Tick(OriginalMotor m,int direction,bool held,bool up,bool down,bool cancel,bool alive){
            FiredThisTick=DrawSoundThisTick=false;
            if(Active&&m.Frame!=260)Active=false;
            bool started=false;
            if(!Active&&held&&!cancel&&alive&&Type>=1&&Type<=5&&(InfiniteArrows||Arrows>0)&&!m.Action&&!m.Airborne&&m.Frame!=60){Active=true;started=true;Frame=1;Angle=Delay=0;LegState=LegFrame=1;m.Speed/=2;m.Combat=0;m.Action=true;m.Rush=false;m.Frame=260;}
            if(!Active)return;
            if(!started&&(Frame<30||Frame>=31&&Frame<36))Enter(Frame+1);
            int leg=direction==0?1:direction==m.Facing?10:20;
            if(leg!=LegState){LegState=leg;LegFrame=1;}else if(!started&&leg!=1)LegFrame=LegFrame%(leg==10?45:33)+1;
            if(direction!=0)m.Speed=m.IceSpeed=m.MovementMaxSpeed*(leg==10?.4:.6)*direction;
            OffsetX=0;OffsetY=-19.6;
            if(leg==10){OffsetX=1.85;OffsetY=LegFrame>=31?-17.6:LegFrame>=16?-18.35:-17.85;}
            if(leg==20){OffsetX=LegFrame>=27?-2.2:LegFrame>=20?-3.2:LegFrame>=14?-4.7:LegFrame>=8?-2.2:-1.45;OffsetY=LegFrame>=27?-18.55:LegFrame>=20?-19.3:LegFrame>=14?-20.3:LegFrame>=8?-22.3:-22.55;}
            if(Frame>=30){m.ActionTicks++;double step=m.ActionTicks>=50?1:m.ActionTicks>=40?1.2:m.ActionTicks>=30?1.5:m.ActionTicks>=20?1.8:2;if(up)Angle=Angle<=-45?-45:Angle-step;if(down)Angle=Angle>=28?28:Angle+step;}else Angle=0;
            if(Frame>=36&&Frame<43){if(Delay<=0)Enter(Frame+1);else Delay-=ReloadDecrement;}else if(Frame<36)Delay=0;
            if(cancel||!InfiniteArrows&&Arrows==0||!alive){Active=false;m.Action=false;m.ActionTicks=0;m.Frame=m.Combat==-1?1:50;return;}
            if((Frame==30||Frame==43)&&held){m.ActionTicks=0;Enter(31);if(!InfiniteArrows)Arrows--;FiredThisTick=true;ShotSpeed=(13+SpeedLevel)*(Type==3?1.5:1);ShotAngle=m.Facing==1?Angle:180-Angle;double launch=(m.Facing==1?Angle-26:180-Angle+26)*Math.PI/180;ShotX=m.X-OffsetX*m.Facing+m.Speed+Math.Cos(launch)*19;ShotY=m.Y+OffsetY+Math.Sin(launch)*19;}
        }
    }
    public sealed class OriginalArrow {
        public double StageRight=800;
        public double X,Y,Angle,Speed=14,Scale=1,Gravity=.15,YSpeed=-.15,Rotation,HitRotation,PreviousSpeed,PreviousYSpeed;
        public bool Visible,Removed,Spent,WallThisTick;public int Frame=1,RemovalTicks,BowType=1,HitCount;
        public void Hit(){Frame=2;Spent=true;RemovalTicks=86;}
        public void Tick(IOriginalMap map){WallThisTick=false;if(Removed)return;
            if(X>=StageRight||X<=0||Y<0||Y>480){Frame=2;Removed=true;}
            if(!Visible){PreviousSpeed=Speed;HitCount=BowType>=5?3:0;Visible=true;}
            double r=Angle*Math.PI/180,c=Math.Cos(r),s=Math.Sin(r);
            if(Speed>0){Rotation=Math.Atan2(s*Speed-YSpeed,c*Speed)*180/Math.PI+180;if(Frame==1)HitRotation=-Rotation;}
            X+=c*Speed;Y+=s*Speed-YSpeed;YSpeed-=Gravity;
            if(map.Point(X+c*Speed/2,Y+s*Speed/2-YSpeed)){WallThisTick=Frame==1;Speed=Gravity=YSpeed=0;Frame=2;HitCount=0;Spent=true;}
            if(Spent){if(HitCount>0){HitCount--;Frame=1;HitRotation=0;RemovalTicks=0;PreviousYSpeed=YSpeed;Speed=YSpeed=Gravity=0;Spent=false;}else RemovalTicks++;}
            else {Speed=PreviousSpeed;Gravity=.15;if(PreviousYSpeed!=0){YSpeed=PreviousYSpeed;PreviousYSpeed=0;}}
            if(RemovalTicks>=88)Removed=true;if(Removed)Frame=2;
        }
    }
    public sealed class OriginalController {
        public readonly OriginalMagic1 Magic=new OriginalMagic1();public readonly OriginalMagic2 Magic2=new OriginalMagic2();public readonly OriginalMagic3 Magic3=new OriginalMagic3();public readonly OriginalBoost Boost=new OriginalBoost();public readonly OriginalBow Bow=new OriginalBow();public readonly OriginalMotor Motor=new OriginalMotor();public readonly OriginalAttack Attack=new OriginalAttack();
        public readonly OriginalRecovery Recovery;readonly Action afterStance,beforeCollision;bool stepAlive,stepJump;
        public readonly OriginalCancels Cancels=new OriginalCancels();public double PowerGauge=100;public int ChargeLevel;public int DiveLevel;public bool WeaponRw3,WeaponRw4,GuillotineArmed;public double DiveFootOffset=32.5;public Func<double,double,bool> DiveEnemyProbe;public int MinimumSpinUses,MinimumUpperUses;public int SpinLevel,SpinUses;public double SpinWeaponBonus;public int SpinLimit=>Math.Max(MinimumSpinUses,(SpinLevel+SpinWeaponBonus>=7?2:1)+(ExtraUpperUse?1:0));public int UpperLevel,UpperUses;public double UpperWeaponBonus;public bool ExtraUpperUse;public int UpperLimit=>Math.Max(MinimumUpperUses,(UpperLevel+UpperWeaponBonus>=7?2:1)+(ExtraUpperUse?1:0));public int ThrustLevel,DashLevel;public bool DashGuardReady,DashContactPending;public Action DashContactResponse;public double WeaponAttackSpeed=10,CancelCostThisTick;
        readonly OriginalCatalog catalog;public readonly IOriginalMap Map;
        public double Stamina=double.PositiveInfinity;
        public OriginalController(OriginalCatalog catalog,IOriginalMap map){this.catalog=catalog;Map=map;Motor.Reset();Recovery=new OriginalRecovery(Motor);afterStance=()=>{Recovery.AfterStance(stepAlive);if(Motor.Frame==40&&Motor.GuardPoseFrame==1)Cancels.JumpReady=true;else if(Motor.Frame==30)Cancels.JumpReady=Motor.CrouchJumpAllowed;else if(Motor.Frame==130&&Motor.DownJumpAllowed)Cancels.JumpReady=true;};beforeCollision=()=>{if(Map.Point(Motor.X,Motor.Y+35)){UpperUses=SpinUses=0;GuillotineArmed=false;}Recovery.BeforeCollision(stepAlive,stepJump,ref Stamina);Cancels.LateRecoveryPermission(Motor.Frame);};}
        public double StaminaRegen=1;
        public void Reset(bool preserveBoost=false){if(!preserveBoost)Boost.Reset();Magic.Reset();Magic2.Reset();Magic3.Reset();Bow.Reset();Motor.Reset();Motor.GuardPoseFrame=1;Motor.KnockSpeed=0;Attack.Cancel();Recovery.Reset();Cancels.Reset();Stamina=double.PositiveInfinity;CancelCostThisTick=0;DashGuardReady=DashContactPending=false;UpperUses=SpinUses=0;GuillotineArmed=false;PowerGauge=100;}
        public void Step(int direction,bool jump,bool guard,bool attackPress,double attackSpeed,bool jumpReleased=false,bool crouchHeld=false,double stamina=double.PositiveInfinity,double maxStamina=100,bool alive=true,bool thrustPress=false,bool attackHeld=false,bool upperPress=false,bool spinPress=false,bool bowHeld=false,bool bowCancel=false){
            DashGuardReady=Attack.Active&&(Motor.Frame==200&&Attack.Kind==AttackKind.Dash&&Attack.Frame<=26||Motor.Frame==210&&Attack.Kind==AttackKind.Charge&&Attack.Frame<=12);
            Attack.PrepareTick();
            Cancels.BeginTick(Motor.Frame);CancelCostThisTick=0;bool resources=!double.IsPositiveInfinity(stamina);Stamina=stamina;
            stepAlive=alive;stepJump=jump;Recovery.BeginTick(alive);
            int oldState=Motor.Frame;bool cj=alive&&!Recovery.Active&&(Cancels.JumpReady||Motor.DownJumpAllowed);
            Motor.BeginStep(direction,alive&&jump&&(!Recovery.Active||Recovery.JumpAllowed),jumpReleased,cj,Attack.Active&&Attack.Kind==AttackKind.DiveFall&&!Motor.Airborne);if(Attack.Active&&Attack.Kind==AttackKind.DiveFall&&!Motor.Airborne)Attack.LandDive(Motor);Recovery.AfterBegin();Magic.TickAir(Motor);
            if(Motor.Frame==60&&oldState!=60){Cancels.JumpedThisTick=cj&&oldState==80;Cancels.JumpReady=false;}
            double guardCost=5+(10-WeaponAttackSpeed);
            if(alive&&!Motor.Airborne&&!jump&&guard&&Cancels.GuardReady&&Stamina>=guardCost){Stamina-=guardCost;CancelCostThisTick=guardCost;Cancels.RecordLink(Motor,Boost.ModifiersThisTick,"CG");Cancels.GuardedThisTick=true;Cancels.GuardReady=false;Attack.Cancel();Recovery.GuardCancel();Motor.Frame=40;Motor.Action=true;Motor.Combat=0;Motor.Rush=false;Motor.GuardPoseFrame=1;Motor.GuardTicks=Motor.ActionTicks;}
            // Source rest regeneration occurs before attack input; general regeneration precedes guard/down entry.
            if(resources&&!Motor.Action&&!Motor.Airborne&&Motor.Speed==0&&Motor.Combat==-1)Stamina+=maxStamina*StaminaRegen/200;
            if(Attack.Active&&Motor.Frame!=Attack.ExpectedState)Attack.Cancel();
            if(attackPress&&alive&&!Recovery.Active){
                if(!Motor.Airborne&&Motor.Frame!=60&&Motor.Rush&&DashLevel>=1&&Stamina>=1){Stamina-=1;Cancels.JumpReady=Cancels.GuardReady=false;Attack.StartDash(Motor);}
                else if(Motor.Airborne&&!Motor.AirAction&&!Motor.Knockdown)Attack.StartAir(Motor,catalog.airFrames);
                else if(!Motor.Airborne&&Motor.Frame==40&&Motor.GuardPoseFrame>=4)Attack.StartCounter(Motor,catalog.counterFrames);
                else if(!Motor.Airborne&&Motor.Frame==150&&Attack.Active&&Attack.Frame>=7)Attack.CounterToCombo(direction,Motor,Map,catalog.attackFrames);
                else if(!Motor.Action&&!Motor.Airborne&&Motor.Frame!=60)Attack.Start(Motor,catalog.attackFrames);
            }
            Cancels.AttackPermissions(Motor.Frame,Attack.Frame);
            if(alive&&Motor.Airborne&&!Recovery.Active&&thrustPress&&!Motor.AirAction&&DiveLevel>=1&&Stamina>=5+(10-WeaponAttackSpeed)){Stamina-=5+(10-WeaponAttackSpeed);CancelCostThisTick+=5+(10-WeaponAttackSpeed);if(direction!=0)Motor.Facing=direction;Attack.StartDive(Motor,WeaponRw4,WeaponRw3&&GuillotineArmed);}
            double upperCost=(Motor.Airborne?20:15)+(10-WeaponAttackSpeed);
            if(alive&&(!Recovery.Active||!Motor.Airborne&&Cancels.HitWindow)&&upperPress&&UpperLevel>=1&&UpperUses<UpperLimit&&(Motor.Airborne?!Motor.AirAction:!Motor.Action||Cancels.HitWindow)&&Stamina>=upperCost){
                Stamina-=upperCost;CancelCostThisTick+=upperCost;Cancels.RecordLink(Motor,Boost.ModifiersThisTick,"W");Cancels.HitWindow=false;UpperUses++;Recovery.GuardCancel();if(direction!=0)Motor.Facing=direction;Attack.StartUpper(Motor,Map);
            }
            bool chargeRequest=alive&&!Motor.Airborne&&thrustPress&&direction!=0&&Motor.Rush&&ChargeLevel>=1;
            if(chargeRequest&&PowerGauge>=33){PowerGauge-=33;Attack.StartCharge(Motor);}
            // Repeating an active thrust belongs to naming effects, not the basic skill.
            if(!chargeRequest&&alive&&!Motor.Airborne&&thrustPress&&Motor.Frame!=140&&ThrustLevel>=1&&(!Motor.Action||Cancels.HitWindow)&&Stamina>=10+(10-WeaponAttackSpeed)){
                bool link=Motor.Action;Stamina-=10+(10-WeaponAttackSpeed);CancelCostThisTick+=10+(10-WeaponAttackSpeed);Cancels.RecordLink(Motor,Boost.ModifiersThisTick,"S");Cancels.HitWindow=false;Cancels.LinkedThisTick=link;if(direction!=0)Motor.Facing=direction;Recovery.GuardCancel();Attack.StartThrust(Motor);
            }
            if(alive&&Motor.Airborne&&spinPress&&!Recovery.Active&&!Motor.AirAction&&SpinLevel>=1&&SpinUses<SpinLimit&&WeaponRw3)GuillotineArmed=true;
            double spinCost=(Motor.Airborne?15:8)+(10-WeaponAttackSpeed);
            if(alive&&(!Recovery.Active||!Motor.Airborne&&Cancels.HitWindow)&&spinPress&&SpinLevel>=1&&SpinUses<SpinLimit&&(Motor.Airborne?!Motor.AirAction:!Motor.Action||Cancels.HitWindow)&&Stamina>=spinCost){Stamina-=spinCost;CancelCostThisTick+=spinCost;Cancels.RecordLink(Motor,Boost.ModifiersThisTick,"Q");Cancels.HitWindow=false;SpinUses++;Recovery.GuardCancel();if(WeaponRw3)GuillotineArmed=true;Attack.StartSpin(Motor);}
            if(alive&&Attack.Active&&Attack.Kind==AttackKind.Thrust&&(Attack.Frame==8||Attack.Frame==9)&&(attackHeld||attackPress))Attack.ThrustToCombo(Motor,direction,Map,catalog.attackFrames);
            var frames=Attack.Kind==AttackKind.Air?catalog.airFrames:Attack.Kind==AttackKind.Counter?catalog.counterFrames:catalog.attackFrames;
            if(!Motor.Airborne&&DashContactPending){DashContactPending=false;DashContactResponse?.Invoke();}
            if(Attack.Active&&Attack.IsDive)Attack.TickDive(attackSpeed,Motor,Map,DiveFootOffset,DiveEnemyProbe);else Attack.Tick(attackPress,attackSpeed,direction,Motor,Map,frames);
            Bow.Tick(Motor,direction,bowHeld,guard,crouchHeld,bowCancel||jump||attackPress||thrustPress||upperPress||spinPress,alive);
            if(Motor.Rush&&!Motor.Airborne)Cancels.JumpReady=true;Motor.ApplyRush(ref Stamina);
            if(resources){if(Stamina>=maxStamina)Stamina=maxStamina;else if(!Motor.Action&&!Motor.AirAction)Stamina+=maxStamina*StaminaRegen/500;else if(Motor.Frame==30)Stamina+=maxStamina*StaminaRegen/333;else if(Motor.Frame==80)Stamina+=maxStamina*StaminaRegen/750;}
            Motor.FinishStep(direction,guard&&alive&&!Recovery.Active,Map,crouchHeld&&alive&&!Recovery.Active,Stamina,afterStance,beforeCollision);Recovery.AfterPhysics();Magic.AfterPhysics(Motor);
            if(resources)Stamina=Math.Max(0,Math.Min(maxStamina,Stamina-Motor.StanceCost));
            if(Attack.Active&&(Attack.Kind==AttackKind.Air||Attack.IsUpper&&Attack.Kind!=AttackKind.UpperGround||Attack.IsSpin&&Attack.Kind!=AttackKind.SpinGround)&&!Motor.Airborne){Attack.Cancel();Motor.SpinFreeze=Motor.UpperWindup=Motor.AirAction=Motor.Action=false;}
        }
    }
}




