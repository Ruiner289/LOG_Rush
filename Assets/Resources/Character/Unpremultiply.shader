Shader "Hidden/LOG/Unpremultiply" {
 Properties { _MainTex("Premultiplied vector target",2D)="black" {} }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline"} Pass {
  Cull Off ZWrite Off ZTest Always Blend Off
  CGPROGRAM
  #pragma vertex vert_img
  #pragma fragment frag
  #include "UnityCG.cginc"
  sampler2D _MainTex;
  float4 frag(v2f_img i):SV_Target {float4 c=tex2D(_MainTex,i.uv);return float4(c.a>0.00001?saturate(c.rgb/c.a):float3(0,0,0),c.a);}
  ENDCG
 }}
}
