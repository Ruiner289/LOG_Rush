using System;
using System.Collections.Generic;
using System.Linq;
namespace LogRush.Original {
    public static class BossProjectileLifetimeChecks {
        public static ArenaReport Run(BossFanMotion fan,OriginalBattle world){
            var checks=new List<string>();Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            foreach(bool fanPattern in new[]{false,true})foreach(int phase in new[]{1,2,3}){
                var a=new BossRangedAttack(fan);a.StartMergedMagic1(fanPattern,800,350,1,.8,phase);for(int frame=1;frame<53;frame++)a.Tick(420,367,-10000,10000);
                var released=a.Shots.ToArray();int count=released.Length;check(count==(fanPattern?BossPhaseRules.Magic1FanCount(phase):1),"initial volley released before next action");
                a.CancelCast();check(!a.Casting&&a.Frame==0&&a.Shots.Count==count,"next non-orb action cancels windup without deleting released shots");
                var first=released[0];int age=first.Age;double x=first.X,y=first.Y;for(int n=0;n<5;n++)a.Tick(420,367,-10000,10000);
                check(first.Age==age+5&&(first.X!=x||first.Y!=y),"released shot keeps moving during next action");check(a.Shots.Count==count,"cancelled aimed volley does not emit its unfired shots");
                double oldFacing=first.Facing,oldOrigin=first.StartX,oldRate=first.MotionRate;
                a.StartMergedMagic1(!fanPattern,1100,280,-1,.8,1);check(released.All(s=>a.Shots.Contains(s)),"next magic1 cast also retains prior volley");check(a.Emitted==0&&a.Phase==1,"new cast counter and phase are independent of retained shots");a.Tick(1200,250,-10000,10000);
                check(first.Age==age+6&&first.Facing==oldFacing&&first.StartX==oldOrigin&&first.MotionRate==oldRate,"new origin facing and phase cannot retarget old volley");
                for(int frame=2;frame<53;frame++)a.Tick(1200,250,-10000,10000);
                check(a.Emitted==(!fanPattern?4:1),"new cast emits the correct count beside surviving older shots");
                a.CancelCast();for(int n=0;n<100;n++)a.Tick(1200,250,-10000,10000);check(released.Where(s=>s.Kog).All(s=>!a.Shots.Contains(s)),"old fan expires on its own authored timeline");a.Reset();check(!a.Casting&&a.Shots.Count==0,"death restart and map return can still clear all projectiles");
            }
            foreach(bool fanPattern in new[]{false,true}){
                world.Reset();world.ClearEnemies();world.HitDifficulty=OriginalHitDifficulty.Hardcore;world.UpdateBounds();var a=new BossRangedAttack(fan);a.StartMergedMagic1(fanPattern,800,350,1,.8,1);for(int n=1;n<53;n++)a.Tick(420,367,-10000,10000);a.CancelCast();var shot=a.Shots[0];shot.X=world.Player.Motor.X+3;shot.Y=(world.PlayerBody.Top+world.PlayerBody.Bottom)/2;double hp=world.HP;a.ResolveHits(world,.8);check(world.HP<hp&&!a.Shots.Contains(shot),"retained projectile still deals damage and is consumed on contact");
            }
            return new ArenaReport{passed=true,assertions=checks.Count,checks=checks.ToArray(),scope="Released magic1 projectile lifetime is independent from later cast cancellation, origin/facing/phase, continued damage and explicit encounter cleanup"};
        }
    }
    public static class BossTacticalChecks {
        public static ArenaReport Run(OriginalBattle world){
            var checks=new List<string>();Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            Func<int,BossBrain> create=seed=>new BossBrain(seed){TacticalEnabled=true,SlamEnabled=true};
            Func<BossBrain,double,double,double,int,BossDecision> tick=(b,x,target,targetY,phase)=>b.Tick(x,349,target,targetY,false,false,.8,60,1250,false,phase);
            Action<BossBrain,double,double> prepare=(b,x,target)=>{for(int i=0;i<60;i++)check(tick(b,x,target,367,1).Action==-1,"tactical encounter retains initial preparation");};
            Action<BossBrain,double,double> recover=(b,x,target)=>{b.Tick(x,349,target,367,true,false,.8,60,1250);for(int i=0;i<BossBrain.TacticalRecoveryTicks(b.LastAction,1);i++)check(tick(b,x,target,367,1).Action==-1,"active action has its full recovery before replacement");};
            var brain=create(42);prepare(brain,800,745);check(tick(brain,800,745,367,1).Action==0,"near grounded player receives melee");recover(brain,800,745);
            check(tick(brain,800,745,367,1).Action==0,"second close melee remains possible");recover(brain,800,745);
            check(tick(brain,800,745,367,1).Action==4&&brain.BackstepCooldown==210,"close melee sequence retreats with phase1 cooldown");recover(brain,1136,745);
            var follow=tick(brain,1136,745,367,1);check(!follow.Move&&(follow.Action==1||follow.Action==3||follow.Action==6),"long retreat follows with ranged pressure or gap-closing slam");
            brain=create(42);prepare(brain,1000,945);tick(brain,1000,945,367,1);recover(brain,1000,945);tick(brain,1000,945,367,1);recover(brain,1000,945);
            check(tick(brain,1000,945,367,1).Action==4,"meaningful partial wall-limited retreat is allowed");
            brain=create(42);prepare(brain,1230,1170);tick(brain,1230,1170,367,1);recover(brain,1230,1170);
            int corner=tick(brain,1230,1170,367,1).Action;check(corner==2||corner==3||corner==6,"cornered boss uses a special instead of a futile backstep or point-blank laser");
            for(int phase=1;phase<=3;phase++){
                brain=create(phase);for(int i=0;i<60;i++)tick(brain,800,100,367,phase);
                int last=-1;var kinds=new HashSet<int>();
                for(int cast=0;cast<30;cast++){
                    var d=tick(brain,800,100,367,phase);check(!d.Move&&(d.Action==1||d.Action==3||d.Action==6),"distant player gets a useful long-range action without slow approach");
                    check(d.Action!=last,"tactical specials never immediately repeat");last=d.Action;kinds.Add(d.Action);
                    var active=brain.Tick(800,349,100,367,true,false,.8,60,1250,false,phase);check(active.Action==-1&&!active.Move,"AI never replaces or moves an active attack");
                    for(int i=0;i<BossBrain.TacticalRecoveryTicks(last,phase);i++)check(tick(brain,800,100,367,phase).Action==-1,"per-phase recovery preserves a counterattack window");
                }
                check(kinds.Contains(1)&&kinds.Contains(3)&&kinds.Contains(6),"long-range selection includes laser, orbs and slam");
                brain=create(10);for(int i=0;i<60;i++)tick(brain,800,745,150,phase);
                int airborne=-1;for(int i=0;i<120&&airborne<0;i++)airborne=tick(brain,800,745,150,phase).Action;
                check(airborne==2||airborne==3||airborne==6,"airborne player is answered with vertical coverage instead of melee or low laser");
            }
            check(BossBrain.TacticalRecoveryTicks(1,3)<BossBrain.TacticalRecoveryTicks(1,1)&&BossBrain.TacticalRecoveryTicks(2,3)>=18,"later phases increase tempo while keeping recovery windows");
            brain=create(99);prepare(brain,800,745);tick(brain,800,745,367,1);recover(brain,800,745);tick(brain,800,745,367,1);recover(brain,800,745);tick(brain,800,745,367,1);
            brain.Tick(800,349,745,367,false,true,.8,60,1250);check(!brain.RetreatFollowup&&brain.Gauge==0,"groggy clears a queued retreat followup");
            for(int i=0;i<45;i++)check(tick(brain,800,745,367,1).Action==-1,"groggy recovery does not attack instantly");
            check(tick(brain,800,745,367,1).Action==0,"groggy recovery chooses from current player range");
            brain=create(17);prepare(brain,800,745);var closeKinds=new HashSet<int>();
            for(int cast=0;cast<40;cast++){var d=tick(brain,800,745,367,1);closeKinds.Add(d.Action);recover(brain,800,745);}
            check(closeKinds.Contains(4)&&closeKinds.Contains(2)&&closeKinds.Contains(6),"prolonged close pressure mixes retreat, pillars and slam instead of a fixed melee-retreat loop");
            world.Reset();BossArenaLayout.Apply((FlatOriginalMap)world.Player.Map);world.BeginBossTarget(800,.8,BossPhaseRules.TrialBossHP,BossPhaseRules.TrialBossGuard);
            check(world.BossTarget.Actor.Model.MaxHP==20000&&world.BossTarget.Actor.Model.HP==20000,"encounter starts at jurm4 trial20000HP");
            check(world.BossTarget.MaxGuard==8000&&world.BossTarget.Guard==8000,"encounter starts at jurm4 trial8000guard");
            check(BossPhaseRules.FromHealth(1600,2400)==2&&BossPhaseRules.FromHealth(800,2400)==3,"larger HP keeps the percentage-based phase thresholds");
            world.BossTarget.Guard=0;world.BossTarget.GroggyTicks=1;world.Step(0,false,false,false);
            check(world.BossTarget.Guard==8000&&!world.BossTarget.Groggy,"groggy recovery refills the new maximum guard");
            world.Reset();BossArenaLayout.Restore((FlatOriginalMap)world.Player.Map);
            return new ArenaReport{passed=true,assertions=checks.Count,checks=checks.ToArray(),scope="Tactical distance/airborne/phase selection, long retreat followups, wall handling, recovery, cancellation and jurm4 encounter vitality"};
        }
    }
    public static class BossMagic1Checks {
        public static ArenaReport Run(BossFanMotion fan,OriginalBattle world){
            var checks=new List<string>();Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            foreach(int phase in new[]{1,2,3})foreach(double facing in new[]{1.0,-1.0}){
                var attack=new BossRangedAttack(fan);attack.StartMergedMagic1(true,800,350,facing,.8,phase);
                for(int tick=1;tick<53;tick++)attack.Tick(420,367,-10000,10000);
                check(attack.Emitted==4+phase-1,"four original slots plus one rear orb per later phase");
                check(attack.Shots.Count(s=>s.Rear)==phase-1&&attack.Shots.Count(s=>!s.Rear)==4,"rear additions never replace the four original directions");
                check(attack.Shots.All(s=>s.MotionRate==1+(phase-1)*.25&&s.GuardFraction==BossDamageTuning.FanGuardFraction),"phase speed and guard cost apply to every fixed-pattern orb");
                for(int tick=0;tick<12;tick++)attack.Tick(1200,100,-10000,10000);
                var horizontal=attack.Shots.First(s=>s.Slot==0&&!s.Rear);double expected=5.45*12*.8*(1+(phase-1)*.25);
                check(Math.Abs(Math.Abs(horizontal.X-800)-expected)<.06,"fan speed physically increases source travel per tick");
                check(attack.Shots.Where(s=>s.Rear).All(s=>(s.X-800)*facing>0),"rear orbs travel behind the boss for both facings");
                check((horizontal.X-800)*facing<0,"forward fan remains aimed in the authored direction");
                check(attack.Shots.Select(s=>Math.Round(s.X,3)+","+Math.Round(s.Y,3)).Distinct().Count()==attack.Shots.Count,"all forward and rear trajectories remain distinct");
                attack.Reset();check(attack.Shots.Count==0&&!attack.Casting,"cancellation clears revised rear projectiles");
            }
            foreach(int phase in new[]{1,2,3}){
                var attack=new BossRangedAttack(fan);attack.StartMergedMagic1(false,800,350,1,.8,phase);var audio=new BossAttackAudio();audio.Start(3,false,phase,true);
                var emittedFrames=new List<int>();var soundFrames=new List<int>();var angles=new List<double>();
                double aim=Math.Atan2(17,-380)*180/Math.PI;
                for(int tick=2;tick<=92;tick++){
                    int before=attack.Emitted;attack.Tick(420,367,-10000,10000);audio.Tick(c=>{if(c.Clip=="orb-fire")soundFrames.Add(c.Frame);});
                    if(attack.Emitted>before){emittedFrames.Add(tick);angles.Add(attack.Shots.Last().Rotation);}
                }
                check(emittedFrames.Count==1+2*phase,"aimed spread retains three/five/seven shots");
                check(emittedFrames.SequenceEqual(soundFrames),"revised firing sounds match actual emission ticks");
                for(int shot=0;shot<angles.Count;shot++){
                    check(emittedFrames[shot]==53+shot*5,"targeted shots have five ticks of spacing");
                    check(Math.Abs(angles[shot]-aim-BossPhaseRules.AimedOrbOffset(shot))<1e-7,"aimed shot alternates center then expanding left/right offsets");
                }
                check(angles.Distinct().Count()==angles.Count,"stationary player is no longer targeted along one repeated line");
                var first=attack.Shots[0];double locked=first.Rotation;attack.Tick(1200,120,-10000,10000);check(first.Rotation==locked,"emitted projectile never homes after launch");
            }
            var oldDifficulty=world.HitDifficulty;world.HitDifficulty=OriginalHitDifficulty.Hardcore;
            foreach(bool fanPattern in new[]{true,false}){
                Action reset=()=>{world.Reset();world.ClearEnemies();world.UpdateBounds();};
                Action guard=()=>{world.Player.Motor.Frame=40;world.Player.Motor.Action=true;world.Player.Motor.Facing=1;world.PlayerDisplay.SetState(40);world.UpdateBounds();};
                Func<BossRangedAttack> contact=()=>{var attack=new BossRangedAttack(fan);attack.StartMergedMagic1(fanPattern,800,350,1,.8,3);for(int tick=1;tick<53;tick++)attack.Tick(420,367,-10000,10000);var shot=attack.Shots[0];shot.X=world.Player.Motor.X+3;shot.Y=(world.PlayerBody.Top+world.PlayerBody.Bottom)/2;return attack;};
                reset();guard();double hp=world.HP,sp=world.SP,damage=OriginalStats.IncomingDamage(20,world.Stats.Defense);contact().ResolveHits(world,.8);
                check(world.HP==hp&&Math.Abs(sp-world.SP-Math.Max(damage,world.EffectiveMaxSP*(fanPattern?BossDamageTuning.FanGuardFraction:BossDamageTuning.AimedGuardFraction)))<1e-7,"both magic1 patterns consume independent guard stamina budgets without HP loss");
                reset();hp=world.HP;contact().ResolveHits(world,.8);check(Math.Abs(hp-world.HP-damage)<1e-7,"unguarded magic1 HP damage remains unchanged");
                reset();guard();world.SP=Math.Max(damage,world.EffectiveMaxSP*(fanPattern?BossDamageTuning.FanGuardFraction:BossDamageTuning.AimedGuardFraction))*.75;hp=world.HP;contact().ResolveHits(world,.8);check(world.HP<hp&&world.SP>=0,"insufficient stamina cannot block the higher-cost orb");
                reset();world.Player.DashGuardReady=true;hp=world.HP;sp=world.SP;contact().ResolveHits(world,.8);check(world.HP==hp&&Math.Abs(sp-world.SP-Math.Max(damage,world.EffectiveMaxSP*(fanPattern?BossDamageTuning.FanGuardFraction:BossDamageTuning.AimedGuardFraction)))<1e-7,"dash guard pays the same independent projectile stamina cost");
                reset();guard();hp=world.HP;sp=world.SP;world.ReceivePlayerHit(20,-3,false,2,world.Player.Motor.X+3);check(world.HP==hp&&Math.Abs(sp-world.SP-damage)<1e-7,"ordinary attacks keep the original guard stamina cost");
            }
            world.HitDifficulty=oldDifficulty;world.Reset();world.ClearEnemies();
            return new ArenaReport{passed=true,assertions=checks.Count,checks=checks.ToArray(),scope="Merged magic1 phase speed, rear shots, separated aimed volleys, matching audio and independent guard stamina cost"};
        }
    }
    public static class BossCombatChecks {
        public static ArenaReport Run(OriginalBattle w,BossLaserData meleeData,BossLaserData laserData,BossPillarData pillarData,BossFanMotion fan){
            var checks=new List<string>();Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            var merged=new BossMergedMoves();
            for(int cast=0;cast<6;cast++){
                bool fanPattern=merged.NextOrbFan();check(fanPattern==(cast%2==0),"merged boss alternates fan and aimed orb patterns in one encounter");
                int source=BossMergedMoves.SourceIndex(3,fanPattern);var orb=new BossRangedAttack(fan);int phase=cast%3+1;orb.StartMergedMagic1(source>=4,800,350,1,.8,phase);
                for(int tick=1;tick<88;tick++)orb.Tick(420,367,60,1250);
                check(orb.Emitted==(fanPattern?BossPhaseRules.Magic1FanCount(phase):BossPhaseRules.OrbCount(false,phase)),"merged orb pattern uses revised per-phase projectile count");
                foreach(var shot in orb.Shots)check(shot.Kog==fanPattern,"source trajectory remains independent of shared KOG orb texture");
            }
            merged.Reset();check(merged.NextOrbFan(),"merged fight starts with KOG fan");check(!merged.NextOrbFan(false),"manual aimed pattern is available without switching boss type");check(!merged.NextOrbFan(),"manual aimed preview does not disturb next automatic alternation");
            var mergedLaser=new BossLaserAttack(laserData);mergedLaser.Start(BossMergedMoves.SourceIndex(1,false)>=4,800,350,1,.8,1,true);for(int i=1;i<52;i++)mergedLaser.Tick();
            check(mergedLaser.Kog&&mergedLaser.Bounds.Valid,"merged laser retains KOG frame52 donut hit volume");
            var oldDifficulty=w.HitDifficulty;w.HitDifficulty=OriginalHitDifficulty.Hardcore;w.Reset();w.ClearEnemies();w.PlayerBody=mergedLaser.Bounds;double earlyHP=w.HP;mergedLaser.ResolveHits(w);check(Math.Abs(earlyHP-w.HP-OriginalStats.IncomingDamage(BossDamageTuning.LaserEarlyRaw,w.Stats.Defense))<1e-7,"merged donut pre-attack uses the tuned opening damage");
            while(mergedLaser.Frame<69)mergedLaser.Tick();w.PlayerBody=mergedLaser.Bounds;earlyHP=w.HP;mergedLaser.ResolveHits(w);check(Math.Abs(earlyHP-w.HP-OriginalStats.IncomingDamage(BossDamageTuning.LaserTickRaw,w.Stats.Defense))<1e-7,"merged laser then causes independent beam damage");w.HitDifficulty=oldDifficulty;w.Reset();w.ClearEnemies();
            var melee=new BossMeleeAttack(meleeData);check(meleeData.frames.Length==2,"two source melee records");
            foreach(bool kog in new[]{false,true}){melee.Start(kog,800,349.29525464,1,.8);int active=0;bool correct=true;for(int f=1;f<=(kog?37:46);f++){correct&=melee.Frame==f&&melee.Bounds.Valid==(f==29);if(melee.Bounds.Valid)active++;melee.Tick();}check(correct&&active==1,(kog?"KOG":"GOG")+" melee only hits on source frame29");check(!melee.Playing&&!melee.Bounds.Valid,"source melee duration ends cleanly");}
            foreach(var h in meleeData.frames)if(h.kog){melee.Start(true,800,349,1,.8);for(int n=1;n<29;n++)melee.Tick();check(Math.Abs(melee.Bounds.Top-(349+(h.top-55.5)*.8))<1e-7,"KOG melee bounds use visual pose normalization");}
            Action reset=()=>{w.Reset();BossArenaLayout.Apply((FlatOriginalMap)w.Player.Map);w.BeginBossTarget(800,.8,1000,1000);w.Player.Motor.X=745;w.Player.Motor.Y=367.5;w.Player.Motor.Facing=1;w.UpdateBounds();melee.Start(false,800,w.BossTarget.Y,1,.8);for(int i=1;i<29;i++)melee.Tick();};
            reset();var l=melee.Bounds;melee.Start(false,800,w.BossTarget.Y,-1,.8);for(int i=1;i<29;i++)melee.Tick();check(Math.Abs(l.Left+melee.Bounds.Right-1600)<1e-7,"melee mirrors authored shape around locked origin");
            reset();double hp=w.HP;melee.ResolveHits(w);check(Math.Abs(hp-w.HP-OriginalStats.IncomingDamage(24,w.Stats.Defense))<1e-7,"melee deals trial24 through LOG defense formula");w.PlayerInvulnerable=0;hp=w.HP;melee.ResolveHits(w);check(w.HP==hp,"same source frame cannot double-hit");
            reset();w.Player.Motor.Frame=40;hp=w.HP;double sp=w.SP;melee.ResolveHits(w);check(w.HP==hp&&w.SP<sp,"melee front guard preserves HP and spends stamina");
            reset();w.Player.Motor.Frame=40;w.Player.Motor.Facing=-1;hp=w.HP;melee.ResolveHits(w);check(w.HP<hp,"melee can hit back-facing guard");
            reset();w.Player.DashGuardReady=true;hp=w.HP;sp=w.SP;melee.ResolveHits(w);check(w.HP==hp&&w.SP<sp,"melee preserves LOG dash guard");
            reset();w.PlayerInvulnerable=30;hp=w.HP;melee.ResolveHits(w);melee.Tick();w.PlayerInvulnerable=0;melee.ResolveHits(w);check(w.HP==hp,"invulnerable source frame is evaded without a delayed strike");
            reset();hp=w.HP;melee.ResolveHits(w,false);check(w.HP==hp,"F7 damage disable applies to melee");
            reset();w.PlayerBody=new FlashBounds{Left=500,Right=530,Top=320,Bottom=390,Valid=true};hp=w.HP;melee.ResolveHits(w);check(w.HP==hp,"player outside blade range is safe");
            reset();w.PlayerBody=new FlashBounds();hp=w.HP;melee.ResolveHits(w);check(w.HP==hp,"absent player body is safe");melee.Reset();check(!melee.Playing&&!melee.Bounds.Valid,"interrupt clears melee strike");
            var audio=new BossAttackAudio();foreach(bool kog in new[]{false,true}){audio.Start(0,kog);var heard=new List<BossAudioCue>();for(int n=0;n<60;n++)audio.Tick(c=>heard.Add(c));check(heard.Count==1&&heard[0].Frame==(kog?29:25)&&heard[0].Clip==(kog?"kog-melee":"gog-melee"),"melee source whoosh timing");}
            var brain=new BossBrain(42);Func<double,double,bool,bool,bool,BossDecision> think=(x,target,busy,blocked,kog)=>brain.Tick(x,349,target,367,busy,blocked,.8,60,1250,kog);
            bool waiting=true;for(int n=0;n<60;n++)waiting&=think(800,420,false,false,false).Action==-1;check(waiting,"AI gives initial60-tick preparation");
            var move=think(800,420,false,false,false);check(move.Move&&Math.Abs(move.X-798.8)<1e-7,"GOG approaches at source1.5 scaled by80percent");
            var busy=think(800,745,true,false,false);check(!busy.Move&&busy.Action==-1,"active attack cannot move or be replaced by AI");
            bool rest=true;for(int n=0;n<26;n++){var d=think(800,745,false,false,false);rest&=!d.Move&&d.Action==-1;}check(rest,"AI recovery leaves26 ticks for player counterattack");check(think(800,745,false,false,false).Action==0,"close player selects melee");
            think(800,745,true,false,false);for(int n=0;n<26;n++)think(800,745,false,false,false);check(think(800,745,false,false,false).Action==0,"second close melee allowed before retreat");think(800,745,true,false,false);for(int n=0;n<26;n++)think(800,745,false,false,false);check(think(800,745,false,false,false).Action==4&&brain.BackstepCooldown==240,"two close melees trigger backward escape with cooldown");
            think(992,745,true,false,false);bool retreatRest=true;for(int n=0;n<30;n++){var d=think(992,745,false,false,false);retreatRest&=d.Action==-1&&!d.Move;}
            var followup=think(992,745,false,false,false);check(retreatRest&&followup.Action>=1&&followup.Action<=3&&!followup.Move&&!brain.RetreatFollowup,"retreat holds30 ticks then casts from landing position instead of approaching");
            var blocked=think(800,745,false,true,false);check(blocked.Action==-1&&!blocked.Move&&brain.Gauge==0,"groggy/death blocked state suppresses AI and gauge");bool recovery=true;for(int n=0;n<45;n++)recovery&=think(800,745,false,false,false).Action==-1;check(recovery,"blocked state recovery does not instantly attack");
            brain.Reset();for(int n=0;n<60;n++)think(800,745,false,false,false);for(int cast=0;cast<2;cast++){think(800,745,false,false,false);think(800,745,true,false,false);for(int n=0;n<26;n++)think(800,745,false,false,false);}think(800,745,false,false,false);
            check(brain.RetreatFollowup,"retreat queues one ranged followup");think(800,745,false,true,false);for(int n=0;n<45;n++)think(800,745,false,false,false);check(!brain.RetreatFollowup&&think(800,745,false,false,false).Action==0,"groggy cancels queued retreat special and resumes current range decision");
            brain.Reset();for(int n=0;n<60;n++)think(800,70,false,false,true);var recoveryKinds=new HashSet<int>();bool specialRecovery=true;
            for(int cast=0;cast<15;cast++){BossDecision d;do{d=think(800,70,false,false,true);}while(d.Action<0);int action=d.Action;recoveryKinds.Add(action);think(800,70,true,false,true);int ticks=action==1?42:action==2?48:36;for(int n=0;n<ticks;n++){d=think(800,70,false,false,true);specialRecovery&=d.Action==-1&&!d.Move;}d=think(800,70,false,false,true);specialRecovery&=d.Move&&d.Action==-1;}
            check(specialRecovery&&recoveryKinds.Count==3,"laser42 pillar48 orb36 tick recoveries hold position before resuming approach");
            brain.Reset();for(int n=0;n<60;n++)think(800,420,false,false,true);move=think(800,420,false,false,true);check(move.Move&&Math.Abs(move.X-799.2)<1e-7,"KOG source walk speed1 scaled by80percent");
            brain.Reset();for(int n=0;n<60;n++)think(800,420,false,false,true);bool kogGauge=true;for(int n=0;n<99;n++)kogGauge&=think(800,420,false,false,true).Action==-1;var special=think(800,420,false,false,true);check(kogGauge&&special.Action>=1&&special.Action<=3,"KOG gauge reaches100 after100 idle ticks");
            brain.Reset();for(int n=0;n<60;n++)think(800,420,false,false,false);int inc=brain.GaugeStep;bool gogGauge=true;int elapsed=0;do{special=think(800,420,false,false,false);elapsed++;if(special.Action==-1)gogGauge&=brain.Gauge==inc*elapsed;}while(special.Action==-1&&elapsed<121);check(gogGauge&&elapsed==(int)Math.Ceiling(120.0/inc),"GOG keeps source1..3 increment fixed until next special");
            brain.Reset();for(int n=0;n<60;n++)think(1230,1170,false,false,false);for(int cast=0;cast<2;cast++){think(1230,1170,false,false,false);think(1230,1170,true,false,false);for(int n=0;n<26;n++)think(1230,1170,false,false,false);}var wall=think(1230,1170,false,false,false);check(wall.Action>=1&&wall.Action<=3,"cornered boss chooses special instead of futile backstep");
            brain.Reset();bool range=true,antiRepeat=true;int last=-1,repeats=0,count=0;var kinds=new HashSet<int>();for(int n=0;n<10000;n++){var d=think(1230,70,false,false,false);if(d.Move)range&=d.X>=75.24&&d.X<=1234.76;if(d.Action>=1&&d.Action<=3){repeats=d.Action==last?repeats+1:1;last=d.Action;antiRepeat&=repeats<=2;kinds.Add(d.Action);count++;}}check(range,"AI movement stays inside body-safe walls");check(antiRepeat&&count>10&&kinds.Count==3,"long run varies all3 specials without third consecutive repeat");
            // Run the brain and real LOG combat models together without producing a Unity player build.
            foreach(bool kog in new[]{false,true}){
                reset();var laser=new BossLaserAttack(laserData);var pillar=new BossPillarAttack(pillarData);var ranged=new BossRangedAttack(fan);var hop=new BossBackstep();brain=new BossBrain(91);melee.Reset();int damages=0;var actions=new HashSet<int>();bool overlap=false;
                for(int n=0;n<1500;n++){
                    w.HP=w.Stats.MaxHP;var b=w.BossTarget;bool active=melee.Playing||laser.Playing||pillar.Playing||hop.Playing||ranged.Casting;var d=brain.Tick(b.X,b.Y,w.Player.Motor.X,w.Player.Motor.Y,active,false,.8,60,1250,kog);
                    if(d.Move)w.MoveBossTarget(d.X,b.Y);if(d.Action>=0){overlap|=active;actions.Add(d.Action);melee.Reset();laser.Reset();pillar.Reset();ranged.Reset();double face=w.Player.Motor.X<=b.X?1:-1;
                        if(d.Action==0)melee.Start(kog,b.X,b.Y,face,.8);if(d.Action==1)laser.Start(kog,b.X,b.Y,face,.8);if(d.Action==2)pillar.Start(kog,b.X,b.Y,face,.8);if(d.Action==3)ranged.Start(kog,b.X,b.Y,face,.8);if(d.Action==4)hop.Start(b.X,b.Y,w.Player.Motor.X,.8,60,1250);
                    }
                    if(hop.Playing){hop.Tick();w.MoveBossTarget(hop.X,hop.Y);}w.Step(0,false,false,false);hp=w.HP;melee.Tick();melee.ResolveHits(w);laser.Tick();laser.ResolveHits(w);pillar.Tick();pillar.ResolveHits(w);ranged.Tick(w.Player.Motor.X,w.Player.Motor.Y,60,1250);ranged.ResolveHits(w,.8);if(w.HP<hp)damages++;
                }
                check(!overlap,(kog?"KOG":"GOG")+" integrated AI never interrupts active attacks");check(actions.Contains(0)&&actions.Contains(4)&&actions.Count>=3,"integrated encounter combines melee retreat and specials");check(damages>0,"integrated automatic encounter actually damages LOG player");
            }
            checks.AddRange(BossMagic1Checks.Run(fan,w).checks);
            checks.AddRange(BossTacticalChecks.Run(w).checks);
            checks.AddRange(BossProjectileLifetimeChecks.Run(fan,w).checks);
            w.Reset();BossArenaLayout.Restore((FlatOriginalMap)w.Player.Map);
            return new ArenaReport{passed=true,assertions=checks.Count,checks=checks.ToArray(),scope="Source melee frame29 and bounds, LOG guard/damage, source melee audio, seeded AI decisions and1500-tick combat simulation per game. Trial recovery melee26/laser42/pillar48/orb36/backstep30; retreat queues a special unless interrupted, cooldown240, melee raw24. This model check does not itself perform Unity playback or a player build."};
        }
    }
}
