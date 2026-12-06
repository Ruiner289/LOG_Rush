Shader "LOG/BoostComposite" {
 Properties { _MainTex("Image",2D)="black"{} _GlowTex("Blurred alpha",2D)="black"{} _GlowAlpha("Glow alpha",Float)=0 }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline"}
  CGINCLUDE
  #include "UnityCG.cginc"
  struct input{float4 vertex:POSITION;float2 uv:TEXCOORD0;};struct output{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
  output vert(input i){output o;o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.uv;return o;}
  sampler2D _MainTex,_GlowTex;float _GlowAlpha;
  float4 trail(output i):SV_Target{float4 c=tex2D(_MainTex,i.uv);return float4(c.rgb*c.a,c.a);}
  float4 glow(output i):SV_Target{float4 c=tex2D(_MainTex,i.uv);float a=saturate(tex2D(_GlowTex,i.uv).a*10)*_GlowAlpha;return float4(float3(170.0/255,51.0/255,51.0/255)*a,a);}
  ENDCG
  Pass { Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha, One OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment trail
   ENDCG
  }
  Pass { Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha, One OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment glow
   ENDCG
  }
 }
}
