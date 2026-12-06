Shader "LOG/BoostTrailStep" {
 Properties { _MainTex("Old straight bitmap",2D)="black"{} _SourceTex("Premultiplied pose",2D)="black"{} _Deposit("Deposit",Float)=0 _CancelDeposit("Post-decay echo",Float)=0 _Scroll("Scroll",Vector)=(0,0,0,0) }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline"} Pass {
  Cull Off ZWrite Off ZTest Always Blend Off
  CGPROGRAM
  #pragma vertex vert_img
  #pragma fragment frag
  #include "UnityCG.cginc"
  sampler2D _MainTex,_SourceTex;float4 _Scroll;float _Deposit,_CancelDeposit;
  float4 frag(v2f_img i):SV_Target{
   float2 uv=i.uv+_Scroll.xy;float4 old=tex2D(_MainTex,uv);if(any(uv<0)||any(uv>1))old=0;
   float4 pose=tex2D(_SourceTex,i.uv);float sa=pose.a*.9*_Deposit;
   float3 source=pose.a>.00001?saturate(pose.rgb/pose.a*float3(1.5,1,1)):0;
   float alpha=sa+old.a*(1-sa);float3 premul=source*sa+old.rgb*old.a*(1-sa);
   float3 rgb=alpha>.00001?saturate(premul/alpha*float3(1.5,1,1)):0;
   float faded=floor(alpha*.9*255+.0001)/255;
   // player_afterimg runs after the ordinary bitmap decay and draws without a color transform.
   float echoAlpha=pose.a*_CancelDeposit;float outAlpha=echoAlpha+faded*(1-echoAlpha);
   float3 outPremul=pose.rgb*_CancelDeposit+rgb*faded*(1-echoAlpha);
   return float4(outAlpha>.00001?saturate(outPremul/outAlpha):0,outAlpha);
  }
  ENDCG
 }}
}

