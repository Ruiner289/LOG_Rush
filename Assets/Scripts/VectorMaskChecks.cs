using System;using System.Collections.Generic;using System.Linq;using System.IO;using UnityEngine;using LogRush.Character;
namespace LogRush {
[Serializable]public sealed class VectorMaskReport {public bool passed;public int assertions;public string[] checks;public string scope;}
public sealed partial class CharacterView {
    public VectorMaskReport VerifyMasks(){int n=0;var names=new List<string>();Action<bool,string> check=(ok,name)=>{n++;if(!ok)throw new InvalidOperationException("Mask: "+name);names.Add(name);};
        check(maskMaterial.shader.isSupported,"stencil mask shader supported");
        var data=new TimelineData{root=7824,definitions=Player.Definitions.Values.ToArray()};var source=new CharacterPlayer(data,7824);
        for(int f=1;f<=150;f++){source.Root.Go(f);var mask=source.Root.Children.Values.FirstOrDefault(v=>v.ClipDepth>v.Depth);check(f>=91&&f<=140?mask!=null&&mask.Id==7818&&mask.Depth==3&&mask.ClipDepth==6:mask==null,"source magic3 mask range at frame"+f);}
        var model=new CharacterPlayer(new TimelineData{root=-900,definitions=new[]{new Definition{id=-900,kind="sprite",total=5,frames=new[]{
            new TimelineFrame{ops=new[]{new Placement{depth=1,id=7818,flags=66,clip=4}}},new TimelineFrame{ops=new[]{new Placement{depth=1,flags=1,matrix=new[]{1.0,0,0,1,10,0}}}},new TimelineFrame{ops=new[]{new Placement{depth=1,id=7817,flags=3}}},new TimelineFrame{ops=new[]{new Placement{depth=1,remove=true}}},new TimelineFrame{ops=new[]{new Placement{depth=1,id=7818,flags=2}}}}}}});
        check(model.Root.Children[1].ClipDepth==4,"placement sets clipDepth");model.Root.Go(2);check(model.Root.Children[1].ClipDepth==4,"move retains clipDepth");model.Root.Go(3);check(model.Root.Children[1].ClipDepth==4,"move with replacement retains clipDepth");model.Root.Go(5);check(model.Root.Children[1].ClipDepth==-1,"fresh placement after removal clears clipDepth");model.Root.Go(1);check(model.Root.Children[1].ClipDepth==4,"backward seek restores clipDepth");
        Mesh rect=ProbeMesh(new[]{100f,100,200,100,200,200,100,200},new[]{0,1,2,0,2,3},new Color32(204,204,204,255));
        Mesh blue=ProbeMesh(new[]{50f,50,250,50,250,250,50,250},new[]{0,1,2,0,2,3},new Color32(0,0,255,255));
        Mesh triangle=ProbeMesh(new[]{100f,100,200,100,100,200},new[]{0,1,2},new Color32(204,204,204,255));meshes[-901]=rect;meshes[-902]=blue;meshes[-903]=triangle;
        try{
            var root=ProbeRoot();root.Children[1]=new DisplayItem{Id=-901,Depth=1,ClipDepth=2};var pixels=DrawProbe(root);check(pixels.All(c=>c.a==0),"mask-only geometry writes no color or alpha");
            root.Children[2]=new DisplayItem{Id=-902,Depth=2};pixels=DrawProbe(root);check(ProbePixel(pixels,150,150).b>240&&ProbePixel(pixels,150,150).a>240,"covered content remains visible");check(ProbePixel(pixels,75,150).a==0&&ProbePixel(pixels,225,150).a==0,"content outside mask is clipped on both sides");
            root.Children[3]=new DisplayItem{Id=-902,Depth=3,Matrix=new[]{1.0,0,0,1,300,0}};pixels=DrawProbe(root);check(ProbePixel(pixels,450,150).b>240,"content after clipDepth is unmasked");
            root.Children[1].Id=-903;pixels=DrawProbe(root);check(ProbePixel(pixels,120,120).b>240&&ProbePixel(pixels,180,180).a==0,"triangle mask uses geometry rather than bounding rectangle");
            root=ProbeRoot();root.Children[1]=new DisplayItem{Id=-901,Depth=1,ClipDepth=4};root.Children[2]=new DisplayItem{Id=-901,Depth=2,ClipDepth=3,Matrix=new[]{1.0,0,0,1,40,0}};root.Children[3]=new DisplayItem{Id=-902,Depth=3};pixels=DrawProbe(root);check(ProbePixel(pixels,170,150).b>240&&ProbePixel(pixels,120,150).a==0&&ProbePixel(pixels,220,150).a==0,"nested masks intersect their coverage");
            root=ProbeRoot();root.Children[1]=new DisplayItem{Id=-901,Depth=1,ClipDepth=2};root.Children[2]=new DisplayItem{Id=-902,Depth=2};root.Children[3]=new DisplayItem{Id=-901,Depth=3,ClipDepth=4,Matrix=new[]{1.0,0,0,1,300,0}};root.Children[4]=new DisplayItem{Id=-902,Depth=4,Matrix=new[]{1.0,0,0,1,300,0}};pixels=DrawProbe(root);check(ProbePixel(pixels,450,150).b>240&&ProbePixel(pixels,375,150).a==0,"sequential masks reuse cleared stencil bits");
            root=ProbeRoot();pixels=DrawProbe(root);check(pixels.All(c=>c.a==0),"next render clears color and stencil state");
            source.Root.Go(110);var actual=source.Root.Children[3];root.Children[3]=actual;pixels=DrawProbe(root);check(pixels.All(c=>c.a==0),"actual magic3 gray shape7818 is not presented as a visible shape");
        }finally{meshes.Remove(-901);meshes.Remove(-902);meshes.Remove(-903);UnityEngine.Object.Destroy(rect);UnityEngine.Object.Destroy(blue);UnityEngine.Object.Destroy(triangle);}
        return new VectorMaskReport{passed=true,assertions=n,checks=names.ToArray(),scope="clipDepth lifecycle and magic3 frames1..150; actual GPU stencil tests for colorless masks, geometric clipping, nested intersection, expiration, reuse and next-frame cleanup. Binary vector fill masks up to8 simultaneous levels; not full Flash filters or bitmap-alpha masks."};
    }
    static Mesh ProbeMesh(float[] vertices,int[] triangles,Color32 color){var mesh=new Mesh();var v=new Vector3[vertices.Length/2];for(int i=0;i<v.Length;i++)v[i]=new Vector3(vertices[2*i],vertices[2*i+1]);mesh.vertices=v;mesh.colors32=Enumerable.Repeat(color,v.Length).ToArray();mesh.triangles=triangles;mesh.RecalculateBounds();return mesh;}
    static Clip ProbeRoot()=>new CharacterPlayer(new TimelineData{root=-910,definitions=new[]{new Definition{id=-910,kind="sprite",total=1,frames=new[]{new TimelineFrame{ops=new Placement[0]}}}}}).Root;
    Color32[] DrawProbe(Clip root){var previous=RenderTexture.active;RenderTexture.active=target;GL.Clear(true,true,Color.clear);GL.PushMatrix();GL.LoadPixelMatrix(0,800,480,0);Render(root,new[]{1.0,0,0,1,0,0},new[]{1.0,1,1,1,0,0,0,0});GL.PopMatrix();Graphics.Blit(target,presentation,resolveMaterial);RenderTexture.active=previous;return ReadPixels();}
    static Color32 ProbePixel(Color32[] data,int x,int y)=>data[(959-y*2)*1600+x*2];
}
[DefaultExecutionOrder(10001)]public sealed class VectorMaskCheckRunner:MonoBehaviour {
    bool finished;string path;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){var args=Environment.GetCommandLineArgs();if(!args.Contains("--mask-check"))return;Application.runInBackground=true;var runner=new GameObject("Vector mask GPU verification").AddComponent<VectorMaskCheckRunner>();int i=Array.IndexOf(args,"--report");runner.path=i>=0?args[i+1]:Path.Combine(Application.persistentDataPath,"mask-verification.json");}
    void OnGUI(){if(finished||Event.current.type!=EventType.Repaint||Time.frameCount<8)return;finished=true;try{using(var view=new CharacterView()){var result=view.VerifyMasks();File.WriteAllText(path,JsonUtility.ToJson(result,true));Application.Quit(result.passed?0:1);}}catch(Exception e){File.WriteAllText(path,e.ToString());Application.Quit(1);}}
}
}

