using System.Linq;
using LogRush.Character;
namespace LogRush.Original {
    // Original boss_stat_zip7237. Only placement is raised above the demo's controls footer.
    public sealed class OriginalEnemyHud {
        public readonly CharacterPlayer Display;readonly double[] hp,guard;
        public OriginalEnemyHud(TimelineData data){Display=new CharacterPlayer(data,7237);Display.Root.Visible=true;Display.Root.Playing=false;hp=(double[])Display.Root.Children.Values.First(x=>x.Name=="hp_var").Matrix.Clone();guard=(double[])Display.Root.Children.Values.First(x=>x.Name=="mp_var").Matrix.Clone();Set(1,1);}
        public void Set(double health,double resistance){Fill("hp_var",hp,health);Fill("mp_var",guard,resistance);}
        void Fill(string name,double[] original,double value){var m=(double[])original.Clone();m[0]*=System.Math.Max(0,System.Math.Min(1,value));Display.Root.Children.Values.First(x=>x.Name==name).Matrix=m;}
    }
}
