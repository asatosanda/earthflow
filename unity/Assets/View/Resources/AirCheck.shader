// The glow for a list of directions stored in a picture. See AirCheck.cs.
Shader "Earthflow/Air check"
{
    Properties
    {
        _MainTex ("Directions", 2D) = "black" {}
    }
    SubShader
    {
        Pass
        {
            Cull Off
            ZTest Always
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Air.cginc"

            sampler2D_float _MainTex;
            float4 _Eye;

            float4 frag(v2f_img i) : SV_Target
            {
                return float4(Glow(_Eye.xyz * GROUND, tex2Dlod(_MainTex, float4(i.uv, 0, 0)).xyz), 1);
            }
            ENDHLSL
        }
    }
}
