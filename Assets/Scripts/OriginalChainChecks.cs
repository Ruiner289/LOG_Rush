using System;using System.Linq;using System.Collections.Generic;using LogRush.Character;
namespace LogRush.Original {
[Serializable]public sealed class ChainReport{public bool passed;public int assertions;public string[] checks;public string scope;}
public static class ChainChecks {
public static ChainReport Run(OriginalBattle w){int n=0;var names=new List<string>();Action<bool,string> check=(ok,name)=>{n++;if(!ok)throw new InvalidOperationException("Chain: "+name);names.Add(name);};var p=w.Player;var m=p.Motor;var c=p.Cancels;double critical=w.Stats.Critical;w.Stats.Critical=0;
Action reset=()=>{w.Reset();w.ClearEnemies();w.EnemyPassive=true;c.ClearTraining();c.AttackTrained=true;p.ThrustLevel=p.UpperLevel=p.SpinLevel=1;p.WeaponAttackSpeed=w.Weapon._as;p.Bow.Type=0;m.Combat=0;};
Action<string> request=target=>w.Step(0,false,false,false,false,false,target=="S",false,target=="W",target=="Q");
Action<string> hit=from=>{reset();w.SpawnGroup(new[]{245.0});w.Enemy.HP=w.Enemy.MaxHP=2000;w.Enemy.AI=-10000;w.Enemy.State=20;w.Enemy.Recover=-1;w.EnemyDisplay.SetState(20);for(int i=0;i<80;i++){if(from=="A")w.Step(0,false,false,i==0);else w.Step(0,false,false,false,false,false,i==0);if(w.Events.Any(e=>e.Kind=="enemy-hit"))return;}throw new InvalidOperationException("native hit fixture "+from);};
Func<string,double> cost=t=>(t=="S"?10:t=="W"?15:8)+(10-p.WeaponAttackSpeed);
Func<string,bool> selected=t=>t=="S"?m.Frame==140&&p.Attack.Kind==AttackKind.Thrust:t=="W"?m.Frame==160&&p.Attack.Kind==AttackKind.UpperGround:m.Frame==170&&p.Attack.Kind==AttackKind.SpinGround;
foreach(string from in new[]{"A","S"})foreach(string target in new[]{"S","W","Q"}){
 if(from=="S"&&target=="S")continue;
 hit(from);check(c.HitWindow,"actual "+from+" collision opens CA for "+target);int sourceState=m.Frame;w.SP=60;double payment=cost(target);request(target);
 check(selected(target)&&c.LinkedThisTick&&c.LinkSourceState==sourceState&&c.LinkTarget==target,"native "+from+" → "+target+" replaces action and reports correct transition");
 check(Math.Abs(w.SP-(60-payment))<1e-8&&p.CancelCostThisTick==payment,"native "+from+" → "+target+" pays skill cost once");check(!c.HitWindow,"native "+from+" → "+target+" consumes confirmed-hit permission");
 check(w.CancelEcho!=null&&w.CancelEcho.Pose.Root.Frame==sourceState&&w.Events.Count(e=>e.Kind=="cancel-link")==1,"native "+from+" → "+target+" freezes old pose before new display state");
 var echo=w.CancelEcho;int oldFrame=echo.Pose.Root.Children[1].Child.Frame;for(int i=0;i<6;i++)w.Step(0,false,false,false);check(echo.Pose.Root.Frame==sourceState&&echo.Pose.Root.Children[1].Child.Frame==oldFrame,"old "+from+" echo remains independent after "+target+" advances");
}
hit("S");int thrustSerial=p.Attack.Serial;w.SP=60;
for(int i=0;i<5;i++){request("S");check(p.Attack.Serial==thrustSerial&&p.Attack.Kind==AttackKind.Thrust&&!c.LinkedThisTick&&p.CancelCostThisTick==0&&w.SP==60,"basic thrust rejects repeat S without payment or restart tick"+i);}
for(int i=0;i<150&&p.Attack.Active;i++)w.Step(0,false,false,false);
request("S");check(p.Attack.Serial==thrustSerial+1&&p.Attack.Kind==AttackKind.Thrust&&p.Attack.Active,"S can start a new thrust after full recovery");
foreach(string target in new[]{"S","W","Q"}){
 hit("A");c.AttackTrained=false;w.SP=60;request(target);check(m.Frame==80&&p.CancelCostThisTick==0&&w.CancelEcho==null,"untrained CA rejects "+target+" without payment or echo");
 reset();w.Step(0,false,false,true);request(target);check(m.Frame==80&&p.CancelCostThisTick==0&&w.CancelEcho==null,"whiff cannot force "+target);
 hit("A");c.HitAge=17;request(target);check(m.Frame==80&&!c.HitWindow&&p.CancelCostThisTick==0&&w.CancelEcho==null,"18th-tick expiration blocks "+target);
 hit("A");w.SP=cost(target)-.001;request(target);check(m.Frame==80&&p.CancelCostThisTick==0&&w.CancelEcho==null,"insufficient SP blocks "+target+" before regeneration");
 hit("A");w.SP=cost(target);request(target);check(selected(target)&&w.SP==0,"exact SP threshold permits "+target);
 hit("A");if(target=="S")p.ThrustLevel=0;else if(target=="W")p.UpperLevel=0;else p.SpinLevel=0;request(target);check(m.Frame==80&&p.CancelCostThisTick==0&&w.CancelEcho==null,"unlearned "+target+" cannot consume CA");
 hit("A");p.WeaponAttackSpeed=8;w.SP=60;double payment=cost(target);request(target);check(selected(target)&&p.CancelCostThisTick==payment&&Math.Abs(w.SP-(60-payment))<1e-8,"raw weapon AS8 controls "+target+" payment");
 hit("A");p.Boost.Active=p.Boost.Latched=true;w.PowerGauge=50;request(target);check(selected(target)&&c.LinkedThisTick&&w.CancelEcho==null,"rage preserves "+target+" link while suppressing separate cancel echo");
}
reset();c.JumpTrained=c.GuardTrained=true;w.Step(0,false,false,true);for(int i=0;i<100&&!c.GuardReady;i++)w.Step(0,false,false,false);w.SP=40;double guardCost=15-p.WeaponAttackSpeed;w.Step(0,false,true,false);check(m.Frame==40&&c.GuardedThisTick&&c.LinkTarget=="CG"&&w.CancelEcho!=null&&w.SP==40-guardCost,"trained CG pays raw cost and captures source old pose");
reset();c.JumpTrained=true;w.Step(0,false,false,true);for(int i=0;i<100&&!c.JumpReady;i++)w.Step(0,false,false,false);w.SP=40;w.Step(0,true,false,false);check(m.Frame==60&&c.JumpedThisTick&&w.CancelEcho==null&&w.SP==40,"CJ is free and does not call player_afterimg");
reset();c.HitWindow=true;c.HitAge=0;m.Frame=240;m.Action=true;w.SP=60;request("S");check(!c.HitWindow&&m.Frame==240&&w.CancelEcho==null,"source magic-state range closes force-link permission");
reset();m.Airborne=true;m.Frame=70;m.Y=100;m.AirAction=true;c.ConfirmHit();request("Q");check(m.Frame==70&&p.CancelCostThisTick==0&&w.CancelEcho==null,"CA does not invent an airborne action-lock bypass");
hit("A");request("W");check(w.CancelEcho!=null,"reset fixture contains echo");w.Reset();check(w.CancelEcho==null&&!c.VisualRequested&&c.LinkTarget==null,"reset clears transition metadata and echo");
var latch=new OriginalActionLatch();bool a,s,up,q;latch.Take(true,false,false,false,false,out a,out s,out up,out q);latch.Take(true,true,false,false,false,out a,out s,out up,out q);check(!s,"held A keeps source shared latch closed for S");latch.Release();latch.Take(false,true,false,false,false,out a,out s,out up,out q);check(s,"release then S reopens shared input latch");
w.Stats.Critical=critical;c.ClearTraining();w.Reset();return new ChainReport{passed=true,assertions=n,checks=names.ToArray(),scope="Native A to S/W/Q and S to W/Q; basic S-to-S rejected, skill costs, learning/training/expiry/insufficient-SP rejection, rage suppression of one-shot echoes, CG/CJ and shared latch. Existing CA/CJ/CG source fixtures remain separate. Dash-contact recoil, full Flash callback ordering and exact filter pixels are not generalized into a universal cancel rule."};
}
}}
