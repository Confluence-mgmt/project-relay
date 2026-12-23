// An image that he leaves behind when he dashes: his own light and shade in crimson, with a bright edge that lasts longest. Each point of the picture
// is drawn once for each image. In Resources, so that every build has it.
Shader "Relay/Ghost"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("His colours", 2D) = "grey" {}
        _Mark ("Number of the image", Float) = 1
        _Strength ("How much is left", Float) = 0
        _Clock ("Seconds", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Stencil
            {
                Ref [_Mark]
                Comp NotEqual
                Pass Replace
            }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "RelayLight.cginc"

            static const float Fill = .72, Edge = 1;

            sampler2D _MainTex;

            struct Point
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };

            Point vert(appdata_base v)
            {
                Point o;
                o.vertex = _Strength > .004 ? UnityObjectToClipPos(v.vertex) : Nowhere();
                o.uv = v.texcoord.xy;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float4 frag(Point i) : SV_Target
            {
                float3 normal = normalize(i.normal);
                float grey = dot(LinearToGammaSpace(tex2D(_MainTex, i.uv).rgb), 1.0 / 3) * (.55 + .45 * saturate(normal.y * .6 + .4));
                float light = saturate((grey - .10) / .55), rim = pow(1 - saturate(dot(normal, UNITY_MATRIX_V[2].xyz)), 3);
                float cover = saturate(Fill * pow(_Strength, 1.5) + rim * Edge * pow(_Strength, .8));
                return float4(Fire(min(.95, .10 + .72 * pow(light, 1.2) + .35 * rim)) * cover, cover);
            }
            ENDCG
        }
    }
}
