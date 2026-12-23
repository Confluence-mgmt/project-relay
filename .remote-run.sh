sudo apt-get update -qq >/dev/null 2>&1; sudo apt-get install -y -qq glslang-tools vkd3d-compiler >/dev/null 2>&1; which glslangValidator vkd3d-compiler
mkdir -p /tmp/sh && cat > /tmp/sh/UnityCG.cginc <<'S'
#define fixed min16float
#define fixed4 min16float4
#define fixed3 min16float3
#define UNITY_MATRIX_VP unity_MatrixVP
#define UNITY_MATRIX_V unity_MatrixV
float4x4 unity_ObjectToWorld, unity_WorldToObject, unity_MatrixVP, unity_MatrixV;
struct appdata_base { float4 vertex : POSITION; float3 normal : NORMAL; float4 texcoord : TEXCOORD0; };
float4 UnityObjectToClipPos(float3 p) { return mul(unity_MatrixVP, mul(unity_ObjectToWorld, float4(p, 1.0))); }
float4 UnityObjectToClipPos(float4 p) { return UnityObjectToClipPos(p.xyz); }
float3 UnityObjectToWorldNormal(float3 n) { return normalize(mul(n, (float3x3)unity_WorldToObject)); }
half3 GammaToLinearSpace(half3 c) { return c * (c * (c * 0.305306011h + 0.682171111h) + 0.012522878h); }
half3 LinearToGammaSpace(half3 c) { c = max(c, half3(0.h, 0.h, 0.h)); return max(1.055h * pow(c, 0.416666667h) - 0.055h, 0.h); }
S
cp Game/Assets/Relay/Resources/RelayLight.cginc /tmp/sh/
python3 - <<'P'
import re
for n in ("Fire","Aura","Ghost","Rim","Glow"):
    s=open(f"Game/Assets/Relay/Resources/Relay{n}.shader").read(); b=re.search(r"CGPROGRAM(.*?)ENDCG",s,re.S).group(1)
    b="\n".join(l for l in b.split("\n") if not l.strip().startswith("#pragma"))
    open(f"/tmp/sh/{n}.hlsl","w").write(b)
    # the same with separate textures, for compilers that know no sampler2D
    c=b.replace("sampler2D _MainTex;","Texture2D _MainTex; SamplerState sampler_MainTex;"); c=re.sub(r"tex2D\(_MainTex, ","_MainTex.Sample(sampler_MainTex, ",c)
    inc=lambda t: re.sub(r'#include "(\w+\.cginc)"',lambda m: inc(open("/tmp/sh/"+m.group(1)).read()),t)
    c=inc(c); open(f"/tmp/sh/{n}.flat.hlsl","w").write(c); open(f"/tmp/sh/{n}.v.hlsl","w").write(c.replace("min16float","float"))
P
cd /tmp/sh
for n in Fire Aura Ghost Rim Glow; do for st in vert frag; do
 echo "== $n $st"; p=$([ $st = vert ] && echo vs_4_0 || echo ps_4_0)
 glslangValidator -D -V -S $st -e $st -o /tmp/sh/$n.$st.spv $n.flat.hlsl 2>&1 | grep -iE "error|warn" | head -8; [ -s $n.$st.spv ] && echo glslang ok
 vkd3d-compiler -x hlsl -b dxbc-tpf -p $p -e $st -o /tmp/sh/$n.$st.dxbc $n.v.hlsl 2>&1 | head -8; [ -s $n.$st.dxbc ] && echo vkd3d ok
done; done
