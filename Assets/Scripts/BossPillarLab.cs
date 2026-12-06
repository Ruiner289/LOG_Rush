using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        BossPillarAttack bossPillar;
        void InitBossPillar(){bossPillar=new BossPillarAttack(JsonUtility.FromJson<BossPillarData>(Resources.Load<TextAsset>("BossArena/PillarHits").text));}
        void ResetBossPillar(){bossPillar?.Reset();}
        void TickBossPillar(){if(bossPillar==null)return;var b=battle.BossTarget;if(b==null||b.Groggy||b.Dead){ResetBossPillar();return;}bossPillar.Tick();bossPillar.ResolveHits(battle,rangedDamage);}
        void DrawBossPillar(){if(!showHitboxes||bossPillar==null)return;foreach(var b in bossPillar.Bounds){float l=(float)(b.Left-character.CameraX),t=(float)b.Top,w=(float)(b.Right-b.Left),h=(float)(b.Bottom-b.Top);Box(new Rect(l,t,w,1),Color.magenta);Box(new Rect(l,t,1,h),Color.magenta);Box(new Rect(l,t+h,w,1),Color.magenta);Box(new Rect(l+w,t,1,h),Color.magenta);}}
    }
}
