#ifndef HARBOR_V27_LIGHTS
#define HARBOR_V27_LIGHTS
float _HarborV27LightsOn;
float4 _HarborV27Boat, _HarborV27Pier, _HarborV27BoatColor, _HarborV27PierColor;
half3 HarborPointV27(float3 p, half3 n, float4 light, half3 color) {
 float3 d=light.xyz-p;float d2=dot(d,d);float r2=max(0.01,light.w*light.w);
 if (d2 >= r2) return 0;
 float fade=1.0-d2/r2;
 return color * saturate(dot(n,d*rsqrt(d2+0.0001))) * fade*fade / (1.0+d2*1.8);
}
half3 HarborDiffuseV27(float3 p, half3 n) {
 [branch] if (_HarborV27LightsOn <= 0.001) return 0;
 return _HarborV27LightsOn*(HarborPointV27(p,n,_HarborV27Boat,_HarborV27BoatColor.rgb)+HarborPointV27(p,n,_HarborV27Pier,_HarborV27PierColor.rgb));
}
half3 HarborWaterV27(float3 p,half3 n,half3 v) {
 [branch] if (_HarborV27LightsOn <= 0.001) return 0;
 half3 acc = 0;
 float3 db=_HarborV27Boat.xyz-p; float db2=dot(db,db); float rb2=_HarborV27Boat.w*_HarborV27Boat.w;
 [branch] if (db2 < rb2) {
  float3 lb = db * rsqrt(db2 + 0.0001);
  float fb = 1.0 - db2 / max(0.01, rb2);
  half3 pb = _HarborV27BoatColor.rgb * saturate(dot(n, lb)) * (fb * fb / (1.0 + db2 * 1.8));
  half sb = pow(saturate(dot(n, normalize(lb + v))), 48);
  acc += pb * (.08 + sb * .55);
 }
 float3 dp=_HarborV27Pier.xyz-p; float dp2=dot(dp,dp); float rp2=_HarborV27Pier.w*_HarborV27Pier.w;
 [branch] if (dp2 < rp2) {
  float3 lp = dp * rsqrt(dp2 + 0.0001);
  float fp = 1.0 - dp2 / max(0.01, rp2);
  half3 pp = _HarborV27PierColor.rgb * saturate(dot(n, lp)) * (fp * fp / (1.0 + dp2 * 1.8));
  half sp = pow(saturate(dot(n, normalize(lp + v))), 48);
  acc += pp * (.08 + sp * .55);
 }
 return _HarborV27LightsOn * acc;
}
#endif
