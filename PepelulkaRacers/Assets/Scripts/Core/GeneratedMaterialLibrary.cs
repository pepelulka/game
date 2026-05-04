using System.Collections.Generic;
using UnityEngine;

namespace PepelulkaRacers.Core
{
    public static class GeneratedMaterialLibrary
    {
        private static readonly Dictionary<string, Material> MaterialsByKey = new Dictionary<string, Material>();
        private const string GeneratedMaterialsFolder = "Assets/GeneratedMaterials";

        public static Material GetOrCreate(string key, Color color)
        {
            if (MaterialsByKey.TryGetValue(key, out Material existing) && existing != null)
            {
                return existing;
            }

            Shader shader = ResolveShader();
            if (shader == null)
            {
                return null;
            }

#if UNITY_EDITOR
            Material editorMaterial = GetOrCreateEditorMaterial(key, color, shader);
            if (editorMaterial != null)
            {
                MaterialsByKey[key] = editorMaterial;
                return editorMaterial;
            }
#endif

            var material = new Material(shader)
            {
                name = $"Generated/{key}",
                hideFlags = HideFlags.DontSave
            };
            ApplyMaterialColor(material, color);

            MaterialsByKey[key] = material;
            return material;
        }

        private static Shader ResolveShader()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            return shader;
        }

        private static void ApplyMaterialColor(Material material, Color color)
        {
            material.color = color;

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
        }

#if UNITY_EDITOR
        private static Material GetOrCreateEditorMaterial(string key, Color color, Shader shader)
        {
            EnsureGeneratedMaterialsFolder();

            string materialPath = BuildEditorMaterialPath(color);
            Material material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader)
                {
                    name = $"Generated/{key}"
                };
                ApplyMaterialColor(material, color);
                UnityEditor.AssetDatabase.CreateAsset(material, materialPath);
            }
            else
            {
                bool changed = false;
                if (material.shader != shader)
                {
                    material.shader = shader;
                    changed = true;
                }

                if (material.name != $"Generated/{key}")
                {
                    material.name = $"Generated/{key}";
                    changed = true;
                }

                if (material.color != color)
                {
                    ApplyMaterialColor(material, color);
                    changed = true;
                }
                else
                {
                    ApplyMaterialColor(material, color);
                }

                if (changed)
                {
                    UnityEditor.EditorUtility.SetDirty(material);
                }
            }

            UnityEditor.AssetDatabase.SaveAssets();
            return material;
        }

        private static void EnsureGeneratedMaterialsFolder()
        {
            if (UnityEditor.AssetDatabase.IsValidFolder(GeneratedMaterialsFolder))
            {
                return;
            }

            UnityEditor.AssetDatabase.CreateFolder("Assets", "GeneratedMaterials");
        }

        private static string BuildEditorMaterialPath(Color color)
        {
            string colorHex = ColorUtility.ToHtmlStringRGB(color);
            return $"{GeneratedMaterialsFolder}/mat_{colorHex}.mat";
        }
#endif
    }
}
