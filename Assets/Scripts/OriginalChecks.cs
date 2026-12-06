using System;
using System.Linq;
using System.Collections.Generic;
using LogRush.Original;
namespace LogRush {
    [Serializable] public sealed class OriginalCheckReport {public bool passed;public int assertions;public string scope;public string[] checks;}
    public static class OriginalChecks {
        public static OriginalCheckReport Run(OriginalCatalog catalog){var checks=new List<string>();int n=0;
            Action<bool,string> check=(condition,name)=>{n++;if(!condition)throw new InvalidOperationException(name);checks.Add(name);};
            check(catalog.records.Count(r=>r.kind=="weapon")==40,"40 original weapon records");check(catalog.records.Count(r=>r.kind=="accessory")==24,"24 accessory records");check(catalog.sets.Length==10,"10 original armor set conditions");check(catalog.names.Length==29,"29 naming identifiers catalogued, conditional behavior not enabled");
            check(FlashMath.Round(-.5)==0&&FlashMath.Round(.5)==1,"AS3 rounding, including negative ties");
            var m=new OriginalMotor();m.Reset();m.Integrate();check(m.Y==368,"position integration rounds before collision");m.Resolve(new FlatOriginalMap());check(m.Y==367.5,"original half-pixel ground correction");
            m.Speed=5;m.Accelerate(1);check(Math.Abs(m.Speed-5.2)<1e-9,"original one-tick acceleration overshoot preserved");m.Accelerate(1);check(m.Speed==5,"next tick ground speed clamp");
            m.Airborne=true;m.JumpSpeed=-9.9;m.AirGravity();check(m.JumpSpeed==-10,"terminal fall speed 10 pixels/tick");m.Underwater=true;m.JumpSpeed=-4.9;m.AirGravity();check(m.JumpSpeed==-5,"underwater terminal speed 5");
            check(OriginalStats.IncomingDamage(30,50)==20,"original incoming damage fraction");
            double hp=10,mental=0;OriginalStats.Food("muk3",100,ref hp,ref mental);check(hp==30&&mental==25,"grape follows actual code: 20% HP and 25 mental");OriginalStats.Food("muk4",100,ref hp,ref mental);check(hp==80,"meat restores 50% max HP");
            var stats=OriginalStats.Calculate(catalog.Weapon("nomar"),catalog.Get("am_head1"),catalog.Get("am_mom1"),catalog.Get("am_shoes1"),catalog.Get("acce0"),catalog.sets.First(s=>s.head==1&&s.body==1&&s.feet==1));check(stats.MaxHP==110,"base armor adds 10 max HP");check(stats.AttackSpeed==catalog.Weapon("nomar")._as+1,"basic armor set adds 1 attack speed");
            var piercing=OriginalStats.Calculate(catalog.Weapon("nomar"),catalog.Get("am_head0"),catalog.Get("am_mom0"),catalog.Get("am_shoes0"),catalog.Get("acce2"),null);check(piercing.MaxSP==131.25,"preserve repeated original accessory multiplier, not description 125");
            check(Math.Abs(OriginalStats.SlamDamage(20,3,true)-(10+6*1.35))<1e-9,"Guillotine multiplier applies only to level-dependent term");
            var controller=new OriginalController(catalog,new FlatOriginalMap());controller.Motor.Speed=4;controller.Step(0,false,false,true,11);
            check(controller.Motor.X==204&&Math.Abs(controller.Motor.Speed-1.8)<1e-9,"integrate momentum before attack and friction");
            controller.Reset();controller.Step(0,true,false,true,11);check(controller.Motor.Frame==60&&!controller.Attack.Active,"simultaneous jump takes precedence over ground attack");
            controller.Step(0,false,false,false,11);check(controller.Motor.Airborne&&Math.Abs(controller.Motor.JumpSpeed-5.7)<1e-9,"short SPACE release launches with 6 before gravity");
            controller.Reset();controller.Step(-1,false,true,false,11);check(controller.Motor.Facing==-1,"guard entry follows held facing");
            for(int i=0;i<28;i++)controller.Step(0,false,false,false,11);check(controller.Motor.Action&&controller.Motor.GuardTicks==29,"guard cannot release before 30 ticks");
            controller.Step(0,false,false,false,11);check(!controller.Motor.Action,"guard unlocks at tick 30");
            controller.Reset();controller.Step(0,false,true,false,11);controller.Step(0,true,true,false,11);check(controller.Motor.Frame==60,"ordinary guard permits jump preparation");
            return new OriginalCheckReport{passed=true,assertions=n,checks=checks.ToArray(),scope="Static source port checks only; not a full Flash runtime replay or pixel-identical UI verification"};
        }
    }
}

