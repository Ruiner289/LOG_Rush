Shader "Hidden/LOGRush/ContinuousBossAtlas" {
    Properties { _MainTex ("Atlas", 2D) = "white" {} }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _FrameLimits;
            fixed4 _Color;
            struct Input { float4 vertex:POSITION;float2 uv:TEXCOORD0; };
            struct Output { float4 vertex:SV_POSITION;float2 uv:TEXCOORD0; };
            Output vert(Input v) { Output o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o; }
            fixed4 frag(Output i):SV_Target {
                // The mesh uses a fixed clip canvas. Discard UVs outside this packed frame's transparent gutter.
                clip(i.uv.x-_FrameLimits.x);clip(i.uv.y-_FrameLimits.y);
                clip(_FrameLimits.z-i.uv.x);clip(_FrameLimits.w-i.uv.y);
                return tex2D(_MainTex,i.uv)*_Color;
            }
            ENDCG
        }
    }
}
