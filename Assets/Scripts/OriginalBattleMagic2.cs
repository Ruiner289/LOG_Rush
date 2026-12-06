using System;
using System.Linq;
using LogRush.Character;
namespace LogRush.Original {
    public sealed partial class OriginalBattle {
        public BattleEffect MagicBeam,MagicBeamTip;
        public bool BeamPiercesEnemies;
        public double BeamLength {get;private set;}
        void ClearMagic2(){MagicBeam=MagicBeamTip=null;BeamLength=0;}
        void ReleaseMagicBeam(bool interrupted){
            if(MagicBeam!=null&&MagicBeam.Life==int.MaxValue){MagicBeam.Display.Root.Go(interrupted?32:6);MagicBeam.Age=0;MagicBeam.Life=interrupted?1:27;}
            if(MagicBeamTip!=null){Effects.Remove(MagicBeamTip);MagicBeamTip=null;}
        }
        void TickMagic2(){var a=Player.Magic2;var m=Player.Motor;
            if(!a.Active){ReleaseMagicBeam(true);return;}
            var clip=PlayerDisplay.Root.Named("player_magic2");if(clip!=null){clip.Go(a.Frame);clip.Playing=false;}
            if(a.Frame==62){AddEffect(1012,m.X+35*m.Facing,m.Y+35,null);var dust=Effects.Last();dust.BehindPlayer=true;dust.Facing=-m.Facing;dust.StretchX=1.2;dust.StretchY=.9;
                var wave=new CharacterPlayer(timelines,487);wave.Root.Playing=true;Effects.Add(new BattleEffect{BehindPlayer=true,Display=wave,X=m.X-15*m.Facing,Y=m.Y+10,Facing=m.Facing,Life=36});
                SlowTicks=5;SlowRate=20;Events.Add(new BattleEvent{Kind="magic2-charge",Sound="magic2-fire",X=m.X,Y=m.Y});}
            if(a.Frame==66){MagicBeam=new BattleEffect{BehindPlayer=true,Display=new CharacterPlayer(timelines,479),X=m.X+85*m.Facing,Y=m.Y-11,Facing=m.Facing,StretchX=0,StretchY=.7+.2*Player.Magic.Level,Life=int.MaxValue};MagicBeam.Display.Root.Playing=true;Effects.Add(MagicBeam);
                MagicBeamTip=new BattleEffect{BehindPlayer=true,Display=new CharacterPlayer(timelines,503),X=MagicBeam.X,Y=MagicBeam.Y,StretchX=0,StretchY=MagicBeam.StretchY,Life=int.MaxValue};MagicBeamTip.Display.Root.Playing=true;Effects.Add(MagicBeamTip);}
            if(a.BeamWindow&&MagicBeam!=null){
                if(MagicBeam.Display.Root.Frame>=5)MagicBeam.Display.Root.Go(1);
                if(MagicBeamTip.Display.Root.Frame>=9)MagicBeamTip.Display.Root.Go(1);
                // width includes the authored hit clip, as Flash DisplayObject.width does.
                double unitWidth=Collision.Bounds(MagicBeam.Display.Root,0,0,1).Right-Collision.Bounds(MagicBeam.Display.Root,0,0,1).Left;
                double sourceReach=OriginalMagic2.Reach(0,0,1,(distance,unused)=>{double end=MagicBeam.X+unitWidth*distance/207.6*m.Facing;
                    return Player.Map.Point(end,MagicBeam.Y)||!BeamPiercesEnemies&&enemies.Any(e=>!e.Model.Dead&&ActorContains(e,end,MagicBeam.Y));});
                double reachedScale=sourceReach/207.6;BeamLength=unitWidth*reachedScale;
                MagicBeam.StretchX=reachedScale;MagicBeamTip.Facing=m.Facing;MagicBeamTip.StretchX=1;MagicBeamTip.X=MagicBeam.X+BeamLength*m.Facing;
            }
            if(a.Frame==101)ReleaseMagicBeam(false);
        }
        public FlashBounds MagicBeamBounds()=>MagicBeam==null?new FlashBounds():Collision.BoundsMatrix(MagicBeam.Display.Root,new[]{MagicBeam.Facing*MagicBeam.StretchX,0.0,0,MagicBeam.StretchY,MagicBeam.X,MagicBeam.Y},"hit");
        void HitMagic2(){var a=Player.Magic2;var m=Player.Motor;if(!a.Active)return;
            bool kick=a.Frame==63&&Collision.Bounds(PlayerDisplay.Root,m.X,m.Y,m.Facing,"player_magic2","hit").Intersects(EnemyBody);
            bool beam=a.BeamWindow&&MagicBeam!=null&&(MagicBeam.Display.Root.Frame==1||MagicBeam.Display.Root.Frame==3)&&MagicBeamBounds().Intersects(EnemyBody);
            if(!kick&&!beam)return;
            double chance=EffectiveCritical*((Enemy.X>m.X&&Enemy.Facing==-1||Enemy.X<=m.X&&Enemy.Facing==1)?2:1);bool crit=chance>random.NextDouble()*(kick?50:100);
            double raw=kick?EffectiveAttack+Weapon._edmg:OriginalMagic2.Damage(EffectiveAttack,Weapon._edmg,Player.Magic.Level,Weapon._hitef=="hit2");
            double knock=kick?6*Weapon._nug:6;if(crit){raw*=1.5;knock*=kick?1.3:1.2;}
            double damage=kick?OriginalStats.IncomingDamage(raw,20)+Weapon._edmg*(crit?1.5:1)*(Weapon._ele==0?.75:1):raw;
            Enemy.HP=Math.Max(0,Enemy.HP-damage);HitFeedback.MobRatio=Enemy.HP/Enemy.MaxHP;Enemy.JumpSpeed=kick?0:1;Enemy.State=kick&&!Enemy.Airborne?20:30;Enemy.Recover=kick?Math.Max(1,30-Enemy.HitReduction++):30;Enemy.Speed=(Enemy.X>m.X?1:-1)*knock;EnemyDisplay.SetState(Enemy.State);
            SlowRate=30;SlowTicks=kick?(crit?5:(int)(4+Weapon._del)):(crit?2:1);
            if(kick){Player.Cancels.ConfirmHit();for(int i=0;i<3;i++)AddParticle(false,Enemy.X,Enemy.Y);double dx=Enemy.X-m.X,dy=Enemy.Y-m.Y,angle=Math.Atan2(dy,dx);AddEffect(668,m.X+Math.Cos(angle)*Math.Abs(dx/1.5),m.Y+Math.Sin(angle)*Math.Abs(dy/1.5),Weapon._hitef,angle*180/Math.PI);}
            else {double x=MagicBeam.X+BeamLength*m.Facing,y=MagicBeam.Y;AddEffect(739,x,y,null,visualRandom.NextDouble()*360);for(int i=0;i<4;i++)AddMagicParticle(x,y);}
            Events.Add(new BattleEvent{Kind="enemy-hit",Sound=kick?"cut1":"cut2",X=Enemy.X,Y=Enemy.Y-25,Damage=damage,Critical=crit});
            if(Enemy.HP<=0){Enemy.Dead=true;Enemy.State=70;EnemyDisplay.SetState(70);Defeats++;AddEffect(1152,Enemy.X,Enemy.Y,null);Events.Add(new BattleEvent{Kind="enemy-die",X=Enemy.X,Y=Enemy.Y,SpeedX=Enemy.Speed,SpeedY=Enemy.JumpSpeed});}
        }
    }
}



