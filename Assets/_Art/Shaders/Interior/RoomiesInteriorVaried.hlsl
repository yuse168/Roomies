// 窓から見える部屋・窓ごとに違う版（2026/12/09 ゆせさん「窓からの景色が同じすぎる」）。Shader Graph「Roomies/RoomiesInteriorVaried」の Custom Function（File）。
// 元の RoomiesInterior.hlsl と同じ一点透視の部屋に、窓ごとの値（メッシュの UV2・UV3 に焼いてある）で次を足す：
//   ・部屋の絵を _RoomArray（Texture2DArray）の何枚目にするか、左右反転するか
//   ・手前の層：1 カーテン（開き）・2 カーテン（片側）・3 カーテン（閉め）・4 ブラインド・5 レース・6 すりガラス、8 以上は _OverlayArray の絵（8 = 1 枚目）
//   ・消灯：窓ごとの乱数が、場所ごとの割合（_OffRatioDay / _OffRatioNight の x 家・y 店・z 事務所・w 倉庫）より小さければ消灯
//     朝と夜は、RoomTimeOfDayLighting が配る _RoomiesNightAmount（0 = 朝、1 = 夜。エディタでは 0）で混ぜる
//     消灯の部屋は、描いた消灯の絵（_RoomOffArray の同じ番号。12/10）を使う。その部屋に消灯の絵が無ければ、点灯の絵を _OffColor で暗くする（予備）
// 窓ごとの値は配置ツール Roomies/Art/Interior/3 Houses And Shops が焼く（RoomiesInteriorVariety.cs）。
//   Room（UV2）= 奥の壁の範囲（xMin, yMin, xMax, yMax。UV で下が 0）
//   Look（UV3）= x：±（絵の番号 + 0.5。負なら左右反転）、y：層の番号 + 種（0〜1）、z：消灯の乱数（0〜1）、
//                w：場所 × 4 + 元の窓の種類（0〜15）。消灯の絵があれば + 16
#ifndef ROOMIES_INTERIOR_VARIED_INCLUDED
#define ROOMIES_INTERIOR_VARIED_INCLUDED

float _RoomiesNightAmount;   // 全体の値（素材のプロパティではない）。設定されていなければ 0（朝）

float RIV_Edge(float edge, float x, float w)
{
    return smoothstep(edge - w, edge + w, x);
}

float3 RIV_Pick4(float t, float3 a, float3 b, float3 c, float3 d)
{
    return t < .25 ? a : (t < .5 ? b : (t < .75 ? c : d));
}

// 手前の層（窓の面に貼る。1〜5）。rgb = 色、a = 覆う割合。fw = 窓の UV の fwidth（遠くで模様を消してちらつきを防ぐ）
float4 RIV_Layer(float2 u, float2 fw, int kind, float s, float3 col)
{
    float a = 0;
    float shade = 1;
    float w = max(fw.x, 1e-4);
    if (kind >= 1 && kind <= 3)
    {
        // カーテン 2 枚。開き = 両端に寄せて中ほどでくくる、片側 = 片方だけ引いてある、閉め = 真ん中で少しすき間
        float cover = kind == 1 ? .17 : (kind == 2 ? .38 : .515);
        float pinch = kind == 1 ? 1 - .45 * exp(-pow((u.y - .42) / .14, 2)) : 1;
        float wl = cover * pinch;
        float wr = (kind == 2 ? .08 : cover) * pinch;
        if (kind == 2 && frac(s * 7.31) > .5) { float t = wl; wl = wr; wr = t; }
        float inL = 1 - RIV_Edge(wl, u.x, w);
        float inR = RIV_Edge(1 - wr, u.x, w);
        a = max(inL, inR);
        float fx = u.x < .5 ? u.x / max(wl, 1e-3) : (1 - u.x) / max(wr, 1e-3);
        float folds = sin(fx * 6.2832 * (kind == 3 ? 4 : 3) + s * 6.2832);
        float fade = saturate(1 - w * 25);
        shade = 1 - .24 * fade * (.5 + .5 * folds);
        shade *= lerp(.82, 1, smoothstep(0, .07, u.y));     // すその影
        shade *= lerp(.8, 1, smoothstep(1, .94, u.y));      // 上のレールの影
        a *= .97;
    }
    else if (kind == 4)
    {
        // ブラインド：上から level まで下ろしてある。羽根のすき間から部屋が少し見える
        float n = 20;
        float wy = max(fw.y, 1e-4);
        float level = lerp(.3, 1, frac(s * 3.17));
        float covered = RIV_Edge(1 - level, u.y, wy);
        float slat = frac(u.y * n);
        float gap = smoothstep(.74, .86, slat) * (1 - smoothstep(.93, 1, slat));
        float fade = saturate(1 - wy * n * 1.5);
        a = covered * (1 - .75 * gap * fade);
        shade = lerp(.94, .86 + .14 * (1 - slat), fade);
    }
    else if (kind == 5)
    {
        // レース：うすく全体を覆い、細かい模様（遠くでは消す）
        float2 p = u * float2(18, 26);
        float pat = sin(p.x * 6.2832) * sin(p.y * 6.2832);
        float fade = saturate(1 - max(fw.x * 18, fw.y * 26) * 1.5);
        a = .5 + .1 * pat * fade;
    }
    return float4(col * shade, saturate(a));
}

