Shader "Custom/WaterShader"
{
    Properties
    {
        _Color("Water Color", Color) = (0, 0.4, 0.7, 1)
        _FoamColor("Foam Color", Color) = (1, 1, 1, 1)
        _BaseNoiseScale("Base Noise Scale", Range(0, 10)) = 1.0
        _BaseNoiseAmplitude("Base Noise Amplitude", Range(0, 10)) = 0.1
        _BaseNoiseSpeed("Base Noise Speed", Range(0, 5)) = 1.0
        _OctaveNoiseScale("Octave Noise Scale", Range(0, 20)) = 5.0
        _OctaveNoiseAmplitude("Octave Noise Amplitude", Range(0, 2)) = 0.05
        _OctaveNoiseSpeed("Octave Noise Speed", Range(0, 10)) = 2.0
    }
    SubShader
    {
        // Transparent water draws after geometry; we still can read stencil from earlier mask
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 100

        Pass
        {
            Name "WaterForward"
            Blend SrcAlpha OneMinusSrcAlpha

            // Respect stencil: only draw where stencil != 1
            Stencil
            {
                Ref 1
                Comp NotEqual
                Pass Keep
            }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

                        #include "UnityCG.cginc"

                        // Simplex noise functions inlined for teaching convenience.
                        // Source: webgl-noise (Ashima Arts / Stefan Gustavson), MIT License.
                        // https://github.com/ashima/webgl-noise | https://github.com/stegu/webgl-noise
                        float3 mod289(float3 x) {
                            return x - floor(x * (1.0 / 289.0)) * 289.0;
                        }

                        float4 mod289(float4 x) {
                            return x - floor(x * (1.0 / 289.0)) * 289.0;
                        }

                        float4 permute(float4 x) {
                                 return mod289(((x*34.0)+1.0)*x);
                        }

                        float4 taylorInvSqrt(float4 r)
                        {
                            return 1.79284291400159 - 0.85373472095314 * r;
                        }

                        float snoise(float3 v)
                        {
                            const float2  C = float2(1.0/6.0, 1.0/3.0);
                            const float4  D = float4(0.0, 0.5, 1.0, 2.0);

                            // First corner
                            float3 i  = floor(v + dot(v, C.yyy));
                            float3 x0 = v - i + dot(i, C.xxx);

                            // Other corners
                            float3 g = step(x0.yzx, x0.xyz);
                            float3 l = 1.0 - g;
                            float3 i1 = min(g.xyz, l.zxy);
                            float3 i2 = max(g.xyz, l.zxy);

                            //   x0 = x0 - 0.0 + 0.0 * C.xxx;
                            //   x1 = x0 - i1  + 1.0 * C.xxx;
                            //   x2 = x0 - i2  + 2.0 * C.xxx;
                            //   x3 = x0 - 1.0 + 3.0 * C.xxx;
                            float3 x1 = x0 - i1 + C.xxx;
                            float3 x2 = x0 - i2 + C.yyy; // 2.0*C.x = 1/3 = C.y
                            float3 x3 = x0 - D.yyy;      // -1.0+3.0*C.x = -0.5 = -D.y

                            // Permutations
                            i = mod289(i);
                            float4 p = permute( permute( permute(
                                                     i.z + float4(0.0, i1.z, i2.z, 1.0))
                                                 + i.y + float4(0.0, i1.y, i2.y, 1.0))
                                                 + i.x + float4(0.0, i1.x, i2.x, 1.0));

                            // Gradients: 7x7 points over a square, mapped onto an octahedron.
                            // The ring size 17*17 = 289 is close to a multiple of 49 (49*6 = 294)
                            float n_ = 0.142857142857; // 1.0/7.0
                            float3  ns = n_ * D.wyz - D.xzx;

                            float4 j = p - 49.0 * floor(p * ns.z * ns.z);  //  mod(p,7*7)

                            float4 x_ = floor(j * ns.z);
                            float4 y_ = floor(j - 7.0 * x_);    // mod(j,N)

                            float4 x = x_ * ns.x + ns.yyyy;
                            float4 y = y_ * ns.x + ns.yyyy;
                            float4 h = 1.0 - abs(x) - abs(y);

                            float4 b0 = float4(x.xy, y.xy);
                            float4 b1 = float4(x.zw, y.zw);

                            //float4 s0 = float4(lessThan(b0,0.0))*2.0 - 1.0;
                            //float4 s1 = float4(lessThan(b1,0.0))*2.0 - 1.0;
                            float4 s0 = floor(b0)*2.0 + 1.0;
                            float4 s1 = floor(b1)*2.0 + 1.0;
                            float4 sh = -step(h, float4(0,0,0,0));

                            float4 a0 = b0.xzyw + s0.xzyw*sh.xxyy;
                            float4 a1 = b1.xzyw + s1.xzyw*sh.zzww;

                            float3 p0 = float3(a0.xy, h.x);
                            float3 p1 = float3(a0.zw, h.y);
                            float3 p2 = float3(a1.xy, h.z);
                            float3 p3 = float3(a1.zw, h.w);

                            // Normalise gradients
                            float4 norm = taylorInvSqrt(float4(dot(p0,p0), dot(p1,p1), dot(p2,p2), dot(p3,p3)));
                            p0 *= norm.x;
                            p1 *= norm.y;
                            p2 *= norm.z;
                            p3 *= norm.w;

                            // Mix final noise value
                            float4 m = max(0.6 - float4(dot(x0,x0), dot(x1,x1), dot(x2,x2), dot(x3,x3)), 0.0);
                            m = m * m;
                            return 42.0 * dot(m*m, float4(dot(p0,x0), dot(p1,x1), dot(p2,x2), dot(p3,x3)));
                        }

            // Properties defined in the shader block
            fixed4 _Color;
            fixed4 _FoamColor;
            float _BaseNoiseScale;
            float _BaseNoiseAmplitude;
            float _BaseNoiseSpeed;
            float _OctaveNoiseScale;
            float _OctaveNoiseAmplitude;
            float _OctaveNoiseSpeed;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float waveFactor : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;

                // Get the vertex position in world space
                float4 worldPos = mul(unity_ObjectToWorld, v.vertex);

                // Define noise coordinates for base waves
                float3 noiseCoords = float3(worldPos.x * _BaseNoiseScale, worldPos.z * _BaseNoiseScale, _Time.y * _BaseNoiseSpeed);
                // Define noise coordinates for octave waves
                float3 octaveNoiseCoords = float3(worldPos.x * _OctaveNoiseScale, worldPos.z * _OctaveNoiseScale, _Time.y * _OctaveNoiseSpeed);

                // Calculate noise values
                float baseNoise = snoise(noiseCoords);
                float octaveNoise = snoise(octaveNoiseCoords);
                float totalNoise = baseNoise * _BaseNoiseAmplitude + octaveNoise * _OctaveNoiseAmplitude;

                // Displace the vertex's Y position based on the combined noise
                worldPos.y += totalNoise;

                // Transform the vertex from world space to clip space
                o.vertex = mul(UNITY_MATRIX_VP, worldPos);

                // Normalize the combined noise to calculate wave factor for foam.
                // We find the total possible amplitude and normalize the noise value to a [0, 1] range.
                float totalAmplitude = _BaseNoiseAmplitude + _OctaveNoiseAmplitude;
                o.waveFactor = (totalNoise / totalAmplitude + 1.0) * 0.5;


                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Interpolate between water color and foam color based on the wave factor
                // We use smoothstep to create a sharper transition for the foam at the crests (waveFactor near 1)
                float foaminess = smoothstep(0.7, 0.9, i.waveFactor);
                fixed4 finalColor = lerp(_Color, _FoamColor, foaminess);

                return finalColor;
            }
            ENDCG
        }
    }
}
