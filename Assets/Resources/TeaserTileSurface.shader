Shader "Pathkeeper/TeaserTileSurface"
{
 Properties {
  _BaseColor("Highlight tint",Color)=(1,1,1,1)
  _HazardColor("Channel glow",Color)=(1,.3,.03,1)
  _PathHighlight("Selected path",Float)=0
  _Wall("Wall stone",Float)=0
  _Mode("Hazard mode",Float)=0
  _Seed("Tile variation",Float)=0
  _Glow("Glow strength",Float)=2
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseColor,_HazardColor;
   float _Mode,_Seed,_Glow,_Wall,_PathHighlight;
   CBUFFER_END
   struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;};
   struct V {float4 positionCS:SV_POSITION;float3 local:TEXCOORD0;float3 world:TEXCOORD1;float3 normal:TEXCOORD2;float fog:TEXCOORD3;};
   V vert(A i){V o;VertexPositionInputs p=GetVertexPositionInputs(i.positionOS.xyz);o.positionCS=p.positionCS;o.world=p.positionWS;o.local=i.positionOS.xyz;o.normal=TransformObjectToWorldNormal(i.normalOS);o.fog=ComputeFogFactor(p.positionCS.z);return o;}
   float2 hash(float2 p){return frac(sin(float2(dot(p,float2(127.1,311.7)),dot(p,float2(269.5,183.3))))*43758.5453);}
   // Voronoi distance difference forms irregular continuous basalt cracks.
   float crack(float2 p){float2 g=floor(p),f=frac(p);float d1=10,d2=10;
    for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){float2 k=float2(x,y);float d=length(k+hash(g+k)-f);if(d<d1){d2=d1;d1=d;}else d2=min(d2,d);}
    return d2-d1;}
   float grain(float2 p){return hash(floor(p)).x;}
   half4 frag(V i):SV_Target {
    if(_Mode>4.5 && _Mode<5.5) return half4(0,0,0,1);
    float3 sized=i.local*float3(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21),length(unity_ObjectToWorld._m02_m12_m22));
    float3 localNormal=abs(TransformWorldToObjectNormal(i.normal));
    float2 plane=i.local.xz;
    if(_Wall>.5) plane=localNormal.y>max(localNormal.x,localNormal.z)?sized.xz:(localNormal.x>localNormal.z?sized.zy:sized.xy);
    float2 uv=plane*2.6+float2(_Seed,_Seed*.37);
    float h=crack(uv);float aa=max(fwidth(h),.008);
    float channels=1-smoothstep(.035-aa,.035+aa,h);
    float top=smoothstep(.45,.85,abs(i.normal.y));
    float2 g=floor(uv*3), f=frac(uv*3);f=f*f*(3-2*f);
    float detail=lerp(lerp(hash(g).x,hash(g+float2(1,0)).x,f.x),lerp(hash(g+float2(0,1)).x,hash(g+1).x,f.x),f.y);
    float3 stone=lerp(float3(.07,.085,.10),float3(.12,.145,.17),detail*.25+smoothstep(0,.3,h)*.75);
    stone*=lerp(.72,1,smoothstep(.01,.065,h));
    float rim=smoothstep(.41,.495,max(abs(i.local.x),abs(i.local.z)))*top;
    stone*=1-rim*.18;
    float3 color=stone;float emission=0;
    if(_Mode==3){emission=channels*(1.35+.25*sin(_Time.y*2.4+_Seed));color=lerp(stone,float3(.16,.05,.02),.35);}
    else if(_Mode==4){color=lerp(stone,float3(.26,.54,.72),.72);emission=channels*(.55+.12*sin(_Time.y*1.8+_Seed));}
    else if(_Mode==6){color=lerp(stone,float3(.06,.18,.03),.58);emission=channels*(.75+.18*sin(_Time.y*2.0+_Seed));}
    else if(_Mode==7){color=lerp(stone,float3(.03,.08,.16),.48);emission=channels*(.85+.25*sin(_Time.y*4.5+_Seed));}
    else if(_Mode==9){color=lerp(stone,float3(.12,.03,.18),.62);emission=channels*(.68+.18*sin(_Time.y*1.6+_Seed));}
    else if(_Mode==2){color=lerp(stone,float3(.07,.06,.10),.70);emission=channels*.22;}
    else if(_Mode==8){color=lerp(stone,float3(.16,.03,.04),.42);emission=channels*(.85+.20*sin(_Time.y*2.8+_Seed));}
    else if(_Mode==10){emission=channels*.85;}
    float3 n=normalize(i.normal+float3(-ddx(h)*.12,0,-ddy(h)*.12)*top);
    Light light=GetMainLight(TransformWorldToShadowCoord(i.world));
    float3 lit=color*(SampleSH(n)+light.color*saturate(dot(n,light.direction))*light.shadowAttenuation);
    // Wet slow tiles and frost catch broad highlights.
    float3 view=normalize(GetWorldSpaceViewDir(i.world));
    float gloss=(_Mode==2||_Mode==4)?64:16;
    lit+=light.color*pow(saturate(dot(n,normalize(light.direction+view))),gloss)*top*((_Mode==2||_Mode==4)?.65:.12);
    lit+=_HazardColor.rgb*emission*_Glow*top;
    lit*=lerp(float3(1,1,1),_BaseColor.rgb,.18);
    float borderDistance=max(abs(i.local.x),abs(i.local.z));
    float edgeAA=max(fwidth(borderDistance),.002);
    float border=smoothstep(.448-edgeAA,.448+edgeAA,borderDistance)*(1-smoothstep(.477-edgeAA,.477+edgeAA,borderDistance));
    float pulse=.88+.12*sin(_Time.y*2.0);
    lit+=float3(1,.57,.13)*_PathHighlight*top*pulse*(border*1.8+channels*.14);
    return half4(MixFog(lit,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
