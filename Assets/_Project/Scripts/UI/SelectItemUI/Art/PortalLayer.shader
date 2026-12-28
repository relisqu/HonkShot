Shader "HonkShot/UI/PortalLayer"
{
    Properties
    {
        [PerRendererData] _MainTex ("Spiral artwork", 2D) = "white" {}
        [HideInInspector] _GridSize ("Grid", Vector) = (960,540,0,0)
        [HideInInspector] _Rotation ("Cos, sin, inverse scale, radial offset", Vector) = (1,0,1,0)
        [HideInInspector] _Opening ("Center Y, inverse aspect, radius, covered", Vector) = (178,3,0,0)
        [HideInInspector] _Ink ("Center color", Color) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _GridSize, _Rotation, _Opening;
            fixed4 _Ink;

            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };
            struct Interpolator
            {
                float4 position : SV_POSITION;
                float2 pixel : TEXCOORD0;
                fixed4 color : COLOR;
            };

            Interpolator vert(Vertex input)
            {
                Interpolator output;
                output.position = UnityObjectToClipPos(input.position);
                output.pixel = (input.uv - .5) * _GridSize.xy;
                output.color = input.color;
                return output;
            }

            fixed4 frag(Interpolator input) : SV_Target
            {
                // Quantize in screen space before rotating so all three layers share a pixel grid.
                float2 localPixel = floor(input.pixel) + .5;
                localPixel.y = (localPixel.y + _Opening.x) * _Opening.y;
                if (_Opening.w > 0 || dot(localPixel, localPixel) < _Opening.z * _Opening.z)
                    return fixed4(_Ink.rgb, _Ink.a * input.color.a);

                // Move the swirl away from the expanding hole while keeping the strokes intact.
                if (_Rotation.w > 0)
                    localPixel *= 1 - _Rotation.w / max(length(localPixel), .001);
                float2 rotated = float2(dot(localPixel, _Rotation.xy), dot(localPixel, float2(-_Rotation.y, _Rotation.x)));
                float2 uv = .5 + rotated * _Rotation.z * _MainTex_TexelSize.xy;
                return tex2D(_MainTex, uv) * input.color;
            }
            ENDCG
        }
    }
}
