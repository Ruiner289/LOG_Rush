using System;
using System.Collections.Generic;
using System.Linq;

namespace LogRush.Character {
    [Serializable] public sealed class Label {public string name; public int frame;}
    [Serializable] public sealed class FrameAction {public int frame;public bool stop,hide;public string go;}
    [Serializable] public sealed class Placement {public int depth,flags,id=-1,ratio=-1,clip=-1;public bool remove;public string name;public double[] matrix,color;}
    [Serializable] public sealed class TimelineFrame {public Placement[] ops;}
    [Serializable] public sealed class Definition {public int id,total;public string kind,name;public Label[] labels;public TimelineFrame[] frames;public FrameAction[] actions;}
    [Serializable] public sealed class TimelineData {public string source;public int root;public Definition[] definitions;}
    [Serializable] public sealed class Geometry {public int id,ratio;public float[] vertices,uv,paint;public int[] colors,indices;}
    [Serializable] public sealed class GeometryData {public Geometry[] meshes;}
    public sealed class DisplayItem {
        public int Id,Depth,Ratio,ClipDepth=-1;public string Name;public double[] Matrix={1,0,0,1,0,0},Color={1,1,1,1,0,0,0,0};public Clip Child;
    }
    // A deliberately small display-list interpreter. Gameplay frame scripts remain in OriginalCore.
    // It preserves per-state frame counts and transforms instead of normalizing animation lengths.
    public sealed class Clip {
        readonly CharacterPlayer owner;public readonly Definition Definition;
        public readonly SortedDictionary<int,DisplayItem> Children=new SortedDictionary<int,DisplayItem>();
        public int Frame;public bool Playing=true,Visible=true;
        public Clip(CharacterPlayer owner,Definition definition){this.owner=owner;Definition=definition;Go(1);}
        void Apply(int index){foreach(var op in Definition.frames[index-1].ops){
            if(op.remove){Children.Remove(op.depth);continue;}
            DisplayItem item;bool replace=!Children.TryGetValue(op.depth,out item)||(op.flags&1)==0||(op.id>=0&&op.id!=item.Id);
            if(replace){var old=item;item=new DisplayItem{Depth=op.depth,Id=op.id>=0?op.id:old!=null?old.Id:-1};
                if((op.flags&1)!=0&&old!=null){item.Matrix=old.Matrix;item.Color=old.Color;item.Name=old.Name;item.ClipDepth=old.ClipDepth;}
                Definition def;if(owner.Definitions.TryGetValue(item.Id,out def)&&def.kind=="sprite")item.Child=new Clip(owner,def);
                Children[op.depth]=item;
            }
            if(op.matrix!=null&&op.matrix.Length==6)item.Matrix=op.matrix;
            if(op.color!=null&&op.color.Length==8)item.Color=op.color;
            if(op.name!=null)item.Name=op.name;if(op.ratio>=0)item.Ratio=op.ratio;if(op.clip>=0)item.ClipDepth=op.clip;
        }}
        public void Go(int frame){frame=Math.Max(1,Math.Min(Definition.total,frame));if(frame==Frame)return;
            // Flash seeking constructs the destination display list without running intermediate frame scripts.
            if(frame<Frame){Children.Clear();Frame=0;}
            while(Frame<frame)Apply(++Frame);
            if(Definition.actions!=null){var a=Definition.actions.FirstOrDefault(x=>x.frame==Frame);if(a!=null){if(a.stop)Playing=false;if(a.hide)Visible=false;if(!string.IsNullOrEmpty(a.go)){int target=Label(a.go);if(target>0&&target!=Frame)Go(target);}}}
            owner.Configure(this);
        }
        public int Label(string name){var l=Definition.labels==null?null:Definition.labels.FirstOrDefault(x=>x.name==name);return l==null?0:l.frame;}
        public void Rewind(){Children.Clear();Frame=0;Playing=Visible=true;Go(1);}
        public void Tick(){// Capture existing children so a newly placed clip begins on its first frame this tick.
            var existing=Children.Values.Select(x=>x.Child).Where(x=>x!=null).ToArray();
            foreach(var child in existing)child.Tick();
            if(Playing&&Definition.total>1)Go(Frame>=Definition.total?1:Frame+1);
        }
        public Clip Named(string name){foreach(var c in Children.Values){if(c.Name==name)return c.Child;}return null;}
    }
    public sealed class CharacterPlayer {
        public readonly Dictionary<int,Definition> Definitions;public readonly Clip Root;public string Weapon="nomar";public int BowType=1;
        public CharacterPlayer(TimelineData data,int rootId=-1){Definitions=data.definitions.ToDictionary(x=>x.id);Root=new Clip(this,Definitions[rootId<0?data.root:rootId]);Root.Playing=false;}
        public void Configure(Clip clip){if(clip.Definition.id==7865){clip.Playing=false;int frame=BowType>=5?10:BowType>=4?40:BowType>=3?30:BowType>=2?20:1;if(clip.Frame!=frame)clip.Go(frame);}
            if(clip.Definition.id==352){clip.Visible=false;clip.Playing=false;}
            string name=clip.Definition.name??"";
            if(name.Contains("weapon_")||name.Contains("weapon2_")||name.Contains("hero_jansang")){
                clip.Playing=false;int frame=clip.Label(Weapon);if(frame>0&&frame!=clip.Frame)clip.Go(frame);
            }
        }
        public void SetBowType(int type){if(BowType==type)return;BowType=type;Visit(Root,Configure);}
        public void SetWeapon(string weapon){if(Weapon==weapon)return;Weapon=weapon;Visit(Root,Configure);}
        public void Reset(){Root.Rewind();Root.Playing=false;}
        public CharacterPlayer Snapshot(){var copy=new CharacterPlayer(new TimelineData{root=Root.Definition.id,definitions=Definitions.Values.ToArray()});copy.Weapon=Weapon;copy.BowType=BowType;CopyPose(Root,copy.Root,copy);return copy;}
        static void CopyPose(Clip source,Clip target,CharacterPlayer owner){target.Go(source.Frame);target.Playing=false;target.Visible=source.Visible;target.Children.Clear();foreach(var item in source.Children.Values){var clone=new DisplayItem{Id=item.Id,Depth=item.Depth,Ratio=item.Ratio,ClipDepth=item.ClipDepth,Name=item.Name,Matrix=(double[])item.Matrix.Clone(),Color=(double[])item.Color.Clone()};if(item.Child!=null){clone.Child=new Clip(owner,item.Child.Definition);CopyPose(item.Child,clone.Child,owner);}target.Children[clone.Depth]=clone;}}
        public void SetState(int state){Root.Go(state);Root.Playing=false;}
        public void TickState(int state){Root.Tick();SetState(state);}
        static void Visit(Clip clip,Action<Clip> visit){visit(clip);foreach(var item in clip.Children.Values.ToArray())if(item.Child!=null)Visit(item.Child,visit);}
        public void Step(int state,int attackFrame,double jumpSpeed,int attackMode=0,int crouchFrame=0,int recoveryPose=0,bool airHit=false){Root.Tick();Root.Go(state);Root.Playing=false;
            if(state==30&&crouchFrame>0){var sit=Root.Named("sit");if(sit!=null){sit.Playing=false;sit.Go(crouchFrame);}}
            var attack=Root.Named("player_A");if(state==80&&attack!=null){attack.Playing=false;attack.Go(Math.Max(1,attackFrame));}
            var counter=Root.Named("player_counter");if(state==150&&counter!=null){counter.Playing=false;counter.Go(Math.Max(1,attackFrame));}
            var charge=Root.Named("player_dolbe");if(state==210&&charge!=null){charge.Playing=false;charge.Go(Math.Max(1,attackFrame));}
            var impact=Root.Named("player_jjicgi");if(state==180&&impact!=null){impact.Playing=false;impact.Go(Math.Max(1,attackFrame));}
            var spin=Root.Children.Values.Select(x=>x.Child).FirstOrDefault(x=>x!=null&&x.Definition.id==7725);if(state==170&&spin!=null){spin.Playing=false;spin.Go(Math.Max(1,attackFrame));}
            var upper=Root.Named("player_olch");if(state==160&&upper!=null){upper.Playing=false;upper.Go(Math.Max(1,attackFrame));}
            var dash=Root.Named("player_dash");if(state==200&&dash!=null){dash.Playing=false;dash.Go(Math.Max(1,attackFrame));}
            var thrust=Root.Named("player_jjirgi");if(state==140&&thrust!=null){thrust.Playing=false;thrust.Go(Math.Max(1,attackFrame));}
            var jumping=Root.Named("jumped");if(state==70&&jumping!=null){jumping.Playing=false;jumping.Go(attackMode==11?100:attackMode==12?110:attackMode==9?90:attackMode==10?80:attackMode==6?50:attackMode==7?40:attackMode==1?20:jumpSpeed>0?1:10);if(attackMode==11||attackMode==12){var d=attackMode==11?jumping.Children.Values.Select(x=>x.Child).FirstOrDefault(x=>x!=null&&x.Definition.id==7578):jumping.Named("nech3");if(d!=null){d.Playing=false;d.Go(Math.Max(1,attackFrame));}}if(attackMode==10){var b=jumping.Named("bingle");if(b!=null){b.Playing=false;b.Go(Math.Max(1,attackFrame));}}if(attackMode==6||attackMode==7){var u=jumping.Named(attackMode==6?"olch_1":"olch_2");if(u!=null){u.Playing=false;u.Go(Math.Max(1,attackFrame));}}if(attackMode==1){var air=jumping.Named("jump_A");if(air!=null){air.Playing=false;air.Go(Math.Max(1,attackFrame));}}}
            ApplyRecoveryPose(recoveryPose,airHit);
        }
        public void ApplyMagic(int frame,bool air){var clip=Root.Named("player_magic1");if(!air&&Root.Frame==220&&clip!=null){clip.Go(frame);clip.Playing=false;}if(air&&Root.Frame==70){var j=Root.Named("jumped");j?.Go(130);if(j!=null){j.Playing=false;var c=j.Named("jump_skill1");if(c!=null){c.Go(frame);c.Playing=false;}}}}
        public void ApplyBow(int frame,int legState,int legFrame,double angle,double x,double y){
            if(Root.Frame!=260)return;var bow=Root.Named("bowaction");if(bow==null)return;var leg=bow.Named("leg");if(leg!=null){leg.Go(legState);leg.Playing=false;var moving=leg.Named(legState==10?"leg_front":"leg_back");if(moving!=null){moving.Go(legFrame);moving.Playing=false;}}
            var upper=bow.Children.Values.FirstOrDefault(i=>i.Name=="arr_sang");if(upper==null)return;double r=angle*Math.PI/180;upper.Matrix=new[]{Math.Cos(r),Math.Sin(r),-Math.Sin(r),Math.Cos(r),x,y};var road=upper.Child?.Named("road_action");if(road!=null){road.Go(frame);road.Playing=false;}
        }
        public void ApplyRecoveryPose(int pose,bool airHit){
            if(airHit)Root.Named("jumped")?.Go(30);
            if(pose<=0)return;
            var clip=Root.Frame==130?Root.Named("down"):Root.Frame==100||Root.Frame==110?Root.Children.Values.Select(x=>x.Child).FirstOrDefault(x=>x!=null&&(x.Definition.id==7659||x.Definition.id==7674)):null;
            if(clip!=null){clip.Playing=false;clip.Go(pose);}
        }
        public static double[] Multiply(double[] a,double[] b)=>new[]{a[0]*b[0]+a[2]*b[1],a[1]*b[0]+a[3]*b[1],a[0]*b[2]+a[2]*b[3],a[1]*b[2]+a[3]*b[3],a[0]*b[4]+a[2]*b[5]+a[4],a[1]*b[4]+a[3]*b[5]+a[5]};
        public static double[] ColorMultiply(double[] a,double[] b)=>new[]{a[0]*b[0],a[1]*b[1],a[2]*b[2],a[3]*b[3],a[0]*b[4]+a[4],a[1]*b[5]+a[5],a[2]*b[6]+a[6],a[3]*b[7]+a[7]};
    }
}

