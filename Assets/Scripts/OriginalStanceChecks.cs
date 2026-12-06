using System;
using System.Collections.Generic;
using System.Linq;

namespace LogRush.Original {
    [Serializable] public sealed class StanceReport {public bool passed;public int assertions;public string[] checks;public string scope;}
    public static class StanceChecks {
        public static StanceReport Run(OriginalBattle world){
            var names=new List<string>();int count=0;Action<bool,string> check=(ok,name)=>{count++;if(!ok)throw new InvalidOperationException(name);names.Add(name);};
            Action reset=()=>{world.Reset();world.ClearEnemies();world.UpdateBounds();};
            reset();double sp=world.SP;world.Step(0,false,false,false,false,true);
            check(world.Player.Motor.Frame==30&&world.Player.Motor.CrouchFrame==35,"stationary Down seeks authored sit frame 35");
            check(world.SP==sp&&world.Player.Motor.StanceCost==0&&!world.Player.Motor.RollStartedThisTick,"stationary crouch never charges roll stamina");
            check(world.PlayerDisplay.Root.Named("sit").Frame==35,"display uses the exact stationary crouch frame");
            for(int i=0;i<32;i++)world.Step(0,false,false,false);check(world.Player.Motor.Action,"released crouch stays locked before source tick 34");world.Step(0,false,false,false);check(!world.Player.Motor.Action,"released crouch unlocks at tick 34");
            reset();world.Step(0,false,false,false,false,true);world.Step(0,true,false,false,false,true);check(world.Player.Motor.Frame==60,"stationary crouch permits source jump preparation");
            reset();world.Step(1,false,false,false,false,true);check(world.Player.Motor.Frame==30&&world.Player.Motor.CrouchFrame==1,"direction plus Down starts the native roll");
            check(world.SP==sp-7.5&&world.Player.Motor.Speed==7.3,"roll charges 7.5 once then applies source late friction");
            check(world.Events.Count(e=>e.Sound=="roll")==1&&world.PlayerInvulnerable==0,"roll emits original sound without granting invented invulnerability");
            world.Step(1,true,false,false,false,true);check(world.Player.Motor.Frame==30&&!world.Player.Motor.CrouchJumpAllowed,"rolling cannot use the stationary crouch jump permission");
            int rollEvents=1,dusts=0;for(int i=0;i<50;i++){world.Step(1,false,false,false,false,true);rollEvents+=world.Events.Count(e=>e.Sound=="roll");dusts+=world.Player.Motor.DustThisTick?1:0;}
            check(rollEvents==1&&world.Player.Motor.CrouchFrame==35&&world.Player.Motor.Action,"holding Down reaches frame 35 without repeated rolls or charges");
            check(dusts==1,"roll creates dust exactly once at sit frame 20");
            check(world.SP>sp-7.5,"crouch uses its source stamina regeneration path");
            world.Step(0,false,false,false);world.Step(0,false,false,true);check(world.Player.Attack.Active,"attack works after released roll lock ends");
            reset();world.Step(-1,false,false,false,false,true);check(world.Player.Motor.Facing==-1&&world.Player.Motor.Speed==-7.3,"left roll mirrors authored facing and speed");
            reset();world.Player.Motor.Speed=-10;world.Player.Motor.Facing=-1;world.Step(0,false,false,false,false,true);check(Math.Abs(world.Player.Motor.Speed+9.8)<1e-8,"roll preserves existing speed magnitude above 7.5");
            reset();world.SP=0;world.Player.Motor.Combat=0;world.Step(1,false,false,false,false,true);check(world.Player.Motor.CrouchFrame==35&&!world.Player.Motor.RollStartedThisTick&&world.SP<1,"insufficient stamina falls back to crouch without deduction");
            reset();world.SP=7.3;world.Player.Motor.Combat=0;world.Step(1,false,false,false,false,true);check(world.Player.Motor.RollStartedThisTick&&world.SP==0,"source regeneration runs before roll eligibility at the exact boundary");
            reset();world.SP=7.299999;world.Player.Motor.Combat=0;world.Step(1,false,false,false,false,true);check(!world.Player.Motor.RollStartedThisTick,"just below the regenerated threshold does not roll");
            reset();world.Step(0,false,false,true,false,true);check(world.Player.Motor.Frame==80,"basic attack has source priority over fresh Down");
            reset();world.Step(0,true,true,true,false,true);check(world.Player.Motor.Frame==60,"jump preparation wins simultaneous attack guard and Down");
            reset();world.Step(0,false,true,false,false,true);check(world.Player.Motor.Frame==40,"fresh guard has source priority over fresh Down");
            reset();world.Player.Motor.Airborne=true;world.Player.Motor.Y=300;world.Player.Motor.Frame=70;world.Step(1,false,false,false,false,true);check(world.Player.Motor.Frame==70&&world.Player.Motor.StanceCost==0,"Down cannot start a ground roll in the air");
            reset();world.Player.Motor.Action=true;world.Player.Motor.Frame=100;world.PlayerStun=10;world.Step(1,false,false,false,false,true);check(world.Player.Motor.Frame==100&&world.Player.Motor.StanceCost==0,"hit action lock cannot start a roll");
            reset();for(int i=0;i<20;i++)world.Step(1,false,false,false,false,true);var dust=world.Effects.First(e=>e.Display.Root.Definition.id==1012);
            check(dust.Life==45&&dust.X==world.Player.Motor.DustX&&dust.Y==world.Player.Motor.DustY,"dust uses source placement and manager terminal frame 46");
            for(int i=0;i<45;i++)world.Step(0,false,false,false);check(!world.Effects.Contains(dust),"dust is removed instead of looping after its last frame");
            world.Reset();check(world.Player.Motor.CrouchFrame==0&&world.Player.Motor.CrouchTicks==0&&!world.Player.Motor.CrouchJumpAllowed,"reset clears crouch pose lock and permission");
            world.Enemy.X=255;world.Enemy.State=60;world.EnemyDisplay.SetState(60);world.EnemyDisplay.Root.Named("A1").Go(29);world.Step(0,false,false,false);world.ClearEnemies();
            bool opacity=true;for(int i=1;i<=30;i++){world.Step(0,false,false,false);opacity&=world.PlayerOpacity==((i/2)%2==0?1:0);}world.Step(0,false,false,false);
            check(opacity&&world.PlayerOpacity==1,"hit blinking uses source alpha 0/1 on every second tick and restores after tick 30");
            world.Reset();world.HP=1;world.Enemy.X=255;world.Enemy.State=60;world.EnemyDisplay.SetState(60);world.EnemyDisplay.Root.Named("A1").Go(29);world.Step(0,false,false,false);
            check(world.PlayerDead&&world.PlayerInvulnerable==0&&world.PlayerOpacity==1,"lethal hit does not start a new living-player invulnerability blink");world.Reset();
            return new StanceReport{passed=true,assertions=count,checks=names.ToArray(),scope="Native crouch/roll input, cost, source ordering, lock, jump permission, animation, sound events and dust; base hit blink timing. No full Flash runtime ordering, environmental modifiers or remaining player actions are claimed complete."};
        }
    }
}
