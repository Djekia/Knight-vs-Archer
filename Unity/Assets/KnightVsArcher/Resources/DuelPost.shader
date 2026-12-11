
Shader "Hidden/KnightVsArcher/DuelPost"
{
    Properties { _MainTex ("Image", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _MainTex_TexelSize;
            float2 _Motion;
            half _Occlusion;

            float Depth(float2 uv)
            {
                return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv));
            }

            half Contrast(float depth,float neighbor)
            {
                float delta=depth-neighbor;
                float width=.44+depth*.023;
                return smoothstep(.022,.114,delta)*(1-smoothstep(width*.45,width,delta));
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv=i.uv;
                half4 color=tex2D(_MainTex,uv);
                if(dot(_Motion,_Motion)>.00000015)
                {
                    half4 rolling=tex2D(_MainTex,uv+_Motion*.55)+tex2D(_MainTex,uv-_Motion*.55);
                    rolling+=(tex2D(_MainTex,uv+_Motion)+tex2D(_MainTex,uv-_Motion))*.54;
                    color=color*.49+rolling*.164;
                }
                if(_Occlusion>.01)
                {
                    float2 depthUV=uv;
                    #if UNITY_UV_STARTS_AT_TOP
                        if (_MainTex_TexelSize.y < 0) depthUV.y=1-depthUV.y;
                    #endif
                    float depth=Depth(depthUV);
                    float radius=clamp(3.5+23.0/max(depth,2.0),5.0,12.0);
                    float2 q=abs(_MainTex_TexelSize.xy)*radius;
                    half contribution=Contrast(depth,Depth(depthUV+float2(q.x,0)))+
                        Contrast(depth,Depth(depthUV-float2(q.x,0)))+
                        Contrast(depth,Depth(depthUV+float2(0,q.y)))+
                        Contrast(depth,Depth(depthUV-float2(0,q.y)))+
                        Contrast(depth,Depth(depthUV+q*.58))+
                        Contrast(depth,Depth(depthUV-q*.58));
                    color.rgb*=1-contribution*.097*_Occlusion*(1-smoothstep(24,49,depth));
                }
                return color;
            }
            ENDCG
        }
    }
}
