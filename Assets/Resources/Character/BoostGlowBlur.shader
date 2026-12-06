Shader "LOG/BoostGlowBlur" {
 Properties { _MainTex("Alpha",2D)="black"{} _Direction("Direction",Vector)=(0,0,0,0) }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline"} Pass {
  Cull Off ZWrite Off ZTest Always Blend Off
  CGPROGRAM
  #pragma vertex vert_img
  #pragma fragment frag
  #include "UnityCG.cginc"
  sampler2D _MainTex;float4 _MainTex_TexelSize,_Direction;
  float4 frag(v2f_img i):SV_Target{float2 d=_Direction.xy*_MainTex_TexelSize.xy*.55;float a=tex2D(_MainTex,i.uv-d).a*.25+tex2D(_MainTex,i.uv).a*.5+tex2D(_MainTex,i.uv+d).a*.25;return float4(0,0,0,a);}
  ENDCG
 }}
}
