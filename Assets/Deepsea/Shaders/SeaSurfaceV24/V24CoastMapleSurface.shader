Shader "Deepsea/V24CoastMapleSurface" {
 Properties {
  _BaseMap("Base colour",2D)="white"{} _BumpMap("Normal",2D)="bump"{} _MaskMap("ARM",2D)="white"{}
  _LandMap("Land mineral",2D)="white"{} _SandMap("Sand",2D)="white"{} _CoverMap("Ground cover",2D)="white"{} _CausticMap("Caustics",2D)="black"{}
  _BaseColor("Tint",Color)=(1,1,1,1) _Mode("Rock Ground Wood Bark Foliage Coral Kelp Solid",Float)=0
  _Scale("Texture metres",Float)=.28 _NormalStrength("Normal",Float)=.4 _UseMask("Use ARM",Float)=0
  _Roughness("Roughness",Float)=.8 _Metallic("Metallic",Float)=0 _Cutoff("Alpha cut",Float)=.35
  _Sway("Sway",Float)=0 _Emission("Emission",Float)=0
  _AtlasCell("Coral atlas cell",Vector)=(0,0,.5,.5)
  [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull",Float)=0
 }
 SubShader {Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"} Cull [_Cull]
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "OptionCHillside.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);TEXTURE2D(_MaskMap);SAMPLER(sampler_MaskMap);
 TEXTURE2D(_LandMap);SAMPLER(sampler_LandMap);TEXTURE2D(_SandMap);SAMPLER(sampler_SandMap);TEXTURE2D(_CoverMap);SAMPLER(sampler_CoverMap);TEXTURE2D(_CausticMap);SAMPLER(sampler_CausticMap);
 float _OceanV24UnderLOD;
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor;float4 _AtlasCell;float _Mode,_Scale,_NormalStrength,_UseMask,_Roughness,_Metallic,_Cutoff,_Sway,_Emission;
 CBUFFER_END
 float _ShowcaseClay;
 float _CoastV40Presentation;
 struct A{float4 p:POSITION;float3 n:NORMAL;float4 t:TANGENT;float2 uv:TEXCOORD0;half4 c:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 t:TEXCOORD2;float2 uv:TEXCOORD3;half4 c:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 V Vert(A a){V o;UNITY_SETUP_INSTANCE_ID(a);UNITY_TRANSFER_INSTANCE_ID(a,o);o.w=TransformObjectToWorld(a.p.xyz);
 float sway=sin(_Time.y*1.3+o.w.x*.8+o.w.z*.4)*_Sway*a.c.a;
 o.w.x+=sway;o.w.z+=sway*.36;o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(a.n);o.t=float4(TransformObjectToWorldDir(a.t.xyz),a.t.w*GetOddNegativeScale());o.uv=a.uv;o.c=a.c;return o;}
 half4 Base(V i,float3 weight){
  if(abs(_Mode-5)<.1)return SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,_AtlasCell.xy+.003+frac(i.uv*2)*.494);
  if(_Mode>1.5)return SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
  return SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.w.zy*_Scale)*weight.x+SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.w.xz*_Scale)*weight.y+SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.w.xy*_Scale)*weight.z;
 }
 void ClipLeaf(V i){if(abs(_Mode-4)<.1)clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a-_Cutoff);}


half3 OceanLowLight(float3 p,float3 n,half3 albedo){
 Light sun=GetMainLight(TransformWorldToShadowCoord(p));
 half3 ambient=max(half3(.075,.11,.13),SampleSH(n));
 return albedo*(ambient+sun.color*saturate(dot(n,sun.direction))*.96*sun.shadowAttenuation);
}