void RoomiesInteriorVaried_float(float4 UV, float3 ViewTS, float4 Room, float4 Look, out float3 BaseColor, out float3 Emission)
{
    float2 uv = saturate(UV.xy);
    float2 fw = fwidth(UV.xy);
    float slice = floor(abs(Look.x));
    bool flip = Look.x < 0;
    int layer = (int)floor(Look.y + 1e-4);
    float seed = frac(Look.y);
    bool hasOffArt = Look.w > 15.5;
    int place = (int)floor(fmod(Look.w + 1e-3, 16) / 4);

    // ---- 部屋（元の RoomiesInterior と同じ一点透視。左右反転は視線ごと反転する）
    float3 o = float3(uv * 2 - 1, 0);
    float3 d = -normalize(ViewTS);
    if (flip) { o.x = -o.x; d.x = -d.x; }
    d.z = min(d.z, -1e-3);
    d.x = abs(d.x) < 1e-5 ? 1e-5 : d.x;
    d.y = abs(d.y) < 1e-5 ? 1e-5 : d.y;
    float D = max(_RoomDepth, 0.05);
    float tx = ((d.x > 0 ? 1 : -1) - o.x) / d.x;
    float ty = ((d.y > 0 ? 1 : -1) - o.y) / d.y;
    float tz = (-D - o.z) / d.z;
    float t = min(min(tx, ty), tz);
    float3 h = o + d * t;
    float p = D / (D - h.z);
    float f = saturate((1 - p) * 2);
    float2 n = saturate(h.xy * 0.5 + 0.5);
    float2 lo = lerp(float2(0, 0), Room.xy, f);
    float2 hi = lerp(float2(1, 1), Room.zw, f);
    float2 ruv = lo + n * (hi - lo);
    float2 gx = ddx(ruv), gy = ddy(ruv);
    float2 wx = ddx(uv) * 0.5, wy = ddy(uv) * 0.5;
    float lim = 4.0 * max(length(wx), length(wy)) + 1e-6;
    if (length(gx) > lim) gx = wx;
    if (length(gy) > lim) gy = wy;

    // Minimum footprint in room UV, keeping the larger derivatives at distance.
    float shop = place == 1 ? 1.0 : 0.0;
    float haze = lerp(.012, .026, shop) + .004 * seed;
    if (dot(gx,gx) < haze*haze) gx = float2(haze,0);
    if (dot(gy,gy) < haze*haze) gy = float2(0,haze);
    // ---- 明かり（消灯の判定と、窓ごとの電球の色・明るさ）
    float night = saturate(_RoomiesNightAmount);
    float4 ratios = lerp(_OffRatioDay, _OffRatioNight, night);
    float ratio = place == 0 ? ratios.x : (place == 1 ? ratios.y : (place == 2 ? ratios.z : ratios.w));
    float on = Look.z >= ratio ? 1 : 0;
    bool offArt = on < .5 && hasOffArt;
    float hue = frac(seed * 13.7);
    float bright = lerp(.8, 1.15, frac(seed * 29.3));
    float3 lightCol = lerp(_LightWarm.rgb, _LightCool.rgb, step(.62, hue)) * bright;
    float3 offCol = lerp(_OffColor.rgb, float3(1, 1, 1), on);

    float3 c;
    if (offArt)
    {
        c = layer == 6 ? SAMPLE_TEXTURE2D_ARRAY_LOD(_RoomOffArray, sampler_RoomOffArray, ruv, slice, 6).rgb
                       : SAMPLE_TEXTURE2D_ARRAY_GRAD(_RoomOffArray, sampler_RoomOffArray, ruv, slice, gx, gy).rgb;
    }
    else
    {
        c = layer == 6 ? SAMPLE_TEXTURE2D_ARRAY_LOD(_RoomArray, sampler_RoomArray, ruv, slice, 6).rgb
                       : SAMPLE_TEXTURE2D_ARRAY_GRAD(_RoomArray, sampler_RoomArray, ruv, slice, gx, gy).rgb;
    }
    // すりガラス：ぼかした部屋に白いもや（消灯なら暗いもや）
    if (layer == 6) c = lerp(c, offArt ? float3(.12, .14, .2) : float3(.85, .87, .9), .35);
    c *= _Tint.rgb;

    if (offArt)
    {
        // 描いた消灯の絵：そのまま見せる（夜でも少し見えるように弱く光らせる）
        BaseColor = c * _Albedo;
        Emission = c * _OffArtEmission;
    }
    else
    {
        BaseColor = c * _Albedo * offCol;
        Emission = c * _Emission * lightCol * on;
    }

    // ---- 手前の層
    if (layer >= 1 && layer <= 5)
    {
        float3 col = layer == 4 ? _BlindColor.rgb : (layer == 5 ? _LaceColor.rgb : RIV_Pick4(frac(seed * 5.1), _CurtainA.rgb, _CurtainB.rgb, _CurtainC.rgb, _CurtainD.rgb));
        float2 lu = flip ? float2(1 - uv.x, uv.y) : uv;
        float4 L = RIV_Layer(lu, fw, layer, seed, col);
        BaseColor = lerp(BaseColor, L.rgb * _CurtainAlbedo * offCol, L.a);
        Emission = lerp(Emission, L.rgb * _CurtainGlow * lightCol * on, L.a);
    }
    else if (layer >= 8 && (float)(layer - 8) < _OverlayCount)
    {
        // 絵の層（植木・ネコ・障子など）：窓の少し奥（_OverlayDepth）の面に置く。横から見ると少しずれる
        float od = max(_OverlayDepth, 0);
        float3 q = o + d * ((-od - o.z) / d.z);
        float2 ouv = q.xy * 0.5 + 0.5;
        float inside = step(0, ouv.x) * step(ouv.x, 1) * step(0, ouv.y) * step(ouv.y, 1);
        float4 ov = SAMPLE_TEXTURE2D_ARRAY_GRAD(_OverlayArray, sampler_OverlayArray, saturate(ouv), layer - 8, ddx(ouv), ddy(ouv));
        float a = ov.a * inside;
        BaseColor = lerp(BaseColor, ov.rgb * _CurtainAlbedo * offCol, a);
        Emission = lerp(Emission, ov.rgb * _OverlayGlow * lightCol * on, a);
    }

    // Dust gathers at the seal. The sky reflection moves with the viewer.
    float2 edgeUV = min(uv, 1 - uv);
    float dust = 1 - smoothstep(0, .085, min(edgeUV.x, edgeUV.y));
    float streak = sin(uv.x * 83 + seed * 17 + sin(uv.y * 4));
    float fresnel = pow(1 - saturate(abs(d.z)), 4);
    // Reflection stays on the pane, independent of the mirrored interior UVs.
    float3 eye = normalize(ViewTS);
    float2 slope = eye.xy / max(abs(eye.z), .2);
    float horizon = smoothstep(-.17, .18, slope.y + .075*slope.x);
    float band = uv.x - .44*uv.y + .19*slope.x + seed*.14;
    float gleam = 1 - smoothstep(.025, .16, abs(band - .12));
    gleam += .45 * (1 - smoothstep(.005, .04, abs(band - .32)));
    float3 glass = lerp(float3(.052,.098,.15),float3(.38,.61,.81),horizon);
    glass += gleam * float3(.23,.29,.34);
    float veil = saturate(.23 + .16*shop + .38*fresnel + dust*(.14+.04*streak) + .14*gleam);
    BaseColor = lerp(BaseColor,glass,veil);
    Emission = Emission * (1 - veil) + glass * veil * lerp(.52,.095,night);
}

#endif
