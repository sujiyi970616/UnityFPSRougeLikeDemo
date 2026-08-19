using UnityEngine;

namespace FPSRougeLike.Core
{
    public static class BuildSafeMaterial
    {
        public static Material MakeLit(Color color)
        {
            var s = Shader.Find("Universal Render Pipeline/Lit")
                 ?? Shader.Find("Standard")
                 ?? Shader.Find("Unlit/Color")
                 ?? Shader.Find("Sprites/Default");
            var mat = new Material(s);
            mat.color = color;
            return mat;
        }

        public static Material MakeUnlit(Color color)
        {
            var s = Shader.Find("Universal Render Pipeline/Unlit")
                 ?? Shader.Find("Unlit/Color")
                 ?? Shader.Find("Sprites/Default");
            var mat = new Material(s);
            mat.color = color;
            return mat;
        }
    }
}
