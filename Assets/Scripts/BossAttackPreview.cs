using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using LogRush.Original;
namespace LogRush {
    [Serializable] public sealed class BossPreviewFrame {public int page,x,y,width,height;public float left,top;}
    [Serializable] public sealed class BossPreviewClip {public string name;public int id,total;public string[] pages;public BossPreviewFrame[] frames;}
    [Serializable] public sealed class BossPreviewCatalog {public BossPreviewClip[] clips;}
    [Serializable] public sealed class BossPhaseVariant {public int index,phase;public BossPreviewClip clip;}
    [Serializable] public sealed class BossPhaseCatalog {public BossPhaseVariant[] variants;}
    [Serializable] public sealed class BossCastRegion {public int id,first,last;public float left,top,width,height;}
    [Serializable] public sealed class BossCastLayout {public BossCastRegion[] regions;}
    // Source PNG timeline renderer. Loading occurs before combat, never in Select.
    public sealed class BossAttackPreview : IDisposable {
        // Texture imports can replace atlas pixels while an existing view still holds old frame rectangles.
        public static int ImportRevision {get; private set;}
        public static void NotifyAssetsReimported(){unchecked{ImportRevision++;}}
        readonly Mesh canvasMesh=new Mesh{name="Continuous boss atlas canvas"};
        readonly Vector2[] canvasUV=new Vector2[4];
        Material canvasMaterial;float canvasLeft,canvasTop,canvasRight,canvasBottom;
        readonly Dictionary<string,Texture2D> cache=new Dictionary<string,Texture2D>();readonly Dictionary<int,Texture2D[]> prepared=new Dictionary<int,Texture2D[]>();readonly BossPreviewCatalog catalog;readonly BossPhaseCatalog phaseCatalog;Texture2D[] pages;BossPreviewClip clip;int startTick;bool disposed;
        public BossAttackPreview(string catalogPath="BossArena/Attacks/Catalog",bool phaseVariants=true){catalog=JsonUtility.FromJson<BossPreviewCatalog>(Resources.Load<TextAsset>(catalogPath).text);phaseCatalog=phaseVariants?JsonUtility.FromJson<BossPhaseCatalog>(Resources.Load<TextAsset>("BossArena/Attacks/PhaseCatalog").text):new BossPhaseCatalog{variants=new BossPhaseVariant[0]};var shader=Resources.Load<Shader>("BossArena/ContinuousAtlas");if(shader==null)throw new InvalidOperationException("Missing continuous boss atlas shader");canvasMaterial=new Material(shader);canvasMesh.MarkDynamic();}
        public IEnumerator Preload(bool kog,Func<bool> keepLoading){return PreloadIndices(kog?new[]{4,5,6,7}:new[]{0,1,2,3},keepLoading);}
        public IEnumerator PreloadSingle(Func<bool> keepLoading){return PreloadIndices(new[]{0},keepLoading);}
        public IEnumerator PreloadMerged(Func<bool> keepLoading){return PreloadIndices(BossMergedMoves.SourceIndices,keepLoading);}
        IEnumerator PreloadIndices(int[] indices,Func<bool> keepLoading){
            var sources=new List<BossPreviewClip>();foreach(int index in indices)sources.Add(catalog.clips[index]);foreach(var variant in phaseCatalog.variants)if(Array.IndexOf(indices,variant.index)>=0)sources.Add(variant.clip);
            var paths=new List<string>();var unique=new HashSet<string>();foreach(var source in sources)foreach(string path in source.pages)if(!cache.ContainsKey(path)&&unique.Add(path))paths.Add(path);
            // A bounded batch avoids a mandatory frame per atlas page while keeping
            // preload work out of combat. Drain a batch before cancellation so every
            // completed texture stays owned by this view and Dispose can release it.
            const int batchSize=4;
            for(int offset=0;offset<paths.Count;offset+=batchSize){
                if(disposed||!keepLoading())yield break;int count=Math.Min(batchSize,paths.Count-offset);var requests=new ResourceRequest[count];
                for(int i=0;i<count;i++)requests[i]=Resources.LoadAsync<Texture2D>(paths[offset+i]);
                for(int i=0;i<count;i++){var request=requests[i];if(!request.isDone)yield return request;var texture=request.asset as Texture2D;if(texture==null)throw new InvalidOperationException("Missing boss page "+paths[offset+i]);if(disposed){Resources.UnloadAsset(texture);}else cache[paths[offset+i]]=texture;}
                yield return null;
            }
            if(disposed||!keepLoading())yield break;
            foreach(var source in sources){var textures=new Texture2D[source.pages.Length];for(int i=0;i<textures.Length;i++)textures[i]=cache[source.pages[i]];prepared[source.id]=textures;}
        }
        public void Select(int index,int tick,int phase=1){var source=catalog.clips[index];foreach(var variant in phaseCatalog.variants)if(variant.index==index&&variant.phase==phase){source=variant.clip;break;}Texture2D[] textures;if(!prepared.TryGetValue(source.id,out textures))throw new InvalidOperationException("Boss clip is not prepared "+source.id);Reset();clip=source;pages=textures;startTick=tick;
            canvasLeft=canvasTop=float.PositiveInfinity;canvasRight=canvasBottom=float.NegativeInfinity;
            foreach(var frame in source.frames)if(frame.page>=0){canvasLeft=Math.Min(canvasLeft,frame.left-1);canvasTop=Math.Min(canvasTop,frame.top-1);canvasRight=Math.Max(canvasRight,frame.left+frame.width+1);canvasBottom=Math.Max(canvasBottom,frame.top+frame.height+1);}
            canvasMesh.vertices=new[]{new Vector3(canvasLeft,canvasTop),new Vector3(canvasRight,canvasTop),new Vector3(canvasRight,canvasBottom),new Vector3(canvasLeft,canvasBottom)};canvasMesh.triangles=new[]{0,1,2,0,2,3};canvasMesh.RecalculateBounds();
        }
        public bool Playing(int tick)=>clip!=null&&tick-startTick<clip.total;
        public string Status(int tick)=>clip!=null&&tick-startTick<clip.total?clip.name+" "+(tick-startTick+1)+" / "+clip.total:"대기 "+(tick%39+1)+" / 39";
        public bool Draw(int tick,float x,float y,float facing,float scale){
            if(clip==null||tick-startTick>=clip.total)return false;return DrawAtFrame(tick-startTick+1,x,y,facing,scale);
        }
        public bool DrawAtFrame(int frame,float x,float y,float facing,float scale){
            if(clip==null)return false;var f=clip.frames[Math.Max(0,Math.Min(clip.total-1,frame-1))];if(f.page<0)return true;
            var previous=GUI.matrix;GUI.matrix=previous*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.identity,new Vector3(facing*scale,scale,1));
            var texture=pages[f.page];
            // One fixed canvas preserves the actor's destination transform without splitting the effect into GUI rectangles.
            DrawContinuousFrame(f,texture);GUI.matrix=previous;return true;
        }
        void DrawContinuousFrame(BossPreviewFrame image,Texture2D texture){
            if(Event.current.type!=EventType.Repaint)return;
            float u0=(image.x+canvasLeft-image.left)/texture.width,u1=(image.x+canvasRight-image.left)/texture.width;
            float v0=1-(image.y+canvasTop-image.top)/texture.height,v1=1-(image.y+canvasBottom-image.top)/texture.height;
            canvasUV[0]=new Vector2(u0,v0);canvasUV[1]=new Vector2(u1,v0);canvasUV[2]=new Vector2(u1,v1);canvasUV[3]=new Vector2(u0,v1);canvasMesh.uv=canvasUV;
            canvasMaterial.SetColor("_Color",GUI.color);canvasMaterial.mainTexture=texture;canvasMaterial.SetVector("_FrameLimits",new Vector4((image.x-.5f)/texture.width,1-(image.y+image.height+.5f)/texture.height,(image.x+image.width+.5f)/texture.width,1-(image.y-.5f)/texture.height));
            GL.PushMatrix();try{GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);canvasMaterial.SetPass(0);Graphics.DrawMeshNow(canvasMesh,GUI.matrix);}finally{GL.PopMatrix();}
        }
        public void Advance(){if(clip!=null)startTick--;}
        public void Reset(){pages=null;clip=null;}
        public void Dispose(){if(disposed)return;disposed=true;Reset();foreach(var texture in cache.Values)if(texture!=null)Resources.UnloadAsset(texture);cache.Clear();prepared.Clear();UnityEngine.Object.Destroy(canvasMesh);if(canvasMaterial!=null)UnityEngine.Object.Destroy(canvasMaterial);}
    }
}


