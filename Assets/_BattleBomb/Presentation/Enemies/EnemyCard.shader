// The URP Lit forward pass, blended and writing depth, so a see-through card still hides what is behind what it covers.
// URP's own Lit turns depth off for every blended material each time one is imported.
Shader "BattleBomb/EnemyCard"
{
    Properties
    {
        [MainTexture] _BaseMap("Drawing", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _EmissionMap("Wash, by share", 2D) = "white" {}
        [HDR] _EmissionColor("Wash", Color) = (0, 0, 0)
        _Cutoff("Alpha cutoff", Range(0, 1)) = 0.5
        [HideInInspector] _OcclusionStrength("Occlusion", Float) = 1
        [HideInInspector] _Surface("Surface", Float) = 1
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _SrcBlend("Source", Float) = 5
        [HideInInspector] _DstBlend("Destination", Float) = 10
        [HideInInspector] _SrcBlendAlpha("Source alpha", Float) = 1
        [HideInInspector] _DstBlendAlpha("Destination alpha", Float) = 10
        [HideInInspector] _ZWrite("Writes depth", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" }

        UsePass "Universal Render Pipeline/Lit/FORWARDLIT"
    }
}