half3 OceanLow(V i){
 float3 n=normalize(i.n);float depth=-.22-i.w.y;
 if(_CoastV40Presentation>.5 && depth>1.6){
  half3 fastTex=_Mode>1.5?SAMPLE_TEXTURE2D_LOD(_BaseMap,sampler_BaseMap,i.uv,1.0).rgb:SAMPLE_TEXTURE2D_LOD(_BaseMap,sampler_BaseMap,i.w.xz*_Scale,1.0).rgb;
  half3 fastAlb=fastTex*_BaseColor.rgb*half3(.9184,.9712,.9568);
  Light fastSun=GetMainLight();
  half3 fastC=fastAlb*(half3(.14,.22,.28)+fastSun.color*saturate(dot(n,fastSun.direction))*.92);
  return fastC+fastAlb*half3(.12,.17,.18)*exp(-depth*.10)+fastAlb*_Emission;
 }
 float3 w=pow(abs(n),4);w/=max(.001,dot(w,1));
 half3 albedo=Base(i,w).rgb*_BaseColor.rgb*half3(.9184,.9712,.9568);
 if(abs(_Mode-1)<.1){float sand=smoothstep(.50,.91,n.y)*(1-saturate(i.c.r));half3 grit=SAMPLE_TEXTURE2D(_SandMap,sampler_SandMap,i.w.xz*.17).rgb;grit=lerp(half3(.57,.58,.47),grit,.6)*half3(.92,.92,.80);albedo=lerp(albedo,grit,sand);}
 half3 c=OceanLowLight(i.w,n,albedo);
 c+=albedo*half3(.12,.17,.18)*exp(-depth*.10);
 if(abs(_Mode-5)<.1)c.r*=min(24,exp(depth*1.12));
 return c+albedo*_Emission;
}

 ENDHLSL
 Pass{Name "ShowcaseLit" Tags{"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile_instancing
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 half4 Frag(V i):SV_Target {UNITY_SETUP_INSTANCE_ID(i);float subDepth=-.22-i.w.y;float budget=smoothstep(.25,.85,subDepth)*_OceanV24UnderLOD*((_Mode<1.5||(_Mode>4.5&&_Mode<7.5))?1:0);if(_CoastV40Presentation>.5&&_ShowcaseClay<.5&&(_Mode<1.5||abs(_Mode-8)<.1))budget=max(budget,smoothstep(1.6,2.6,subDepth));budget*=step(-.22,_WorldSpaceCameraPos.y);if(budget>.999)return half4(OceanLow(i),1);ClipLeaf(i);float3 n=normalize(i.n),geom=n,weight=pow(abs(n),4);weight/=max(.001,dot(weight,1));
 half4 tex=Base(i,weight);half3 albedo=tex.rgb*_BaseColor.rgb;
 if(abs(_Mode-4)<.1){
  if(_BaseColor.g>_BaseColor.r*1.12){
   half leafLum=max(tex.r,max(tex.g,tex.b));
   half vertLum=max(i.c.r,max(i.c.g,i.c.b));
   albedo=(.30+.70*leafLum)*(.68+.32*vertLum)*_BaseColor.rgb;
   if(_ShowcaseClay<.5){
    float crownGrad=saturate(geom.y*.56+.44)*smoothstep(0.8,5.4,i.w.y);
    float cluster=.5+.5*sin(i.w.x*1.12+cos(i.w.z*1.04)*1.5+i.w.y*.70);
    half3 coolForest=albedo*half3(.42,.64,.68)+half3(.012,.034,.036);
    half3 warmOlive=lerp(albedo*half3(1.26,1.22,.76),half3(.52,.80,.23),.28);
    albedo=lerp(coolForest,warmOlive,smoothstep(.14,.86,crownGrad*.74+cluster*.26));
   }
  }else{
   albedo*=i.c.rgb;
   if(_ShowcaseClay<.5){
    float crownGrad=saturate(geom.y*.56+.44)*smoothstep(0.8,5.4,i.w.y);
    float cluster=.5+.5*sin(i.w.x*1.12+cos(i.w.z*1.04)*1.5+i.w.y*.70);
    half3 deepCrimson=albedo*half3(.74,.52,.72)+half3(.026,.038,.062);
    half3 sunlitCrown=lerp(albedo*half3(1.22,1.08,.80),half3(.98,.48,.18),.26);
    albedo=lerp(deepCrimson,sunlitCrown,smoothstep(.12,.88,crownGrad*.72+cluster*.28));
   }
  }
 }
 float rough=_Roughness,ao=1;
 float2 uv=i.uv;if(_Mode<1.5)uv=(weight.x>weight.y&&weight.x>weight.z?i.w.zy:weight.y>weight.z?i.w.xz:i.w.xy)*_Scale;
 if(_UseMask>.5){half3 arm=SAMPLE_TEXTURE2D(_MaskMap,sampler_MaskMap,uv).rgb;ao=lerp(.65,1,arm.r);rough=arm.g;}
 if(_NormalStrength>.01){float3 b=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,uv));
  float3 bump;if(_Mode<1.5)bump=weight.x>weight.y&&weight.x>weight.z?float3(sign(n.x)*b.z,b.y,b.x):weight.y>weight.z?float3(b.x,sign(n.y)*b.z,b.y):float3(b.x,b.y,sign(n.z)*b.z);
  else{float3 tangent=normalize(i.t.xyz);bump=tangent*b.x+cross(n,tangent)*i.t.w*b.y+n*b.z;}n=normalize(lerp(n,bump,_NormalStrength));}
 if(_Mode>.5&&_Mode<1.5){
  float patch=.5+.22*sin(i.w.x*.37+sin(i.w.z*.24)*2)+.18*sin(i.w.z*.54-i.w.x*.21);
  float land=smoothstep(.1,.8,i.w.y),moss=smoothstep(.42,.88,geom.y)*land*smoothstep(.30,.72,patch);
  half3 cover=SAMPLE_TEXTURE2D(_CoverMap,sampler_CoverMap,i.w.xz*.31).rgb;cover=lerp(dot(cover,half3(.299,.587,.114)).xxx,cover,.25)*half3(.32,.42,.21);
  albedo=lerp(albedo,cover,moss*.65);
  if(_Mode>.5){float sand=smoothstep(.50,.91,geom.y)*(1-smoothstep(-8,-4,i.w.y)*0);sand*=1-saturate(i.c.r);
   half3 grit=SAMPLE_TEXTURE2D(_SandMap,sampler_SandMap,i.w.xz*.17).rgb;grit=lerp(half3(.57,.58,.47),grit,.6)*half3(.92,.92,.80);albedo=lerp(albedo,grit,sand);
   float coverWeight=saturate(i.c.r)*smoothstep(.57,.94,geom.y);albedo=lerp(albedo,cover,coverWeight*.88);}
 }
 if(abs(_Mode-3)<.1){float grain=.78+.22*sin(i.w.y*8+sin(i.w.x*12)*1.2);albedo*=grain;}
 if(abs(_Mode-5)<.1){float pores=.88+.12*sin(i.w.x*28+sin(i.w.z*23))*sin(i.w.y*31);albedo*=pores;}
 if(abs(_Mode-8)<.1){half greyStone=dot(albedo,half3(.299,.587,.114));albedo=lerp(greyStone.xxx,albedo,.38);
  float patch=.5+.24*sin(i.w.x*.83+sin(i.w.z*.61)*2)+.2*sin(i.w.z*1.37+i.w.x*.53);
  float moss=smoothstep(.58,.9,geom.y)*smoothstep(.45,.74,patch)*smoothstep(.2,1.3,i.w.y);albedo=lerp(albedo,albedo*half3(.55,.68,.34),moss*.52);}
 float wet=1-smoothstep(-.45,.6,i.w.y);albedo*=lerp(half3(1,1,1),half3(.83,.94,.91),wet*.48);
 if(abs(_Mode-1)<.1){float lm=smoothstep(.04,.50,i.w.y);half3 mineral=SAMPLE_TEXTURE2D(_LandMap,sampler_LandMap,i.w.xz*.38).rgb*half3(.78,.75,.68);albedo=lerp(albedo,mineral,lm*.90);}
 if(_ShowcaseClay>.5){albedo=half3(.52,.52,.52);n=geom;rough=.95;}
 SurfaceData s=(SurfaceData)0;s.albedo=albedo;s.metallic=_Metallic;s.specular=half3(.04,.04,.04);s.smoothness=1-rough;s.normalTS=half3(0,0,1);s.occlusion=ao;s.alpha=1;s.emission=albedo*_Emission;
 InputData input=(InputData)0;input.positionWS=i.w;input.normalWS=n;input.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.w);input.shadowCoord=TransformWorldToShadowCoord(i.w);input.bakedGI=max(half3(.075,.11,.13),SampleSH(n));input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.p);input.shadowMask=half4(1,1,1,1);
 half3 c=UniversalFragmentPBR(input,s).rgb;
 Light sun=GetMainLight(input.shadowCoord);
 if(abs(_Mode-4)<.1 && _ShowcaseClay<.5 && (_BaseColor.g>_BaseColor.r*1.12 || albedo.g>albedo.r*1.18))
  c=OptionCHillsideFoliage(c,i.w,geom,lerp(.66h,1,sun.shadowAttenuation),saturate(max(albedo.r,albedo.g)*2.3),sun);
 if(abs(_Mode-4)<.1){
  float back=saturate(dot(-n,sun.direction));
  float rimLeaf=pow(1.0-saturate(dot(n,input.viewDirectionWS)),2.3)*saturate(sun.direction.y+.3);
  c=max(c,albedo*half3(.26,.36,.46));
  c+=albedo*sun.color*(.36*pow(back,.64)+.24*rimLeaf);
 }
 float depth=-.22-i.w.y;
 if(depth>.12&&depth<12&&geom.y>.15){float2 cuv=i.w.xz*.11+.04*float2(sin(i.w.z*.6+_Time.y*.3),cos(i.w.x*.5-_Time.y*.23));float ca=SAMPLE_TEXTURE2D(_CausticMap,sampler_CausticMap,cuv+float2(_Time.y*.002,0)).r;c+=half3(.20,.29,.27)*ca*exp(-depth*.19)*saturate(geom.y)*sun.shadowAttenuation;}
 // Modest tissue-colour compensation for the preserved water's strong red absorption.
 if(depth>0)c+=albedo*half3(.12,.17,.18)*exp(-depth*.10);
 if(depth>0)c+=albedo*half3(.07,.10,.10)*(1-sun.shadowAttenuation)*exp(-depth*.09);
 if(abs(_Mode-5)<.1&&depth>0&&_WorldSpaceCameraPos.y>-.22)c.r*=min(24,exp(depth*1.12));
 if(_WorldSpaceCameraPos.y<-.25){float f=1-exp(-distance(_WorldSpaceCameraPos,i.w)*.11);c=lerp(c,half3(.018,.10,.13),f);}
 if(budget>0)c=lerp(c,OceanLow(i),budget);return half4(c,1);}
 ENDHLSL
 }
 Pass{Name "DepthOnly" Tags{"LightMode"="DepthOnly"} ZWrite On ColorMask 0
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex Vert
 #pragma fragment Depth
 #pragma multi_compile_instancing
 half4 Depth(V i):SV_Target{UNITY_SETUP_INSTANCE_ID(i);ClipLeaf(i);return 0;}
 ENDHLSL
 }
 Pass{Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"} ZWrite On ColorMask 0
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex ShadowVert
 #pragma fragment Depth
 #pragma multi_compile_instancing
 float3 _LightDirection;
 V ShadowVert(A a){V o=Vert(a);o.p=TransformWorldToHClip(ApplyShadowBias(o.w,normalize(o.n),_LightDirection));
 #if UNITY_REVERSED_Z
 o.p.z=min(o.p.z,o.p.w*UNITY_NEAR_CLIP_VALUE);
 #else
 o.p.z=max(o.p.z,o.p.w*UNITY_NEAR_CLIP_VALUE);
 #endif
 return o;}
 half4 Depth(V i):SV_Target{UNITY_SETUP_INSTANCE_ID(i);ClipLeaf(i);return 0;}
 ENDHLSL
 }
 }
}
