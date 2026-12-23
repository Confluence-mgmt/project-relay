// The light of his own fire on his edges. It is added to him, after he is drawn. In Resources, so that every build has it.
Shader "Relay/Rim"
{
    Properties
    {
        _Strength ("Strength", Float) = 0
        _Clock ("Seconds", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One One
            ZWrite Off
            ZTest LEqual
            Offset -1, -1

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "RelayLight.cginc"

            static const float Rim = .55;

            struct Point
            {
                float4 vertex : SV_POSITION;
                float3 normal : TEXCOORD0;
                float high : TEXCOORD1;
            };

            Point vert(appdata_base v)
            {
                Point o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.high = High(world);
                o.vertex = _Strength > .02 ? mul(UNITY_MATRIX_VP, float4(world, 1)) : Nowhere();
                return o;
            }

            float4 frag(Point i) : SV_Target
            {
                float edge = pow(1 - saturate(dot(normalize(i.normal), UNITY_MATRIX_V[2].xyz)), 2.5);
                return float4(GammaToLinearSpace(float3(1, .36, .08)) * edge * Rim * min(1, _Strength) * i.high, 0);
            }
            ENDCG
        }
    }
}
