using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

static class DecoracaoEstacao
{
    const string Corridor = "Assets/Sci Fi Modular Pack/Prefabs/";
    const string Rusty = "Assets/Data/Sci-fi_assets/Sci-Fi Old rusty props PBR/Prefabs/";
    const string Materials = "Assets/EstacaoApagada/Cenario/Materiais URP";

    public static void Build(Transform root)
    {
        var modules = new GameObject("Corredor modular importado").transform;
        modules.SetParent(root, false);
        for (int x = -12; x <= 54; x += 4)
        {
            string wall = x < 10 ? "Wall12" : x < 28 ? "SideWall1.1" : "WallIntersection3";
            Place(modules, Corridor, wall, new Vector3(x, 2.2f, 5.3f), new Vector3(3.95f, 4.4f, 1.25f), 180);
            Place(modules, Corridor, "Floor2", new Vector3(x, .035f, 3.37f), new Vector3(3.94f, .1f, 1.65f));
        }

        var props = new GameObject("Equipamentos industriais importados").transform;
        props.SetParent(root, false);
        Place(props, Rusty, "Tubes", new Vector3(-7.3f, 2.1f, 3.75f), new Vector3(2.3f, 4.2f, 1.3f));
        Place(props, Rusty, "Broken_panel", new Vector3(-2f, 1.1f, 3.55f), new Vector3(2f, 2.2f, 1.45f), -12);
        Place(props, Rusty, "Old_computer", new Vector3(4.2f, 1.05f, 3.48f), new Vector3(2.15f, 2.1f, 1.4f), 14);
        Place(props, Rusty, "Electroboxes", new Vector3(7.45f, 2.1f, 3.9f), new Vector3(1.75f, 2.2f, .85f));
        Place(props, Rusty, "Rack", new Vector3(12.6f, 1.74f, 3.65f), new Vector3(2.4f, 3.48f, 1.35f));
        Place(props, Rusty, "Container_BigOpen", new Vector3(17f, 1.05f, 3.4f), new Vector3(3.05f, 2.1f, 1.5f), -12);
        Place(props, Corridor, "Box3", new Vector3(21.8f, .66f, 3.52f), new Vector3(2.15f, 1.32f, 1.35f), 10);
        Place(props, Rusty, "Container_Big", new Vector3(25f, 1.1f, 3.45f), new Vector3(3.3f, 2.2f, 1.5f), 8);
        Place(props, Rusty, "Oxygen_sint", new Vector3(31f, 1.57f, 3.62f), new Vector3(2.6f, 3.14f, 1.55f));
        Place(props, Rusty, "Oxy_agregate", new Vector3(39f, 1.45f, 3.6f), new Vector3(2.7f, 2.9f, 1.55f), -12);
        Place(props, Rusty, "Electroboxes", new Vector3(43.7f, 1.27f, 3.7f), new Vector3(2.2f, 2.54f, 1.1f));
        Place(props, Corridor, "WallDoor", new Vector3(48.52f, 2.1f, 3.68f), new Vector3(3.9f, 4.2f, .85f));

        SectorLight(root, "Manutenção", -4f, new Color(1f, .56f, .26f));
        SectorLight(root, "Armazenamento", 19f, new Color(.38f, .64f, 1f));
        SectorLight(root, "Distribuição", 38f, new Color(.32f, 1f, .73f));
    }

    static void SectorLight(Transform root, string label, float x, Color color)
    {
        var lamp = new GameObject("Luz de ambiente • " + label, typeof(Light));
        lamp.transform.SetParent(root, false);
        lamp.transform.localPosition = new Vector3(x, 3.45f, 2.1f);
        var light = lamp.GetComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = 9f;
        light.range = 9f;
    }

    static void Place(Transform parent, string folder, string name, Vector3 center, Vector3 size, float yaw = 0)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + name + ".prefab");
        if (!prefab) return;
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.Euler(0, yaw, 0) * instance.transform.localRotation;
        var renderers = instance.GetComponentsInChildren<MeshRenderer>().Where(renderer => renderer.enabled).ToArray();
        if (renderers.Length == 0)
        {
            Object.DestroyImmediate(group.gameObject);
            return;
        }

        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
            renderer.sharedMaterials = renderer.sharedMaterials.Select(ConvertMaterial).ToArray();
        }

        Vector3 scale = new Vector3(size.x / Mathf.Max(.01f, bounds.size.x),
            size.y / Mathf.Max(.01f, bounds.size.y), size.z / Mathf.Max(.01f, bounds.size.z));
        Vector3 modelCenter = group.InverseTransformPoint(bounds.center);
        group.localScale = scale;
        group.localPosition = center - Vector3.Scale(modelCenter, scale);
        foreach (var collider in instance.GetComponentsInChildren<Collider>()) collider.enabled = false;
        foreach (var light in instance.GetComponentsInChildren<Light>()) light.enabled = false;
    }

    static Material ConvertMaterial(Material source)
    {
        if (!source || (source.shader && source.shader.name.StartsWith("Universal Render Pipeline/"))) return source;
        string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
        string path = $"{Materials}/{source.name} {(guid.Length >= 8 ? guid.Substring(0, 8) : source.GetHashCode().ToString())}.mat";
        var converted = AssetDatabase.LoadAssetAtPath<Material>(path);
        Color tint = source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
        if (AssetDatabase.GetAssetPath(source).StartsWith("Assets/Sci Fi Modular Pack/"))
            tint *= new Color(.64f, .72f, .81f);
        if (converted)
        {
            converted.SetColor("_BaseColor", tint);
            EditorUtility.SetDirty(converted);
            return converted;
        }

        Directory.CreateDirectory(Materials);
        converted = new Material(Shader.Find("Universal Render Pipeline/Lit")) {name = source.name + " URP"};
        CopyTexture(source, converted, "_MainTex", "_BaseMap");
        CopyTexture(source, converted, "_BumpMap", "_BumpMap", "_NORMALMAP");
        CopyTexture(source, converted, "_MetallicGlossMap", "_MetallicGlossMap", "_METALLICSPECGLOSSMAP");
        CopyTexture(source, converted, "_OcclusionMap", "_OcclusionMap", "_OCCLUSIONMAP");
        CopyTexture(source, converted, "_EmissionMap", "_EmissionMap", "_EMISSION");
        converted.SetColor("_BaseColor", tint);
        if (source.HasProperty("_EmissionColor")) converted.SetColor("_EmissionColor", source.GetColor("_EmissionColor"));
        if (source.HasProperty("_Glossiness")) converted.SetFloat("_Smoothness", source.GetFloat("_Glossiness"));
        if (source.HasProperty("_Metallic")) converted.SetFloat("_Metallic", source.GetFloat("_Metallic"));
        AssetDatabase.CreateAsset(converted, path);
        return converted;
    }

    static void CopyTexture(Material source, Material target, string from, string to, string keyword = null)
    {
        if (!source.HasProperty(from) || !source.GetTexture(from)) return;
        target.SetTexture(to, source.GetTexture(from));
        target.SetTextureScale(to, source.GetTextureScale(from));
        target.SetTextureOffset(to, source.GetTextureOffset(from));
        if (keyword != null) target.EnableKeyword(keyword);
    }
}
