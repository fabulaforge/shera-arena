using UnityEngine;

/// <summary>Attaches the imported Goblin without replacing the combat collider.</summary>
public static class GoblinModeloArena
{
    public static void Crear(GameObject enemy, bool kobold = false, bool oscuro = false)
    {
        GameObject prefab = Resources.Load<GameObject>(kobold ? "Kobold/Kobold" : "Goblin/Goblin");
        if (!prefab)
        {
            Debug.LogWarning("Goblin: falta el modelo; se conserva la representación provisional.");
            return;
        }

        var pivot = new GameObject("Presentación Goblin").transform;
        pivot.SetParent(enemy.transform, false);
        GameObject instance = Object.Instantiate(prefab, pivot, false);
        instance.name = "Modelo Goblin";
        var renderers = instance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Object.Destroy(pivot.gameObject);
            return;
        }

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        float scale = (kobold ? 1.25f : 1.35f) / Mathf.Max(.01f, bounds.size.y);
        pivot.localScale = Vector3.one * scale;
        bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        Collider hitbox = enemy.GetComponent<Collider>();
        float floor = hitbox ? hitbox.bounds.min.y : enemy.transform.position.y;
        pivot.position += Vector3.up * (floor - bounds.min.y);

        Texture2D texture = Resources.Load<Texture2D>(kobold ? "Kobold/Kobold_Color" : "Goblin/Goblin_BaseColor");
        if (texture)
        {
            var properties = new MaterialPropertyBlock();
            foreach (Renderer r in renderers)
            {
                r.GetPropertyBlock(properties);
                properties.SetColor("_BaseColor", oscuro ? new Color(.48f, .56f, .75f) : Color.white);
                properties.SetTexture("_BaseMap", texture);
                properties.SetTexture("_MainTex", texture);
                r.SetPropertyBlock(properties);
                properties.Clear();
            }
        }

        Renderer placeholder = enemy.GetComponent<Renderer>();
        if (placeholder) placeholder.enabled = false;
        enemy.AddComponent<GoblinArenaVisual>().Bind(pivot, null, kobold ? "Kobold/GarroteKobold" : "Goblin/HachaGoblin", kobold ? "Kobold/GarroteKobold_Color" : "Goblin/HachaGoblin_Color", kobold);
    }
}
