using System;using UnityEngine;using LogRush.Original;
namespace LogRush {
    // Source bitmap1000x680, origin(-100,0), camera zoom1 in the current flat arena.
    public sealed class BoostVisualClock {
        public double X=-100,Y,ScrollX,ScrollY,GlowAlpha;public bool Visible,Deposit;public int Steps;
        public void Reset(){X=-100;Y=ScrollX=ScrollY=GlowAlpha=0;Visible=Deposit=false;Steps=0;}
        public void Step(double x,double y,bool active,double charge,bool echo=false){double oldX=X,oldY=Y;
            for(int i=0;i<10;i++){double d=x-(X+500);if(d>=100)X+=100;else if(d<=-100)X-=100;else break;}
            for(int i=0;i<10;i++){double d=y-(Y+340);if(d>=100)Y+=100;else if(d<=-100)Y-=100;else break;}
            ScrollX=X-oldX;ScrollY=Y-oldY;Deposit=active;Visible|=active||echo;GlowAlpha=active?.8:charge>=1?charge/45:0;Steps++;
        }
    }
    public sealed partial class CharacterView {
        public readonly BoostVisualClock BoostVisual=new BoostVisualClock();
        RenderTexture boostPose,boostTrail,boostSpare,boostBlurA,boostBlurB;Material boostStep,boostBlur,boostComposite;Mesh boostQuad;
        int boostEpoch=int.MinValue,boostTick=-1;
        void EnsureBoostResources(){if(boostPose!=null)return;
            boostPose=BoostRT(24);boostTrail=BoostRT(0);boostSpare=BoostRT(0);boostBlurA=BoostRT(0);boostBlurB=BoostRT(0);
            boostStep=new Material(Resources.Load<Shader>("Character/BoostTrailStep"));boostBlur=new Material(Resources.Load<Shader>("Character/BoostGlowBlur"));boostComposite=new Material(Resources.Load<Shader>("Character/BoostComposite"));
            boostQuad=new Mesh{vertices=new[]{new Vector3(0,0),new Vector3(1000,0),new Vector3(1000,680),new Vector3(0,680)},uv=new[]{new Vector2(0,1),new Vector2(1,1),new Vector2(1,0),new Vector2(0,0)},triangles=new[]{0,1,2,0,2,3}};
        }
        static RenderTexture BoostRT(int depth){var t=new RenderTexture(1000,680,depth,RenderTextureFormat.ARGB32){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};t.Create();ClearBoostRT(t);return t;}
        static void ClearBoostRT(RenderTexture t){var old=RenderTexture.active;RenderTexture.active=t;GL.Clear(true,true,Color.clear);RenderTexture.active=old;}
        public void CaptureBoostFrame(OriginalBattle battle){
            if(boostEpoch!=battle.VisualEpoch){boostEpoch=battle.VisualEpoch;boostTick=-1;BoostVisual.Reset();if(boostPose!=null){ClearBoostRT(boostPose);ClearBoostRT(boostTrail);ClearBoostRT(boostSpare);}}
            if(boostTick==battle.Tick)return;boostTick=battle.Tick;var m=battle.Player.Motor;var b=battle.Player.Boost;var echo=battle.CancelEcho;BoostVisual.Step(m.X,m.Y,b.ModifiersThisTick,b.Charge,echo!=null);
            if(!BoostVisual.Visible&&BoostVisual.GlowAlpha==0)return;EnsureBoostResources();var previous=RenderTexture.active;
            RenderTexture.active=boostPose;GL.Clear(true,true,Color.clear);GL.PushMatrix();GL.LoadPixelMatrix(0,1000,680,0);
            if(BoostVisual.Deposit||BoostVisual.GlowAlpha>0||echo!=null)Render(echo!=null?echo.Pose.Root:Player.Root,new[]{echo!=null?echo.Facing:m.Facing,0.0,0,1,(echo!=null?echo.X:m.X)-BoostVisual.X,(echo!=null?echo.Y:m.Y)-BoostVisual.Y},new[]{1.0,1,1,battle.PlayerOpacity,0,0,0,0});GL.PopMatrix();
            if(BoostVisual.Visible){boostStep.SetTexture("_SourceTex",boostPose);boostStep.SetFloat("_Deposit",BoostVisual.Deposit?1:0);boostStep.SetFloat("_CancelDeposit",echo!=null?1:0);boostStep.SetVector("_Scroll",new Vector4((float)BoostVisual.ScrollX/1000,-(float)BoostVisual.ScrollY/680,0,0));Graphics.Blit(boostTrail,boostSpare,boostStep);var swap=boostTrail;boostTrail=boostSpare;boostSpare=swap;}
            if(BoostVisual.GlowAlpha>0){RenderTexture input=boostPose;for(int q=0;q<2;q++){boostBlur.SetVector("_Direction",new Vector4(1,0,0,0));Graphics.Blit(input,boostBlurA,boostBlur);boostBlur.SetVector("_Direction",new Vector4(0,1,0,0));Graphics.Blit(boostBlurA,boostBlurB,boostBlur);input=boostBlurB;}}
            RenderTexture.active=previous;
        }
        void DrawBoostTrail(){if(boostTrail!=null&&BoostVisual.Visible)DrawBoostTexture(boostTrail,0);}
        void DrawBoostGlow(){if(boostPose!=null&&BoostVisual.GlowAlpha>0)DrawBoostTexture(boostPose,1);}
        void DrawBoostTexture(RenderTexture texture,int pass){boostComposite.SetTexture("_MainTex",texture);boostComposite.SetTexture("_GlowTex",boostBlurB);boostComposite.SetFloat("_GlowAlpha",(float)BoostVisual.GlowAlpha);boostComposite.SetPass(pass);Graphics.DrawMeshNow(boostQuad,Matrix4x4.Translate(new Vector3((float)BoostVisual.X,(float)BoostVisual.Y,0)));}
        void DisposeBoost(){foreach(var t in new[]{boostPose,boostTrail,boostSpare,boostBlurA,boostBlurB})if(t!=null){t.Release();UnityEngine.Object.Destroy(t);}foreach(var m in new[]{boostStep,boostBlur,boostComposite})if(m!=null)UnityEngine.Object.Destroy(m);if(boostQuad!=null)UnityEngine.Object.Destroy(boostQuad);}
    }
}
