// One skin of light round a hero: his own shape once more, pushed out along its normals by a noise that climbs. It is drawn before him, so only what
// stands out behind him is seen. It is drawn twice: first it
// darkens the ground, then it glows. Each time the strongest of its layers counts, so it does not matter which is drawn first. In Resources, so that every build has it.
Shader "Relay/Aura"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.BlendOp)] _Op ("Min darkens, Max glows", Float) = 4
        _Strength ("Strength", Float) = 0
        _Clock ("Seconds", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One One
            BlendOp [_Op]
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "RelayLight.cginc"

            static const float Reach = .21, Darkens = 3;

            float _Op;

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
                float2 at = float2(world.x + world.z * .3, world.y);
                float hills = Hills(at * float2(9, 6) - float2(0, _Clock * 7)) * .65 + Hills(at * float2(17, 11) - float2(0, _Clock * 14)) * .35;
                world += o.normal * Reach * _Strength * o.high * (.30 + .95 * pow(hills, 1.3));
                // Flames go up.
                world.y += .05 * _Strength * hills * o.high;
                o.vertex = _Strength > .02 ? mul(UNITY_MATRIX_VP, float4(world, 1)) : Nowhere();
                return o;
            }

            float4 frag(Point i) : SV_Target
            {
                // 0 at the outer edge, where the shape turns away from the eye, and more toward him.
                float facing = dot(normalize(i.normal), UNITY_MATRIX_V[2].xyz), inside = saturate(facing * facing * 1.35);
                float cover = smoothstep(0, .30, inside) * min(.85, .35 + .45 * _Strength);
                // The ground is never brighter than this under him, so what the fire has little of goes: else its edge would be pink.
                if (_Op == Darkens) return float4((.35 * (1 - cover)).xxx, 1);
                return float4(Fire(.12 + inside * .62) * cover, 0);
            }
            ENDCG
        }
    }
}
