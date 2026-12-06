using System;
using System.Collections.Generic;
namespace LogRush.Original {
    public static class BossPillarChecks {
        public static ArenaReport Run(BossPillarData data,OriginalBattle world){
            var checks=new List<string>();Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            int kog=0,gog=0;foreach(var h in data.frames){if(h.kog)kog++;else gog++;}check(kog==86&&gog==270,"source contains86 KOG and270 GOG hit records");
            var a=new BossPillarAttack(data);Action<int> advance=f=>{while(a.Frame<f)a.Tick();};
            foreach(bool k in new[]{false,true}){
                a.Start(k,800,349.29525464,1,.8);bool correct=true;int active=0,total=k?260:242;
                for(int f=1;f<=total;f++){
                    int expected=k?(f>=148&&f<=233?1:0):(f>=130&&f<=174?2:0)+(f>=151&&f<=195?2:0)+(f>=171&&f<=215?2:0);
                    correct&=a.Frame==f&&a.Bounds.Count==expected;if(expected>0)active++;a.Tick();
                }
                check(correct,(k?"KOG":"GOG")+" exact source count at every authored frame");check(active==86,"86 authored active frames");check(!a.Playing&&a.Bounds.Count==0,"source end frame expires and clears all hitboxes");
            }
            a.Start(true,800,349.29525464,1,.8);advance(148);var first=a.Bounds[0];foreach(var source in data.frames)if(source.kog&&source.frame==148)check(Math.Abs(first.Top-(349.29525464+(source.top-55.5)*.8))<1e-7,"KOG pillar bounds use visual pose normalization");advance(190);var moved=a.Bounds[0];check(moved.Left<first.Left-100,"KOG collision follows authored moving pillar rather than a static envelope");
            a.Start(false,800,349.29525464,1,.8);advance(171);var left=new List<FlashBounds>(a.Bounds);a.Start(false,800,349.29525464,-1,.8);advance(171);bool mirror=true;for(int i=0;i<6;i++)mirror&=Math.Abs(left[i].Left+a.Bounds[i].Right-1600)<1e-7&&Math.Abs(left[i].Right+a.Bounds[i].Left-1600)<1e-7;check(mirror,"all6 source pillars mirror with fixed attack facing");
            Action reset=()=>{world.Reset();world.ClearEnemies();world.Player.Motor.X=670;world.Player.Motor.Y=367.5;world.Player.Motor.Facing=1;world.UpdateBounds();a.Start(false,800,349.29525464,1,.8);advance(130);};
            reset();double hp=world.HP;a.ResolveHits(world);check(Math.Abs(hp-world.HP-OriginalStats.IncomingDamage(35,world.Stats.Defense))<1e-7,"pillar uses LOG incoming damage formula");
            world.PlayerInvulnerable=0;hp=world.HP;a.ResolveHits(world);check(world.HP==hp,"no repeated damage on persistent pillar");advance(171);world.PlayerBody=a.Bounds[5];a.ResolveHits(world);check(world.HP==hp,"later pillar does not duplicate an already accepted cast hit");
            reset();world.Player.Motor.Frame=40;hp=world.HP;double sp=world.SP;a.ResolveHits(world);check(world.HP<hp&&world.SP==sp,"pillar ignores front guard without spending guard stamina");sp=world.SP;a.ResolveHits(world);check(world.SP==sp,"persistent pillar does not repeatedly drain stamina");
            reset();world.Player.DashGuardReady=true;hp=world.HP;a.ResolveHits(world);check(world.HP<hp&&!world.Player.DashGuardReady,"pillar ignores dash guard");
            reset();world.Player.Motor.Frame=40;world.Player.Motor.Facing=-1;hp=world.HP;a.ResolveHits(world);check(world.HP<hp,"back-facing guard does not block source boss attack");
            reset();hp=world.HP;world.PlayerInvulnerable=30;a.ResolveHits(world);check(world.HP==hp,"LOG hit invulnerability prevents pillar damage");world.PlayerInvulnerable=0;a.ResolveHits(world);check(world.HP<hp,"invulnerable contact does not prematurely consume cast");
            reset();hp=world.HP;a.ResolveHits(world,false);check(world.HP==hp,"boss damage toggle disables pillars");a.ResolveHits(world,true);check(world.HP<hp,"disabled contact does not consume cast");
            reset();world.PlayerBody=new FlashBounds();hp=world.HP;a.ResolveHits(world);check(world.HP==hp,"missing player body cannot be hit");
            reset();advance(171);world.PlayerBody=new FlashBounds{Left=730,Right=744,Top=330,Bottom=395,Valid=true};hp=world.HP;a.ResolveHits(world);check(world.HP==hp,"GOG gaps between authored columns remain safe");
            reset();advance(171);world.PlayerBody=new FlashBounds{Left=350,Right=830,Top=330,Bottom=395,Valid=true};hp=world.HP;a.ResolveHits(world);check(Math.Abs(hp-world.HP-OriginalStats.IncomingDamage(35,world.Stats.Defense))<1e-7,"overlap with multiple columns produces only one damage event");
            reset();a.Reset();hp=world.HP;a.ResolveHits(world);check(world.HP==hp&&a.Frame==0&&a.Bounds.Count==0,"cancel clears active damage and bounds");
            reset();a.Start(true,800,349.29525464,1,.8);advance(148);hp=world.HP;a.ResolveHits(world);check(world.HP<hp,"KOG moving pillar actually hits LOG player");
            reset();a.Start(false,800,349.29525464,1,.8);advance(129);world.PlayerBody=first;hp=world.HP;a.ResolveHits(world);check(world.HP==hp,"GOG preparation cannot hit before130");
            reset();advance(130);var columnA=a.Bounds[0];var columnB=a.Bounds[1];double newGap=columnA.Left-columnB.Right;double sourceGap=0;BossPillarHit s1=null,s2=null;foreach(var h in data.frames)if(!h.kog&&h.frame==130){if(h.instance=="hit1")s1=h;if(h.instance=="hit2")s2=h;}sourceGap=(s1.left-s2.right)*.8;check(newGap>sourceGap+20,"25percent center spacing adds useful player clearance");check(newGap>world.PlayerBody.Right-world.PlayerBody.Left+16,"normal LOG player body fits widened gap with margin");check(Math.Abs(columnA.Right-columnA.Left-(s1.right-s1.left)*.8)<1e-7,"spacing change does not thicken the pillar");check(Math.Abs((columnB.Left+columnB.Right)/2-(800+(s2.left+s2.right)/2*1.25*.8))<1e-7,"collision centers match outward visual spacing factor");
            world.Reset();world.ClearEnemies();
            return new ArenaReport{passed=true,assertions=checks.Count,checks=checks.ToArray(),scope="KOG moving hit148..233, GOG independent hit1..6 windows130..215, original shape bounds and matrices. LOG guard/invulnerability. Raw35 and one accepted hit per cast are trial tuning."};
        }
    }
}
