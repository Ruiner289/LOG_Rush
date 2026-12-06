using System;
using System.Collections.Generic;
using System.Linq;
using LogRush.Character;
namespace LogRush.Original {
    public sealed partial class OriginalBattle {
        public readonly List<BattleEffect> MagicPillars=new List<BattleEffect>();
        void TickMagicPillars(){
            foreach(var e in Effects.Where(e=>e.Display.Root.Definition.id==846).ToArray()){
                int f=e.Display.Root.Frame;
                if(f==11)Events.Add(new BattleEvent{Kind="magic3-rise",Sound="magic3-rise",X=e.X,Y=e.Y});
                if(f==23){SlowRate=45;SlowTicks=5+(int)Player.Magic.Level;Events.Add(new BattleEvent{Kind="magic3-erupt",Sound="magic3-erupt",X=e.X,Y=e.Y});Events.Add(new BattleEvent{Kind="magic3-electric",Sound="magic3-electric",X=e.X,Y=e.Y});}
                // eff_magidoong.frame57 uses FIFO shift, independently of the caster's current action.
                if(f==57&&MagicPillars.Count>0)MagicPillars.RemoveAt(0);
            }
        }
        void TickMagic3(){var a=Player.Magic3;var m=Player.Motor;
            if(a.Active){var clip=PlayerDisplay.Root.Named("player_magic3");if(clip!=null){clip.Go(a.Frame);clip.Playing=false;}}
            if(a.SlamThisTick)Events.Add(new BattleEvent{Kind="magic3-slam",Sound="magic3-slam",X=m.X,Y=m.Y});
            foreach(var pillar in a.Spawned){var display=new CharacterPlayer(timelines,846);display.Root.Playing=true;var effect=new BattleEffect{Display=display,X=pillar.X,Y=pillar.Y,Scale=pillar.Scale,Life=81};Effects.Add(effect);MagicPillars.Add(effect);}
            if(a.Spawned.Count>0){SlowRate=20;SlowTicks=3;}
        }
        public FlashBounds MagicPillarBounds(BattleEffect e)=>Collision.BoundsMatrix(e.Display.Root,new[]{e.Scale,0.0,0,e.Scale,e.X,e.Y},"hit");
        void HitMagic3(){foreach(var pillar in MagicPillars){if(!OriginalMagic3.Hits(pillar.Display.Root.Frame)||!MagicPillarBounds(pillar).Intersects(EnemyBody))continue;
            var m=Player.Motor;double chance=EffectiveCritical*((Enemy.X>m.X&&Enemy.Facing==-1||Enemy.X<=m.X&&Enemy.Facing==1)?2:1);bool crit=chance>random.NextDouble()*100;
            double raw=OriginalMagic3.Damage(EffectiveAttack,Weapon._edmg,Player.Magic.Level,Weapon._hitef=="hit2"),knock=1;if(crit){raw*=1.5;knock*=1.2;}
            Enemy.HP=Math.Max(0,Enemy.HP-raw);HitFeedback.MobRatio=Enemy.HP/Enemy.MaxHP;Enemy.JumpSpeed=12;Enemy.State=30;Enemy.Recover=30;Enemy.Speed=(Enemy.X>m.X?1:-1)*knock;EnemyDisplay.SetState(30);SlowRate=30;SlowTicks=crit?2:1;
            // Source param11=false: three fragments, without the eff_sagi impact flash.
            for(int i=0;i<3;i++)AddMagicParticle(Enemy.X,Enemy.Y);
            Events.Add(new BattleEvent{Kind="enemy-hit",Sound="cut2",X=Enemy.X,Y=Enemy.Y-25,Damage=raw,Critical=crit});
            if(Enemy.HP<=0){Enemy.Dead=true;Enemy.State=70;EnemyDisplay.SetState(70);Defeats++;AddEffect(1152,Enemy.X,Enemy.Y,null);Events.Add(new BattleEvent{Kind="enemy-die",X=Enemy.X,Y=Enemy.Y,SpeedX=Enemy.Speed,SpeedY=Enemy.JumpSpeed});}break;
        }}
    }
}

