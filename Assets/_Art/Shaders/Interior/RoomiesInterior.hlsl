// 窓から見える部屋（interior mapping。2026/12/08 ゆせさんの依頼 #12）。Shader Graph「Roomies/RoomiesInterior」の Custom Function（File）。
// 絵は 1 枚：窓の真ん中から一点透視で見た部屋（奥の壁が絵の中の _BackRect の範囲。左右の壁・床・天井はそのまわりの台形）。
// 窓の面の UV（0〜1）から部屋の箱（横と縦は -1〜1、奥行き _RoomDepth）へ視線を飛ばし、当たった所を絵の位置へ写す。
// 使う値（グラフの素材のプロパティ）：_RoomTex（絵）・_BackRect（奥の壁の範囲 xMin, yMin, xMax, yMax。UV で下が 0。絵ごとに合わせる）・
//   _RoomDepth（奥行き。窓の幅の半分を 1 とする）・_Tint（色）・_Albedo（光を受ける分）・_Emission（自分で光る分）
#ifndef ROOMIES_INTERIOR_INCLUDED
#define ROOMIES_INTERIOR_INCLUDED

void RoomiesInterior_float(float4 UV, float3 ViewTS, out float3 BaseColor, out float3 Emission)
{
    float2 uv = saturate(UV.xy);
    float3 o = float3(uv * 2 - 1, 0);
    float3 d = -normalize(ViewTS);                       // 目から窓の奥へ
    d.z = min(d.z, -1e-3);                               // 真横から見ても奥へ進む
    d.x = abs(d.x) < 1e-5 ? 1e-5 : d.x;
    d.y = abs(d.y) < 1e-5 ? 1e-5 : d.y;
    float D = max(_RoomDepth, 0.05);
    float tx = ((d.x > 0 ? 1 : -1) - o.x) / d.x;         // 左右の壁
    float ty = ((d.y > 0 ? 1 : -1) - o.y) / d.y;         // 天井・床
    float tz = (-D - o.z) / d.z;                         // 奥の壁
    float t = min(min(tx, ty), tz);
    float3 h = o + d * t;
    // 一点透視の深さ：窓の面 = 1、奥の壁 = 1/2（絵の作り方と同じ）。0（窓）〜1（奥の壁）へ直す
    float p = D / (D - h.z);
    float f = saturate((1 - p) * 2);
    float2 n = saturate(h.xy * 0.5 + 0.5);
    float2 lo = lerp(float2(0, 0), _BackRect.xy, f);
    float2 hi = lerp(float2(1, 1), _BackRect.zw, f);
    float2 ruv = lo + n * (hi - lo);
    // 絵の上での変わり方（ミップと異方性の決め手）。面の境目（壁と床のつなぎ目）では値が飛ぶので、そこだけ窓の UV の変わり方で代える
    float2 gx = ddx(ruv), gy = ddy(ruv);
    float2 wx = ddx(uv) * 0.5, wy = ddy(uv) * 0.5;
    float lim = 4.0 * max(length(wx), length(wy)) + 1e-6;
    if (length(gx) > lim) gx = wx;
    if (length(gy) > lim) gy = wy;
    float3 c = SAMPLE_TEXTURE2D_GRAD(_RoomTex, sampler_RoomTex, ruv, gx, gy).rgb * _Tint.rgb;
    BaseColor = c * _Albedo;
    Emission = c * _Emission;
}

#endif
