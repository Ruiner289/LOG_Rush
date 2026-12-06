using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using LogRush.Original;
namespace LogRush {
public sealed partial class CharacterView {
    public BoostVisualReport VerifyCancelVisuals(OriginalBattle w){int n=0;var names=new List<string>();Action<bool,string> check=(ok,name)=>{n++;if(!ok)throw new InvalidOperationException("Cancel visuals: "+name);names.Add(name);};EnsureBoostResources();
        var source=new Texture2D(1,1,TextureFormat.RGBA32,false);source.SetPixel(0,0,new Color(.2f,.4f,.6f,1));source.Apply();ClearBoostRT(boostTrail);boostStep.SetTexture("_SourceTex",source);boostStep.SetVector("_Scroll",Vector4.zero);boostStep.SetFloat("_Deposit",0);boostStep.SetFloat("_CancelDeposit",1);
        Graphics.Blit(boostTrail,boostSpare,boostStep);var color=ReadBoost(boostSpare)[340*1000+500];check(Math.Abs(color.r-51)<=1&&Math.Abs(color.g-102)<=1&&Math.Abs(color.b-153)<=1&&color.a==255,"one-shot cancellation draws untinted pose after ordinary bitmap decay");
        boostStep.SetFloat("_CancelDeposit",0);Graphics.Blit(boostSpare,boostTrail,boostStep);color=ReadBoost(boostTrail)[340*1000+500];check(Math.Abs(color.r-77)<=2&&Math.Abs(color.a-229)<=2,"following tick starts the usual red tint and alpha decay");UnityEngine.Object.Destroy(source);
        foreach(string target in new[]{"S","W","Q"}){
            w.Reset();w.ClearEnemies();w.EnemyPassive=true;w.Player.Cancels.ClearTraining();w.Player.Cancels.AttackTrained=true;w.Player.ThrustLevel=w.Player.UpperLevel=w.Player.SpinLevel=1;w.Player.Bow.Type=0;w.SpawnGroup(new[]{245.0});w.Enemy.AI=-10000;w.Enemy.HP=w.Enemy.MaxHP=2000;
            bool hit=false;for(int i=0;i<80;i++){w.Step(0,false,false,i==0);CaptureBoostFrame(w);if(w.Events.Any(e=>e.Kind=="enemy-hit")){hit=true;break;}}check(hit,"native A hit prepares "+target+" visual fixture");
            w.Step(0,false,false,false,false,false,target=="S",false,target=="W",target=="Q");CaptureBoostFrame(w);var pixels=ReadBoost(boostTrail);check(w.CancelEcho!=null&&BoostVisual.Visible&&!BoostVisual.Deposit&&BoostVisual.GlowAlpha==0&&pixels.Count(c=>c.a>20)>50,"native "+target+" cancellation deposits old pose without requiring rage");
            int steps=BoostVisual.Steps;CaptureBoostFrame(w);check(BoostVisual.Steps==steps&&ReadBoost(boostTrail).SequenceEqual(pixels),"same-tick redraw cannot duplicate "+target+" echo");
            double before=pixels.Sum(c=>(double)c.a);w.Step(0,false,false,false);CaptureBoostFrame(w);double after=ReadBoost(boostTrail).Sum(c=>(double)c.a);check(w.CancelEcho==null&&after<before*.98&&after>before*.8,"next tick fades "+target+" echo without another deposit");
        }
        w.PlayerDisplay.SetState(240);w.PlayerDisplay.Root.Named("player_magic3").Go(110);var frozen=w.PlayerDisplay.Snapshot();w.PlayerDisplay.Root.Named("player_magic3").Go(141);check(frozen.Root.Named("player_magic3").Children[3].ClipDepth==6,"frozen pose preserves original clipDepth masks independently of live seeking");
        w.Reset();CaptureBoostFrame(w);check(!BoostVisual.Visible&&ReadBoost(boostTrail).All(c=>c.a==0),"reset removes one-shot cancellation image");
        return new BoostVisualReport{passed=true,assertions=n,checks=names.ToArray(),scope="GPU post-decay untinted one-shot draw, native A→S/W/Q old-pose deposits, same-tick deduplication, next-tick decay, reset and mask-preserving frozen pose. Full Flash callback scheduling and temporary GlowFilter pixel parity remain unverified."};
    }
}
[DefaultExecutionOrder(10003)]public sealed class CancelVisualCheckRunner:MonoBehaviour {
    bool finished;string path;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){var args=Environment.GetCommandLineArgs();if(!args.Contains("--chain-visual-check"))return;Application.runInBackground=true;var runner=new GameObject("Cancellation echo GPU verification").AddComponent<CancelVisualCheckRunner>();int i=Array.IndexOf(args,"--report");runner.path=i>=0?args[i+1]:Path.Combine(Application.persistentDataPath,"chain-visual-verification.json");}
    void OnGUI(){if(finished||Event.current.type!=EventType.Repaint||Time.frameCount<8)return;finished=true;try{var result=FindAnyObjectByType<OriginalLab>().VerifyCancelVisualRendering();File.WriteAllText(path,JsonUtility.ToJson(result,true));Application.Quit(result.passed?0:1);}catch(Exception e){File.WriteAllText(path,e.ToString());Application.Quit(1);}}
}
}
