Shader "WyrmTavern/UI/Folio Quality Header"
{
    Properties
    {
        [PerRendererData] _MainTex ("Paper grain", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Ink ("Base ink", Color) = (0.095,0.073,0.072,1)
        _StencilComp ("Stencil comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil operation", Float) = 0
        _StencilWriteMask ("Stencil write mask", Float) = 255
        _StencilReadMask ("Stencil read mask", Float) = 255
        _ColorMask ("Color mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use alpha clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varying
            {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 localPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _ClipRect;
            fixed4 _Ink;

            Varying vert(Vertex input)
            {
                Varying output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.localPosition = input.position.xy;
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color * _Color;
                output.uv = input.uv;
                return output;
            }

            fixed4 frag(Varying input) : SV_Target
            {
                // The header has no backing plate. Its outside pixels blend directly onto the inventory.
                float2 uv = input.uv;
                float2 uvPerPixel = max(fwidth(uv), float2(0.00001, 0.00001));
                float2 borders = min(uv, 1.0 - uv) / uvPerPixel;
                float edge = min(borders.x, borders.y);
                float clippedCorner = (borders.x + borders.y - 5.0) * 0.7071;
                edge = min(edge, clippedCorner);
                half alpha = smoothstep(-0.5, 6.0, edge);
                half rim = 1.0h - smoothstep(0.35, 1.25, abs(edge - 4.5));
                half grain = tex2D(_MainTex, uv).g;
                half wash = 0.04h + 0.30h * uv.y * uv.y + 0.10h * uv.x;
                fixed3 ink = lerp(_Ink.rgb, input.color.rgb, wash) * (0.80h + 0.23h * grain);
                ink = lerp(ink, input.color.rgb, rim * 0.90h);
                #ifdef UNITY_UI_CLIP_RECT
                    alpha *= UnityGet2DClipping(input.localPosition, _ClipRect);
                #endif
                alpha *= input.color.a;
                #ifdef UNITY_UI_ALPHACLIP
                    clip(alpha - 0.001h);
                #endif
                return fixed4(ink, alpha);
            }
            ENDCG
        }
    }
}
