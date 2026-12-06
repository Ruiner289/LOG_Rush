using System;
using System.Collections.Generic;
using System.Linq;
using LogRush.Character;

namespace LogRush.Original {
    // camera at (400,240), stat_jib at (-390,-184), with its authored child transforms.
    public sealed class OriginalHud {
        public const double X=10,Y=56;
        public readonly CharacterPlayer Display;
        readonly Dictionary<string,double[]> authored=new Dictionary<string,double[]>();
        public OriginalHud(TimelineData data){Display=new CharacterPlayer(data,7084);
            foreach(var item in Display.Root.Children.Values.ToArray()){
                if(new[]{"money_v","fps_v","o2_gage","ship_gage"}.Contains(item.Name)){Display.Root.Children.Remove(item.Depth);continue;}
                if(item.Name!=null)authored[item.Name]=(double[])item.Matrix.Clone();
            }
            var arrows=Display.Root.Named("arrow_count_stat");foreach(var item in arrows.Children.Values.Where(i=>i.Name=="arrow_v").ToArray())arrows.Children.Remove(item.Depth);SetBow(false);
            Set(1,1,1);
        }
        public void SetMoney(bool visible){var label=Display.Root.Children.Values.FirstOrDefault(i=>i.Id==7079);if(label?.Child!=null)label.Child.Visible=visible;}
        public void SetBow(bool visible){Display.Root.Named("arrow_count_stat").Visible=visible;}
        public void Set(double hp,double sp,double mental){
            hp=Ratio(hp);sp=Ratio(sp);Fill("player_hp_var",hp);Fill("player_mental_var",sp);Fill("p_gage1",Ratio(mental));
            Blink("hp_gage_back",hp>0&&hp<=.2);Blink("mental_gage_back",sp<=.2);
        }
        static double Ratio(double v)=>double.IsNaN(v)?0:Math.Max(0,Math.Min(1,v));
        void Fill(string name,double ratio){var item=Display.Root.Children.Values.First(x=>x.Name==name);var m=(double[])authored[name].Clone();m[0]*=ratio;m[1]*=ratio;item.Matrix=m;}
        void Blink(string name,bool active){var clip=Display.Root.Named(name);if(!active)clip.Go(1);clip.Playing=active;}
        public void Tick()=>Display.Root.Tick();
    }
}
