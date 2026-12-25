using UnityEngine;

/// <summary>Attaches an imported creature without replacing the combat capsule.</summary>
public static class CriaturaModeloArena
{
    public static void Crear(GameObject enemy, string resource, string textureResource, float height)
    {
        GameObject prefab = Resources.Load<GameObject>(resource);
        if (!prefab)
        {
            Debug.LogWarning("Criatura: falta el modelo " + resource + "; se conserva la cápsula.");
            return;
        }

        FitCapsule(enemy, height);

        var pivot = new GameObject("Presentación Criatura").transform;
        pivot.SetParent(enemy.transform, false);
        GameObject instance = Object.Instantiate(prefab, pivot, false);
        instance.name = "Modelo Criatura";
        var renderers = instance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Object.Destroy(pivot.gameObject);
            return;
        }

        Bounds bounds = Encapsulate(renderers);
        float scale = height / Mathf.Max(.01f, bounds.size.y);
        pivot.localScale = Vector3.one * scale;
        bounds = Encapsulate(renderers);
        Collider hitbox = enemy.GetComponent<Collider>();
        float floor = hitbox ? hitbox.bounds.min.y : enemy.transform.position.y;
        pivot.position += Vector3.up * (floor - bounds.min.y);

        Texture2D texture = Resources.Load<Texture2D>(textureResource);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        if (texture && shader)
        {
            var material = new Material(shader);
            material.SetTexture("_BaseMap", texture);
            material.SetTexture("_MainTex", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_Color", Color.white);
            foreach (Renderer r in renderers) AplicarAspecto(r, material, shader);
        }
        else if (texture)
        {
            var properties = new MaterialPropertyBlock();
            foreach (Renderer r in renderers)
            {
                r.GetPropertyBlock(properties);
                properties.SetColor("_BaseColor", Color.white);
                properties.SetTexture("_BaseMap", texture);
                properties.SetTexture("_MainTex", texture);
                r.SetPropertyBlock(properties);
                properties.Clear();
            }
        }

        Renderer placeholder = enemy.GetComponent<Renderer>();
        if (placeholder) placeholder.enabled = false;
        enemy.AddComponent<CriaturaClipVisual>().Bind(pivot, resource);
    }

    static void AplicarAspecto(Renderer renderer, Material bodyMaterial, Shader shader)
    {
        Material[] source = renderer.sharedMaterials;
        if (source == null || source.Length <= 1)
        {
            renderer.sharedMaterial = bodyMaterial;
            return;
        }

        var mats = new Material[source.Length];
        mats[0] = bodyMaterial;
        for (int i = 1; i < source.Length; i++)
        {
            string name = source[i] ? source[i].name : "";
            bool wood = name.IndexOf("Madera", System.StringComparison.OrdinalIgnoreCase) >= 0;
            var weapon = new Material(shader);
            Color color = wood ? new Color(.36f, .22f, .12f) : new Color(.62f, .64f, .68f);
            weapon.SetColor("_BaseColor", color);
            weapon.SetColor("_Color", color);
            if (!wood) weapon.SetFloat("_Metallic", .7f);
            mats[i] = weapon;
        }
        renderer.sharedMaterials = mats;
    }

    static void FitCapsule(GameObject enemy, float height)
    {
        CapsuleCollider capsule = enemy.GetComponent<CapsuleCollider>();
        if (!capsule) return;
        float fitted = Mathf.Max(.55f, height);
        capsule.height = fitted;
        capsule.radius = Mathf.Clamp(fitted * .22f, .16f, .55f);
        capsule.center = new Vector3(0f, fitted * .5f, 0f);
        capsule.direction = 1;
    }

    static Bounds Encapsulate(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        return bounds;
    }
}
