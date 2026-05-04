using UnityEngine;

namespace PepelulkaRacers.Core
{
    public static class PrimitiveMeshFactory
    {
        public static GameObject CreatePrimitive(
            PrimitiveType primitiveType,
            string objectName,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Material sharedMaterial = null,
            bool keepDefaultCollider = true)
        {
            GameObject primitive = GameObject.CreatePrimitive(primitiveType);
            primitive.name = objectName;
            primitive.transform.SetParent(parent, false);
            primitive.transform.localPosition = localPosition;
            primitive.transform.localScale = localScale;

            if (sharedMaterial != null)
            {
                var renderer = primitive.GetComponent<MeshRenderer>();
                if (renderer != null)
                {
                    renderer.sharedMaterial = sharedMaterial;
                }
            }

            if (!keepDefaultCollider)
            {
                Collider collider = primitive.GetComponent<Collider>();
                if (collider != null)
                {
                    if (Application.isPlaying)
                    {
                        Object.Destroy(collider);
                    }
                    else
                    {
                        Object.DestroyImmediate(collider);
                    }
                }
            }

            return primitive;
        }
    }
}
