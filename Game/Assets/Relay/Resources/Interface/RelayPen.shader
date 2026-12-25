// The interface in one draw: pieces of the atlas, plain shapes and letters. What a corner carries is written in PartPen.Corner.
// All colours are worked out as they are painted (sRGB), and turned into what the target wants at the very end.
Shader "Relay/Pen"
{
    Properties
    {
        [NoScaleOffset] _Atlas ("Atlas", 2D) = "black" {}
        [NoScaleOffset] _Text ("Letters", 2D) = "black" {}
        [NoScaleOffset] _Strong ("Strong letters", 2D) = "black" {}
        [NoScaleOffset] _Show ("Large letters", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _Atlas, _Text, _Strong, _Show;

            struct corner
            {
                float4 at : POSITION;
                fixed4 ink : COLOR;
                float4 from : TEXCOORD0;
                float4 shape : TEXCOORD1;
                float4 how : TEXCOORD2;
            };

            struct point_
            {
                float4 at : SV_POSITION;
                float4 ink : COLOR;
                float4 from : TEXCOORD0;
                float4 shape : TEXCOORD1;
                float4 how : TEXCOORD2;
            };

            point_ vert(corner c)
            {
                point_ p;
                p.at = UnityObjectToClipPos(c.at);
                p.ink = c.ink;
                p.from = c.from;
                p.shape = c.shape;
                p.how = c.how;
                return p;
            }

            // How far outside of the shape, in pixels. Corners: above 0 round, below 0 cut off.
            float outside(float2 at, float2 half_, float corner)
            {
                float2 q = abs(at) - half_;
                if (corner < 0) return max(max(q.x, q.y), (q.x + q.y - corner) * 0.7071);
                q += corner;
                return length(max(q, 0)) + min(max(q.x, q.y), 0) - corner;
            }

            // Of a full turn, from the top and clockwise. The window counts downwards.
            float turn(float2 at) { return frac(atan2(at.x, -at.y) / 6.2831853); }

            float letter(int which, float2 uv, float4 box)
            {
                if (uv.x < box.x || uv.y < box.y || uv.x > box.z || uv.y > box.w) return 0;
                if (which == 2) return tex2Dlod(_Text, float4(uv, 0, 0)).a;
                if (which == 3) return tex2Dlod(_Strong, float4(uv, 0, 0)).a;
                return tex2Dlod(_Show, float4(uv, 0, 0)).a;
            }

            float4 frag(point_ p) : SV_Target
            {
                int kind = (int)(p.from.z + 0.5);
                float4 ink = p.ink;
                float2 stepX = ddx(p.from.xy), stepY = ddy(p.from.xy);
                // Outside of every branch, because it needs its neighbours.
                float4 picture = tex2D(_Atlas, p.from.xy);
                float4 c = ink;

                if (kind >= 2 && kind <= 4)
                {
                    float full = letter(kind, p.from.xy, p.shape);
                    c.a = full;
                    if (p.how.x > 0)
                    {
                        // Dark for one pixel all around, then a soft shadow, both a little lower.
                        float2 lower = p.from.xy - stepY * 0.6;
                        float near = full, soft = 0;
                        for (int i = 0; i < 8; i++)
                        {
                            float2 way;
                            sincos(i * 0.7853982, way.y, way.x);
                            near = max(near, letter(kind, lower + stepX * way.x * 1.15 + stepY * way.y * 1.15, p.shape));
                            soft += letter(kind, lower + stepX * way.x * p.how.x * 1.4 + stepY * way.y * p.how.x * 1.4, p.shape);
                        }
                        float dark = max(near * 0.85, min(1, (soft / 8 + near * 0.3) * 0.95));
                        c.a = full + dark * (1 - full);
                        c.rgb = lerp(float3(0.015, 0.015, 0.023), ink.rgb, full / max(c.a, 0.001));
                    }
                    c.a *= ink.a;
                }
                else if (kind == 5)
                {
                    float far = length(p.shape.xy);
                    c.a *= saturate(p.shape.z - far + 0.5) * saturate(far - p.shape.w + 0.5);
                    if (p.how.z < 1) c.a *= saturate((p.how.z - turn(p.shape.xy)) * far * 6.2831853 + 0.5);
                }
                else if (kind == 6)
                {
                    float d = outside(p.shape.xy, p.shape.zw, p.how.x) / p.how.y;
                    c.a *= d < 0 ? 0 : exp(-d * d);
                }
                else
                {
                    float d = p.shape.z > 0 ? outside(p.shape.xy, p.shape.zw, p.how.x) : -1000;
                    if (kind == 1)
                    {
                        #ifndef UNITY_COLORSPACE_GAMMA
                        picture.rgb = LinearToGammaSpace(picture.rgb);
                        #endif
                        float3 rgb = lerp(picture.rgb, dot(picture.rgb, 1.0 / 3).xxx, p.from.w) * (1 - p.how.w);
                        if (p.how.z > 0)
                        {
                            // The time that is still to run lies darker, with a bright edge where it ends.
                            float past = (turn(p.shape.xy) - (1 - p.how.z)) * 2 * p.shape.z;
                            rgb *= 1 - 0.46 * saturate(past * 1.6 + 0.5);
                            rgb += exp(-past * past * 1.21) * float3(1, 0.745, 0.353) * 0.55 * saturate(length(p.shape.xy) - 1);
                        }
                        if (p.how.y > 0)
                        {
                            rgb *= 1 - 0.55 * saturate(1 + d / (4 * p.how.y));
                            rgb += saturate(-p.shape.y / p.shape.w) * 0.0627 * step(d, -p.how.y);
                        }
                        c = float4(rgb * ink.rgb, picture.a * ink.a);
                        c.a *= saturate(0.5 - d);
                    }
                    else
                    {
                        c.a *= saturate(0.5 - d);
                        if (p.how.y > 0) c.a *= saturate(0.5 + d + p.how.y);
                    }
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb = GammaToLinearSpace(saturate(c.rgb));
                #endif
                return c;
            }
            ENDCG
        }
    }
}
