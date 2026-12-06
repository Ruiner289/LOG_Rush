using System;
using System.Collections.Generic;
namespace LogRush.Original {
    public static class BossLaserChecks {
        public static ArenaReport Run(BossLaserData data,OriginalBattle world){
            var checks=new List<string>();Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            var laser=new BossLaserAttack(data);int kog=0,gog=0;foreach(var f in data.frames){if(f.kog)kog++;else gog++;}check(kog==43&&gog==42,"source has KOG43 and GOG42 active hit frames");
            foreach(bool k in new[]{false,true}){laser.Start(k,800,349.29525464,1,.8);int active=0;for(int f=1;f<=140;f++){
                if(laser.Bounds.Valid)active++;
                check(laser.Bounds.Valid==(f>=69&&f<=110||k&&f==52),(k?"KOG":"GOG")+" source hit visibility frame"+f);laser.Tick();
            }check(!laser.Playing&&!laser.Bounds.Valid,"140-frame clip expires without leftover hitbox");check(active==(k?43:42),"original active duration without added flash");}
            Action<int> advance=f=>{while(laser.Frame<f)laser.Tick();};
            laser.Start(false,800,349.29525464,1,.8);advance(69);var left=laser.Bounds;
            check(left.Right<800&&left.Left<0,"source GOG beam points left in default pose");
            laser.Start(false,800,349.29525464,-1,.8);advance(69);var right=laser.Bounds;
            check(Math.Abs(left.Left+right.Right-1600)<1e-7&&Math.Abs(left.Right+right.Left-1600)<1e-7,"mirroring keeps laser bounds registered to locked facing");
            Action reset=()=>{world.Reset();world.ClearEnemies();world.Player.Motor.X=420;world.Player.Motor.Y=367.5;world.Player.Motor.Facing=1;world.UpdateBounds();laser.Start(false,800,349.29525464,1,.8);advance(69);};
            reset();double hp=world.HP;laser.ResolveHits(world);check(Math.Abs(hp-world.HP-OriginalStats.IncomingDamage(40,world.Stats.Defense))<1e-7,"beam damages LOG player using LOG defense formula");
            world.PlayerInvulnerable=0;laser.ResolveHits(world);check(Math.Abs(hp-world.HP-OriginalStats.IncomingDamage(40,world.Stats.Defense))<1e-7,"one accepted hit per continuous beam window");
            reset();hp=world.HP;world.Player.Motor.Frame=40;double sp=world.SP;laser.ResolveHits(world);check(world.HP<hp&&world.SP==sp,"beam ignores front guard without charging guard stamina");
            world.PlayerInvulnerable=0;sp=world.SP;laser.ResolveHits(world);check(world.SP==sp,"guard-ignoring beam does not drain guard stamina");
            reset();world.Player.Motor.Frame=40;world.Player.Motor.Facing=-1;hp=world.HP;laser.ResolveHits(world);check(world.HP<hp,"rear guard does not block beam");
            reset();hp=world.HP;world.Player.DashGuardReady=true;laser.ResolveHits(world);check(world.HP<hp&&!world.Player.DashGuardReady,"beam ignores dash guard too");
            reset();hp=world.HP;world.PlayerInvulnerable=30;laser.ResolveHits(world);check(world.HP==hp,"existing LOG hit invulnerability prevents damage");world.PlayerInvulnerable=0;laser.ResolveHits(world);check(world.HP<hp,"beam may connect later after invulnerability ends");
            reset();hp=world.HP;laser.ResolveHits(world,false);check(world.HP==hp,"damage toggle disables beam");laser.ResolveHits(world,true);check(world.HP<hp,"toggle does not consume disabled hit window");
            reset();world.PlayerBody=new FlashBounds();hp=world.HP;laser.ResolveHits(world);check(world.HP==hp,"absent player body does not collide");
            reset();world.PlayerBody=new FlashBounds{Left=100,Right=130,Top=180,Bottom=220,Valid=true};hp=world.HP;laser.ResolveHits(world);check(world.HP==hp,"player above beam can evade vertically");
            reset();world.PlayerBody=new FlashBounds{Left=730,Right=750,Top=320,Bottom=380,Valid=true};hp=world.HP;laser.ResolveHits(world);check(world.HP==hp,"original muzzle gap is not filled by an invisible extended collider");
            reset();world.PlayerBody=new FlashBounds{Left=765,Right=778,Top=320,Bottom=380,Valid=true};hp=world.HP;laser.ResolveHits(world);check(world.HP==hp,"source near-actor safe interval is preserved");
            reset();laser.Reset();hp=world.HP;laser.ResolveHits(world);check(world.HP==hp&&!laser.Playing,"interrupt/reset clears hit and warning state");
            reset();laser.Start(true,800,349.29525464,1,.8);advance(52);var early=laser.Bounds;world.PlayerBody=early;hp=world.HP;laser.ResolveHits(world);check(world.HP<hp,"KOG authored52nd-frame strike is active");world.PlayerInvulnerable=0;advance(69);world.PlayerBody=laser.Bounds;hp=world.HP;laser.ResolveHits(world);check(world.HP<hp,"KOG beam is separate from52nd-frame strike");
            foreach(var source in data.frames){var local=BossLaserAttack.LocalBounds(source);check(Math.Abs(local.Left-source.left)<1e-7&&Math.Abs(local.Right-source.right)<1e-7,"source horizontal collider restored "+(source.kog?"KOG":"GOG")+source.frame);}
            foreach(var source in data.frames)if(source.kog&&source.frame==69){laser.Start(true,800,349.29525464,1,.8);advance(69);var bounds=laser.Bounds;check(Math.Abs(bounds.Right-(800+source.right*.8))<1e-7,"near beam edge uses original source coordinate");check(Math.Abs(bounds.Left-(800+source.left*.8))<1e-7,"far beam reach remains fixed");check(Math.Abs(bounds.Top-(349.29525464+(source.top-55.5)*.8))<1e-7,"KOG beam collision shares visual pose normalization");}
            world.Reset();world.ClearEnemies();
            return new ArenaReport{passed=true,assertions=checks.Count,checks=checks.ToArray(),scope="Original KOG/GOG laser shape bounds and frame windows; LOG hit, guard, invulnerability, one accepted hit per window. Damage40/early20 and guard bypass are requested trial rules, not original LOG boss parameters."};
        }
    }
}
