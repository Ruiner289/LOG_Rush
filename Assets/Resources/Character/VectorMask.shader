Shader "LOG/VectorMask" {
 Properties { _MaskRef("Reference",Int)=0 _MaskWrite("Write mask",Int)=255 }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline"} Pass {
  Cull Off ZWrite Off ZTest Always ColorMask 0 Blend Off
  Stencil { Ref [_MaskRef] WriteMask [_MaskWrite] Comp Always Pass Replace }
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  float4 vert(float4 vertex:POSITION):SV_POSITION{return UnityObjectToClipPos(vertex);}
  fixed4 frag():SV_Target{return 0;}
  ENDCG
 }}
}
