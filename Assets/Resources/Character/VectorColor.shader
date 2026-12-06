Shader "LOG/PortVectorColor" {
 Properties { _Multiply("Multiply",Vector)=(1,1,1,1) _Add("Add",Vector)=(0,0,0,0) _GradientAtlas("Gradient atlas",2D)="white" {} _StencilRef("Stencil reference",Int)=0 _StencilReadMask("Stencil read mask",Int)=0 }
 SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"} Pass {
  Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
  Stencil { Ref [_StencilRef] ReadMask [_StencilReadMask] Comp Equal Pass Keep }
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  struct input {float4 vertex:POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float4 paint:TEXCOORD1;};
  struct output {float4 vertex:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float4 paint:TEXCOORD1;};
  float4 _Multiply,_Add;sampler2D _GradientAtlas;
  output vert(input i){output o;o.vertex=UnityObjectToClipPos(i.vertex);o.color=i.color;o.uv=i.uv;o.paint=i.paint;return o;}
  fixed4 frag(output i):SV_Target{fixed4 c=i.color;if(i.paint.y>0.5){float t=i.paint.y>1.5?saturate(length(i.uv)):saturate(i.uv.x*.5+.5);c*=tex2D(_GradientAtlas,float2(t,(i.paint.x+.5)/1367.0));}return saturate(c*_Multiply+_Add);}
  ENDCG
 }}
}
