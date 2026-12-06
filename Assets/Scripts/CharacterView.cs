using System;
using System.Collections.Generic;
using UnityEngine;
using LogRush.Character;

namespace LogRush {
    public sealed partial class CharacterView : IDisposable {
        public readonly CharacterPlayer Player;public readonly Original.OriginalHud Hud;readonly Dictionary<int,Mesh> meshes=new Dictionary<int,Mesh>();
        readonly Dictionary<int,SortedDictionary<int,Mesh>> morphs=new Dictionary<int,SortedDictionary<int,Mesh>>();
        readonly Material material,resolveMaterial,maskMaterial;readonly RenderTexture target,presentation;
        public double CameraX,CameraY;public float BossHudOffsetY;readonly Original.OriginalEnemyHud bossHud;
        public int DrawCalls,MissingShapes,GradientShapes;public string ActiveFrames;
        public CharacterView(CharacterPlayer player=null,Shader shaderOverride=null){
            var timelines=JsonUtility.FromJson<TimelineData>(Resources.Load<TextAsset>("Character/Timeline").text);
            Player=player??new CharacterPlayer(timelines);
            Hud=new Original.OriginalHud(timelines);bossHud=new Original.OriginalEnemyHud(timelines);
            var geometry=JsonUtility.FromJson<GeometryData>(Resources.Load<TextAsset>("Character/Meshes").text);
            foreach(var data in geometry.meshes){var mesh=new Mesh{name="Port shape "+data.id};var v=new Vector3[data.vertices.Length/2];var c=new Color32[v.Length];
                for(int i=0;i<v.Length;i++){v[i]=new Vector3(data.vertices[2*i],data.vertices[2*i+1],0);c[i]=new Color32((byte)data.colors[i*4],(byte)data.colors[i*4+1],(byte)data.colors[i*4+2],(byte)data.colors[i*4+3]);}
                mesh.vertices=v;mesh.colors32=c;mesh.triangles=data.indices;
                if(data.uv!=null&&data.uv.Length==v.Length*2){var uv=new Vector2[v.Length];var paint=new List<Vector4>(v.Length);for(int i=0;i<v.Length;i++){uv[i]=new Vector2(data.uv[2*i],data.uv[2*i+1]);paint.Add(new Vector4(data.paint[i*4],data.paint[i*4+1],data.paint[i*4+2],data.paint[i*4+3]));}mesh.uv=uv;mesh.SetUVs(1,paint);}
                mesh.RecalculateBounds();if(data.ratio>=0){SortedDictionary<int,Mesh> variants;if(!morphs.TryGetValue(data.id,out variants)){variants=new SortedDictionary<int,Mesh>();morphs[data.id]=variants;}variants[data.ratio]=mesh;}else meshes[data.id]=mesh;
            }
            material=new Material(shaderOverride??Resources.Load<Shader>("Character/VectorColor"));
            material.SetTexture("_GradientAtlas",Resources.Load<Texture2D>("Character/Gradient"));
            maskMaterial=new Material(Resources.Load<Shader>("Character/VectorMask"));target=new RenderTexture(1600,960,24,RenderTextureFormat.ARGB32){antiAliasing=4,filterMode=FilterMode.Bilinear};target.Create();
            presentation=new RenderTexture(1600,960,0,RenderTextureFormat.ARGB32){filterMode=FilterMode.Bilinear};presentation.Create();resolveMaterial=new Material(Resources.Load<Shader>("Character/Unpremultiply"));
        }
        public void Draw(Rect rect,double x,double y,double facing,double zoom=1){
            if(Event.current.type==EventType.Repaint){var previous=RenderTexture.active;RenderTexture.active=target;GL.Clear(true,true,Color.clear);GL.PushMatrix();GL.LoadPixelMatrix(0,800,480,0);
                DrawCalls=MissingShapes=GradientShapes=0;Render(Player.Root,new[]{facing*zoom,0.0,0,zoom,x,y},new[]{1.0,1,1,1,0,0,0,0});RenderHud();GL.PopMatrix();Graphics.Blit(target,presentation,resolveMaterial);RenderTexture.active=previous;
            }
            GUI.DrawTexture(rect,presentation,ScaleMode.StretchToFill,true);
            var state=Player.Root.Children.ContainsKey(1)?Player.Root.Children[1].Child:null;ActiveFrames=state==null?"":state.Definition.id+" : "+state.Frame+" / "+state.Definition.total;
        }
        public void DrawBattle(Rect rect,Original.OriginalBattle battle,Original.OriginalRun run=null){
            Hud.SetMoney(run!=null);Hud.SetBow(battle.Player.Bow.Type>0);
            if(Event.current.type==EventType.Repaint){CaptureBoostFrame(battle);var previous=RenderTexture.active;RenderTexture.active=target;GL.Clear(true,true,Color.clear);GL.PushMatrix();GL.LoadPixelMatrix((float)CameraX,(float)CameraX+800,(float)CameraY+480,(float)CameraY);DrawCalls=MissingShapes=0;
                foreach(var actor in battle.Enemies)if(!actor.Model.Dead&&(battle.BossTarget==null||!ReferenceEquals(actor,battle.BossTarget.Actor))){var enemy=actor.Model;Render(actor.Display.Root,new[]{enemy.Facing,0.0,0,1,enemy.X,enemy.Y},new[]{1.0,1,1,1,0,0,0,0});}
                if(run!=null){if(run.MerchantVisible)Render(run.Merchant.Root,new[]{1.0,0,0,1,run.MerchantX,run.MerchantY},new[]{1.0,1,1,1,0,0,0,0});foreach(var drop in run.Drops)Render(drop.Display.Root,new[]{1.0,0,0,1,drop.X,drop.Y},new[]{1.0,1,1,1,0,0,0,0});}
                var m=battle.Player.Motor;double alpha=battle.PlayerOpacity;
                foreach(var e in battle.Effects)if(e.BehindPlayer)Render(e.Display.Root,EffectMatrix(e.X,e.Y,e.Scale,e.Rotation,e.Facing*e.StretchX,e.StretchY),new[]{1.0,1,1,1,0,0,0,0});
                DrawBoostTrail();DrawBoostGlow();Render(Player.Root,new[]{m.Facing,0.0,0,1,m.X,m.Y},new[]{1.0,1,1,alpha,0,0,0,0});
                foreach(var shot in battle.MagicShots)Render(shot.Display.Root,EffectMatrix(shot.Model.X,shot.Model.Y,shot.Model.Scale,0,1),new[]{1.0,1,1,1,0,0,0,0});
                foreach(var a in battle.Arrows)if(a.Model.Visible)Render(a.Display.Root,EffectMatrix(a.Model.X,a.Model.Y,a.Model.Scale,a.Model.Rotation,1),new[]{1.0,1,1,1,0,0,0,0});
                foreach(var p in battle.Particles)Render(p.Display.Root,EffectMatrix(p.X,p.Y,p.DrawScale,p.Rotation,1),new[]{1.0,1,1,1,0,0,0,0});
                foreach(var e in battle.Effects)if(!e.BehindPlayer)Render(e.Display.Root,EffectMatrix(e.X,e.Y,e.Scale,e.Rotation,e.Facing*e.StretchX,e.StretchY),new[]{1.0,1,1,1,0,0,0,0});
                GL.PushMatrix();GL.LoadPixelMatrix(0,800,480,0);RenderHud();if(battle.BossTarget!=null){bossHud.Set(battle.BossTarget.ShownHP,battle.BossTarget.ShownGuard);Render(bossHud.Display.Root,new[]{1.0,0,0,1,400,200+BossHudOffsetY},new[]{1.0,1,1,1,0,0,0,0});}GL.PopMatrix();
                GL.PopMatrix();Graphics.Blit(target,presentation,resolveMaterial);RenderTexture.active=previous;
            }GUI.DrawTexture(rect,presentation,ScaleMode.StretchToFill,true);DrawArrowCount(rect,battle.Player.Bow);
            var active=Player.Root.Children.ContainsKey(1)?Player.Root.Children[1].Child:null;ActiveFrames=active==null?"":active.Definition.id+" : "+active.Frame+" / "+active.Definition.total;
        }
        static double[] EffectMatrix(double x,double y,double scale,double rotation,double facing,double stretchY=1){double radians=rotation*Math.PI/180,c=Math.Cos(radians)*scale,s=Math.Sin(radians)*scale;return new[]{c*facing,s*facing,-s*stretchY,c*stretchY,x,y};}
        GUIStyle arrowCountStyle;
        void DrawArrowCount(Rect rect,Original.OriginalBow bow){
            if(bow.Type<=0)return;
            if(arrowCountStyle==null)arrowCountStyle=new GUIStyle(GUI.skin.label){font=Resources.Load<Font>("Fonts/LOG_Dotum"),fontSize=13,alignment=TextAnchor.MiddleLeft};
            string count=bow.InfiniteArrows?"무한":bow.Arrows+" / "+bow.MaxArrows;
            var area=new Rect(rect.x+314f*rect.width/800,rect.y+12.5f*rect.height/480,75*rect.width/800,20*rect.height/480);
            arrowCountStyle.normal.textColor=Color.black;
            foreach(var shift in new[]{Vector2.left,Vector2.right,Vector2.up,Vector2.down})GUI.Label(new Rect(area.x+shift.x,area.y+shift.y,area.width,area.height),count,arrowCountStyle);
            arrowCountStyle.normal.textColor=Color.white;GUI.Label(area,count,arrowCountStyle);
        }
        void RenderHud()=>Render(Hud.Display.Root,new[]{1.0,0,0,1,Original.OriginalHud.X,Original.OriginalHud.Y},new[]{1.0,1,1,1,0,0,0,0});
        sealed class ActiveMask {public DisplayItem Item;public double[] Matrix;public int Bit;}
        void Render(Clip clip,double[] parent,double[] color,int stencil=0){if(!clip.Visible)return;
            var masks=new List<ActiveMask>();int active=stencil;
            foreach(var item in clip.Children.Values){
                for(int i=masks.Count-1;i>=0;i--)if(item.Depth>masks[i].Item.ClipDepth){var old=masks[i];DrawMask(old.Item,old.Matrix,old.Bit,false);active&=~old.Bit;masks.RemoveAt(i);}
                var transform=CharacterPlayer.Multiply(parent,item.Matrix);
                if(item.ClipDepth>item.Depth){int bit=1;while((active&bit)!=0)bit<<=1;if(bit>128)throw new InvalidOperationException("Vector mask nesting exceeds8 stencil bits");DrawMask(item,transform,bit,true);masks.Add(new ActiveMask{Item=item,Matrix=transform,Bit=bit});active|=bit;continue;}
                var tint=CharacterPlayer.ColorMultiply(color,item.Color);if(tint[3]<=0)continue;
                if(item.Child!=null){Render(item.Child,transform,tint,active);continue;}
                material.SetInt("_StencilRef",active);material.SetInt("_StencilReadMask",active);
                material.SetVector("_Multiply",new Vector4((float)tint[0],(float)tint[1],(float)tint[2],(float)tint[3]));material.SetVector("_Add",new Vector4((float)tint[4],(float)tint[5],(float)tint[6],(float)tint[7]));DrawMesh(item,transform,material);
            }
            for(int i=masks.Count-1;i>=0;i--)DrawMask(masks[i].Item,masks[i].Matrix,masks[i].Bit,false);
        }
        void DrawMask(DisplayItem item,double[] matrix,int bit,bool write){
            if(item.Child!=null){foreach(var child in item.Child.Children.Values)DrawMask(child,CharacterPlayer.Multiply(matrix,child.Matrix),bit,write);return;}
            maskMaterial.SetInt("_MaskRef",write?bit:0);maskMaterial.SetInt("_MaskWrite",bit);DrawMesh(item,matrix,maskMaterial);
        }
        void DrawMesh(DisplayItem item,double[] transform,Material paint){
            Mesh mesh;SortedDictionary<int,Mesh> samples;if(morphs.TryGetValue(item.Id,out samples)){long best=long.MaxValue;mesh=null;foreach(var pair in samples){long delta=Math.Abs((long)pair.Key-Math.Max(0,item.Ratio));if(delta<best){best=delta;mesh=pair.Value;}}}else if(!meshes.TryGetValue(item.Id,out mesh)){MissingShapes++;return;}
            paint.SetPass(0);var m=Matrix4x4.identity;m.m00=(float)transform[0];m.m10=(float)transform[1];m.m01=(float)transform[2];m.m11=(float)transform[3];m.m03=(float)transform[4];m.m13=(float)transform[5];Graphics.DrawMeshNow(mesh,m);DrawCalls++;
        }
        public Color32[] RenderMagicColorProbe(double opacity){var data=new TimelineData{root=526,definitions=new List<Definition>(Player.Definitions.Values).ToArray()};var sprite=new CharacterPlayer(data,526);var previous=RenderTexture.active;RenderTexture.active=target;GL.Clear(true,true,Color.clear);GL.PushMatrix();GL.LoadPixelMatrix(0,800,480,0);Render(sprite.Root,EffectMatrix(400,240,4,0,1),new[]{1.0,1,1,opacity,0,0,0,0});GL.PopMatrix();Graphics.Blit(target,presentation,resolveMaterial);RenderTexture.active=previous;return ReadPixels();}
        public Color32[] ReadPixels(){var previous=RenderTexture.active;RenderTexture.active=presentation;var texture=new Texture2D(presentation.width,presentation.height,TextureFormat.RGBA32,false);texture.ReadPixels(new Rect(0,0,presentation.width,presentation.height),0,0);texture.Apply();var pixels=texture.GetPixels32();UnityEngine.Object.Destroy(texture);RenderTexture.active=previous;return pixels;}
        public void Dispose(){DisposeBoost();foreach(var variants in morphs.Values)foreach(var m in variants.Values)UnityEngine.Object.Destroy(m);foreach(var m in meshes.Values)UnityEngine.Object.Destroy(m);UnityEngine.Object.Destroy(material);target.Release();presentation.Release();UnityEngine.Object.Destroy(presentation);UnityEngine.Object.Destroy(resolveMaterial);UnityEngine.Object.Destroy(maskMaterial);UnityEngine.Object.Destroy(target);}
    }
}



