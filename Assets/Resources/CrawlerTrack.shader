Shader "Crawler/Track"
{
    Properties {
        _Color ("Track color", Color) = (1,1,1,1)
        _Dash ("Dash interval", Float) = 0
    }
    SubShader {
        Tags { "Queue"="Geometry+10" }
        Pass {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Fragment { float4 pos : SV_POSITION; float u : TEXCOORD0; };
            Fragment vert(appdata_base v) {
                Fragment o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.u = v.texcoord.x;
                return o;
            }
            fixed4 _Color;
            float _Dash;
            fixed4 frag(Fragment i) : SV_Target {
                if (_Dash > 0) clip(0.62 - frac(i.u / _Dash));
                return _Color;
            }
            ENDCG
        }
    }
}
