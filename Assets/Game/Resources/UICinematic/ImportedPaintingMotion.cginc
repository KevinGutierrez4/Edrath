// Adapted from the user-supplied EdrathFondos_Unity.zip. Clock is owned by the existing menu.
#ifndef EDRATH_NOISE_INCLUDED
#define EDRATH_NOISE_INCLUDED

// Global clock driven by EdrathClock (runtime) or EdrathCapture (offline render).


float EdHash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

// Value noise, smooth, range 0..1
float EdNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = EdHash21(i);
    float b = EdHash21(i + float2(1, 0));
    float c = EdHash21(i + float2(0, 1));
    float d = EdHash21(i + float2(1, 1));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

// 4-octave fbm, range ~0..1
float EdFbm(float2 p)
{
    float v = 0.0;
    float amp = 0.5;
    [unroll] for (int k = 0; k < 4; k++)
    {
        v += amp * EdNoise(p);
        p = p * 2.03 + float2(17.1, 9.7);
        amp *= 0.5;
    }
    return v / 0.9375;
}

#endif

float3 SamplePainting(sampler2D painting,float2 uv){return tex2D(painting,saturate(uv)).rgb;}
float3 AnimatePainting(sampler2D painting,sampler2D mask,sampler2D flow,float2 uv,float clock)
{
float t = clock;
                
                float4 m = tex2D(mask, uv);

                // --- Vegetación: vaivén local con fase por zona (no todo al unísono)
                float phase = EdNoise(uv * 23.0) * 6.2831;
                float gust = 0.6 + 0.4 * EdNoise(float2(uv.x * 2.0 - t * 0.25, t * 0.1));
                float2 sway = float2(sin(t * .9 * 6.2831 * (0.7 + 0.6 * EdHash21(floor(uv * 40.0))) + phase),
                                     0.35 * cos(t * .9 * 4.1 + phase * 1.3)) * .0016 * gust * m.g;

                // --- Atmósfera: deriva lenta con fbm (nubes, humo pintado, niebla)
                float2 wind = normalize(float4(.55,.2,0,0).xy + 1e-4);
                float2 ap = uv * float2(3.0, 1.7) - wind * t * .03;
                float a1 = EdFbm(ap);
                float a2 = EdFbm(ap + float2(5.2, 1.3) + t * .03 * 0.5);
                float2 atmo = (float2(a1, a2) - 0.5) * 2.0 * .0035 * m.a;
                // Campo de ondulación que VIAJA con el viento: las nubes/humo pintados se desplazan
                // visiblemente (una sola muestra: sin imagen doble).
                float2 cp = float2(uv.x * 1.78, uv.y) * 3.0 - wind * t * .18;
                float2 cw = float2(EdFbm(cp + float2(0.0,  t * .07)),
                                   EdFbm(cp + float2(3.9, -t * .07))) - 0.5;
                atmo += cw * 2.0 * .011 * m.a;
                float cloudShade = (EdFbm(cp * 1.7 + 6.3) - 0.5) * 2.0 * .1 * m.a;

                // --- Distorsión térmica sólo donde hay brillo (lava/llamas)
                float heat = (EdNoise(uv * float2(90.0, 60.0) + float2(0, -t * 2.5)) - 0.5) * .0012 * m.b;

                float2 uvD = uv + sway + atmo + float2(heat * 0.5, heat);
                float3 col = SamplePainting(painting,uvD);

                // --- Líquido: flow map de dos fases sin salto
                float4 f = tex2D(flow, uv);
                float2 dir = (f.rg * 2.0 - 1.0) * f.b;
                float jitter = EdNoise(uv * 7.0) * 0.35;
                float p0 = frac(t * .25 + jitter);
                float p1 = frac(t * .25 + jitter + 0.5);
                float wB = abs(1.0 - 2.0 * p0);           // peso de la fase B
                float2 off = dir * .008;
                float3 cA = SamplePainting(painting,uvD - off * p0);
                float3 cB = SamplePainting(painting,uvD - off * p1 + 0.013);
                float3 flowCol = lerp(cA, cB, wB);
                float rip = (EdFbm(uv * float2(55.0, 30.0) - dir * t * 4.0) - 0.5) * .12;
                flowCol *= 1.0 + rip;
                col = lerp(col, flowCol, saturate(m.r * 1.15));

                // --- Humo: la columna pintada sube, se abre y se arremolina (FlowTex A = máscara)
                float sm = f.a;
                if (sm > 0.002)
                {
                    // Ondulación de una sola muestra: los grumos pintados se mecen, se hinchan y
                    // "ruedan" hacia arriba sin imagen doble ni pérdida de detalle.
                    float2 wp = float2((uv.x - float4(.483,.77,0,0).x) * 1.78, uv.y - float4(.483,.77,0,0).y) * 4.0;
                    wp.y -= t * .3;                                   // el campo sube
                    float2 off = float2(EdFbm(wp + float2(0.0,  t * .15)),
                                        EdFbm(wp + float2(4.7, -t * .15))) - 0.5;
                    off *= 2.0 * .02 * (0.35 + 0.65 * f.b);               // menos cerca del cráter
                    float3 smoke = SamplePainting(painting,uvD + off);
                    smoke *= 1.0 + (EdFbm(wp * 2.0 + 9.1) - 0.5) * 2.0 * .18;
                    col = lerp(col, smoke, saturate(sm));
                }

                // --- Brillo emisivo: pulso lento + parpadeo de llama, sin flashes
                float pulse = (EdFbm(uv * 4.0 + float2(t * .7 * 0.21, -t * .7 * 0.13)) - 0.5) * 2.0;
                float flick = (EdNoise(uv * 35.0 + float2(0, -t * 5.0)) - 0.5) * 2.0;
                float glow = clamp(pulse * .28 + flick * .18, -0.3, 0.4) * m.b;
                col *= 1.0 + glow;

                // --- Variación de luz atmosférica
                col *= 1.0 + (a1 - 0.5) * 2.0 * .09 * m.a + cloudShade;

                
return col;
}
