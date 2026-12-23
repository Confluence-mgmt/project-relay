// The pictures of Heroes/Jinwoo/Effects.png. Their colour is multiplied by their cover already, so one blend gives both the hot core and the dark edge.
// A fade multiplies both: with the cover alone it would get brighter as it goes. In Resources, so that every build has it.
Shader "Relay/Fire"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Pictures", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            struct Corner
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct Point
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed fade : TEXCOORD1;
            };

            Point vert(Corner v)
            {
                Point o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.fade = v.color.a;
                return o;
            }

            fixed4 frag(Point i) : SV_Target
            {
                return tex2D(_MainTex, i.uv) * i.fade;
            }
            ENDCG
        }
    }
}
