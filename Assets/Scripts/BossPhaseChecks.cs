using System;
using System.Collections.Generic;
using System.Linq;
namespace LogRush.Original {
    public static class BossPhaseChecks {
        public static ArenaReport Run(BossFanMotion fan,BossLaserData lasers,BossPillarData pillars,OriginalBattle world,OriginalCatalog catalog){
            var checks=new List<string>();Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            check(BossPhaseRules.FromHealth(240,240)==1&&BossPhaseRules.FromHealth(160.01,240)==1,"full HP and above two thirds use phase1");
            check(BossPhaseRules.FromHealth(160,240)==2&&BossPhaseRules.FromHealth(80.01,240)==2,"two-thirds boundary starts phase2");
            check(BossPhaseRules.FromHealth(80,240)==3&&BossPhaseRules.FromHealth(0,240)==3,"one-third boundary starts phase3");
            check(BossPhaseRules.FromHealth(1,0)==1&&BossPhaseRules.FromHealth(double.NaN,240)==1,"invalid health inputs have safe fallback");
            foreach(bool kog in new[]{false,true})for(int phase=1;phase<=3;phase++){
                string name=(kog?"KOG":"GOG")+" phase"+phase;
                var audio=new BossAttackAudio();int orbSounds=0,pillarSounds=0;audio.Start(3,kog,phase);for(int i=0;i<100;i++)audio.Tick(c=>{if(c.Clip=="orb-fire"||c.Clip=="kog-orb")orbSounds++;});check(orbSounds==(kog?1:1+phase*2),name+" added orb emissions have matching sounds");
                audio.Start(2,kog,phase);for(int i=0;i<270;i++)audio.Tick(c=>{if(c.Clip=="kog-pillar"||c.Clip=="gog-pillar")pillarSounds++;});check(pillarSounds==phase,name+" absent outer pillar waves have no ghost eruption sound");
                var ranged=new BossRangedAttack(fan);ranged.Start(kog,800,350,1,.8,phase);
                for(int i=0;i<51;i++)ranged.Tick(420,367,-10000,10000);
                check(ranged.Emitted==0,name+" orb preparation has no early emission");
                for(int i=0;i<40;i++)ranged.Tick(420,367,-10000,10000);
                check(ranged.Emitted==(kog?2+phase*2:1+phase*2),name+" actual emitted orb count");
                check(ranged.Phase==phase,name+" orb phase remains locked through emission");
                if(kog){var positions=new HashSet<string>();foreach(var shot in ranged.Shots)positions.Add(Math.Round(shot.X,3)+","+Math.Round(shot.Y,3));check(positions.Count==ranged.Shots.Count,name+" extra fan slots have distinct trajectories");}
                ranged.Reset();check(ranged.Shots.Count==0&&!ranged.Casting,name+" cancel clears extra orbs");
                var laser=new BossLaserAttack(lasers);laser.Start(kog,800,350,1,.8,phase);while(laser.Frame<69)laser.Tick();var bounds=laser.Bounds;
                var source=new BossLaserAttack(lasers);source.Start(kog,800,350,1,.8);while(source.Frame<69)source.Tick();var original=source.Bounds;
                check(Math.Abs(bounds.Left-original.Left)<1e-7&&Math.Abs(bounds.Right-original.Right)<1e-7,name+" thicker laser preserves both horizontal endpoints");
                check(Math.Abs((bounds.Bottom-bounds.Top)/(original.Bottom-original.Top)-(1+(phase-1)*.25))<1e-7,name+" laser collider thickness matches effect scale");
                laser.Start(kog,800,350,-1,.8,phase);while(laser.Frame<69)laser.Tick();check(Math.Abs(bounds.Left+laser.Bounds.Right-1600)<1e-7&&Math.Abs(bounds.Top-laser.Bounds.Top)<1e-7,name+" thick laser mirrors around locked cast origin");
                check(laser.Phase==phase,name+" laser phase stays locked");laser.Reset();check(!laser.Bounds.Valid,name+" cancel removes thick laser collider");
                var pillar=new BossPillarAttack(pillars);pillar.Start(kog,800,350,1,.8,phase);int max=0;
                for(int f=1;f<=(kog?260:242);f++) {max=Math.Max(max,pillar.Bounds.Count);foreach(var b in pillar.Bounds){double center=((b.Left+b.Right)/2-800)/(.8*BossPillarAttack.SpacingFactor);check(BossPhaseRules.PillarEnabled(center,phase),name+" no hitbox on disabled outer pillar frame"+f);}pillar.Tick();}
                check(max==(kog?1:phase*2),name+" active pillar count respects selected source pattern");
                check(!pillar.Playing&&pillar.Bounds.Count==0,name+" reduced pillars expire cleanly");
            }
            // A newly vulnerable strip must damage only after the matching larger visual is selected.
            world.Reset();world.ClearEnemies();world.PlayerInvulnerable=0;var normal=new BossLaserAttack(lasers);normal.Start(false,800,350,1,.8,1);while(normal.Frame<69)normal.Tick();var edge=normal.Bounds;
            world.PlayerBody=new FlashBounds{Left=420,Right=430,Top=edge.Top-6,Bottom=edge.Top-2,Valid=true};double hp=world.HP;normal.ResolveHits(world);check(world.HP==hp,"phase1 cannot hit above its original visual thickness");
            var large=new BossLaserAttack(lasers);large.Start(false,800,350,1,.8,3);while(large.Frame<69)large.Tick();large.ResolveHits(world);check(world.HP<hp,"phase3 thicker laser damages its added vertical strip");
            var previousStats=world.Stats;var previousWeapon=world.Weapon;bool previousBlink=world.HitBlinkEnabled;
            var armorStats=OriginalStats.Calculate(catalog.Weapon("nomar"),catalog.Get("am_head5"),catalog.Get("am_mom5"),catalog.Get("am_shoes5"),catalog.Get("acce0"),catalog.sets.First(s=>s.head==5&&s.body==5&&s.feet==5));
            check(armorStats.MaxHP==310&&armorStats.MaxSP==350&&armorStats.Defense==55&&armorStats.CrusaderSet,"source crusader5 armor provides HP310 SP350 defense55");
            world.Equip(armorStats,catalog.Weapon("nomar"));world.Reset();world.ClearEnemies();world.HitBlinkEnabled=false;
            check(world.Player.StaminaRegen==1.5,"crusader set equips source stamina regeneration multiplier");
            world.ReceivePlayerHit(10,0);bool opaque=true;for(int n=0;n<31;n++){world.Step(0,false,false,false);opaque&=world.PlayerOpacity==1;}
            check(opaque&&world.PlayerInvulnerable==0,"disabled blink stays opaque through normal30tick hit immunity");
            foreach(bool kog in new[]{false,true}){
                world.Reset();world.ClearEnemies();var sustained=new BossLaserAttack(lasers);sustained.Start(kog,800,350,1,.8,1,true);while(sustained.Frame<69)sustained.Tick();double before=world.HP;
                for(int n=69;n<=110;n++){world.PlayerInvulnerable=0;world.PlayerBody=sustained.Bounds;sustained.ResolveHits(world);sustained.ResolveHits(world);sustained.Tick();}
                check(Math.Abs(before-world.HP-4*OriginalStats.IncomingDamage(BossDamageTuning.LaserTickRaw,55))<1e-7,(kog?"KOG":"GOG")+" sustained beam accepts4 hits, spaced12frames even when immunity is cleared");
                world.Reset();world.ClearEnemies();var columns=new BossPillarAttack(pillars);columns.Start(kog,800,350,1,.8,3,true);int first=kog?148:130,last=kog?233:215;while(columns.Frame<first)columns.Tick();before=world.HP;
                for(int n=first;n<=last;n++){world.PlayerInvulnerable=0;if(columns.Bounds.Count>0)world.PlayerBody=columns.Bounds[0];else world.PlayerBody=new FlashBounds();columns.ResolveHits(world);columns.ResolveHits(world);columns.Tick();}
                check(Math.Abs(before-world.HP-8*OriginalStats.IncomingDamage(BossDamageTuning.PillarTickRaw,55))<1e-7,(kog?"KOG":"GOG")+" pillars share12frame cooldown and allow8 sustained hits without overlap duplicates");
                columns.Reset();check(columns.Bounds.Count==0&&!columns.MultiHit,"cancel clears multihit state");
            }
            // Run the same ordering as gameplay: real player physics/body and immunity countdown, then boss attack.
            // Never overwrite the player body or clear immunity in these integration cases.
            foreach(bool kog in new[]{false,true})foreach(bool beam in new[]{true,false}){
                world.Reset();BossArenaLayout.Apply((FlatOriginalMap)world.Player.Map);world.BeginBossTarget(800,.8,600,160);world.EnemyPassive=true;world.Player.Motor.X=beam?420:640;world.Player.Motor.Combat=0;world.UpdateBounds();
                var laser=new BossLaserAttack(lasers);var columns=new BossPillarAttack(pillars);if(beam)laser.Start(kog,800,world.BossTarget.Y,1,.8,3,true);else columns.Start(kog,800,world.BossTarget.Y,1,.8,3,true);int hits=0,previousFrame=-100;bool gap=true,visible=true;
                for(int n=1;n<=(beam?140:kog?260:242);n++){
                    world.Step(0,false,false,false);if(beam)laser.Tick();else columns.Tick();double before=world.HP;int frame=beam?laser.Frame:columns.Frame;if(beam)laser.ResolveHits(world);else columns.ResolveHits(world);
                    if(world.HP<before){hits++;gap&=frame-previousFrame>=12;previousFrame=frame;}visible&=world.PlayerOpacity==1;
                }
                check(hits==(beam?4:2),(kog?"KOG":"GOG")+(beam?" beam":" pillar")+" genuinely repeats through real physics, recovery and uncleared hit immunity");
                check(gap&&visible,"real repeated hits keep12tick separation and do not reintroduce blinking");
            }
            world.Reset();world.ClearEnemies();var own=new BossLaserAttack(lasers);own.Start(false,800,350,1,.8,1,true);while(own.Frame<69)own.Tick();world.PlayerBody=own.Bounds;own.ResolveHits(world);
            double protectedHP=world.HP;check(!world.ReceivePlayerHit(5,0)&&world.HP==protectedHP,"normal unrelated attacks still respect post-hit immunity");
            var newcomer=new BossLaserAttack(lasers);newcomer.Start(false,800,350,1,.8,1,true);while(newcomer.Frame<69)newcomer.Tick();newcomer.ResolveHits(world);check(world.HP==protectedHP,"a new cast cannot steal another cast's repeat-hit exemption");
            world.PlayerInvulnerable=0;world.ReceivePlayerHit(1,0);protectedHP=world.HP;while(own.Frame<81)own.Tick();own.ResolveHits(world);check(world.HP==protectedHP,"an intervening accepted hit invalidates the old cast's exemption");
            world.Reset();world.ClearEnemies();own.Start(false,800,350,1,.8,1,true);while(own.Frame<69)own.Tick();world.PlayerBody=own.Bounds;own.ResolveHits(world);for(int n=0;n<12;n++){world.Step(0,false,false,false);own.Tick();}protectedHP=world.HP;world.PlayerBody=new FlashBounds();own.ResolveHits(world);check(world.HP==protectedHP,"escaping contact still avoids a repeat pulse despite its exemption");
            world.EnemyPassive=false;
            world.Equip(previousStats,previousWeapon);world.HitBlinkEnabled=previousBlink;
            world.Reset();world.ClearEnemies();
            return new ArenaReport{passed=true,assertions=checks.Count,checks=checks.ToArray(),scope="Trial HP thresholds, per-cast phase, KOG/GOG orb counts/lifecycle, laser thickness/endpoints/mirroring/contact and disabled pillar collision. Visual asset verification is separate."};
        }
    }
}
