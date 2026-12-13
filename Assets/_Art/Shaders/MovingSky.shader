Shader "Roomies/Moving Sky"
{
 Properties {
    _Wind ("Cloud velocity", Vector) = (.006,.001,0,0)
    _Coverage ("Cloud coverage", Range(0,1)) = .52
    _Scale ("Cloud scale", Float) = 2.5
 }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float2 _Wind;
 float _Coverage, _Scale;
 float4 _RoomiesSkyPhase;
 float3 _RoomiesSunDir;
 struct V { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
 V vert(float4 p:POSITION){
    V o; o.pos=TransformObjectToHClip(p.xyz); o.dir=p.xyz; return o;
 }
 float hash21(float2 p){
    float3 q=frac(p.xyx*.1031);
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
 }
 float noiseSky(float2 p){
    float2 i=floor(p), f=frac(p); f=f*f*(3-2*f);
    return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),
                lerp(hash21(i+float2(0,1)),hash21(i+1),f.x),f.y);
 }
 float density(float2 p){
    float n=0, a=.51;
    [unroll] for(int i=0;i<6;i++){
       n+=a*noiseSky(p);
       p=mul(float2x2(1.64,1.23,-1.23,1.64),p)+13.4;
       a*=.5;
    }
    return n;
 }
 half4 frag(V i):SV_Target{
    float3 d=normalize(i.dir);
    float h=saturate(d.y), night=_RoomiesSkyPhase.x, sunset=_RoomiesSkyPhase.y;
    float sun=saturate(dot(d,_RoomiesSunDir));
    float3 top=lerp(float3(.05,.29,.73),float3(.11,.09,.31),sunset);
    float3 rim=lerp(float3(.63,.81,1),float3(1,.32,.085),sunset);
    float morning=_RoomiesSkyPhase.z;
    top=lerp(top,float3(.074,.16,.35),morning);
    rim=lerp(rim,float3(1,.49,.24),morning);
    float3 sky=lerp(rim,top,sqrt(saturate(h*1.5)));
    sky=lerp(sky,lerp(float3(.027,.039,.089),float3(.002,.005,.026),sqrt(h)),night);
    sky+=(1-night)*float3(1,.72,.37)*(pow(sun,32)*.4+smoothstep(.9998,.99995,sun)*4);
    float2 uv=d.xz*_Scale/(h+.11)+_Time.y*_Wind;
    float n=density(uv);
    float shade=saturate((n-.4)*2.5);
    float3 lit=lerp(float3(1,1,.98),float3(1,.55,.27),sunset);
    lit=lerp(lit,float3(1,.71,.49),morning);
    float3 cloud=lerp(lit,lerp(float3(.38,.52,.67),float3(.21,.12,.23),sunset),shade);
    cloud+=lit*(1-shade)*pow(sun,8);
    cloud=lerp(cloud,float3(.06,.085,.16)*(1-.72*shade),night);
    float mask=smoothstep(.56,.76,n+_Coverage-.41)*smoothstep(0,.16,h);
    return half4(lerp(sky,cloud,mask),1);
 }
 ENDHLSL
 }
 }
}
