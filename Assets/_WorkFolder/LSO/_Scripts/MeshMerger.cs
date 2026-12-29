using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//잘게 나뉜 메시를 재질별로 합쳐서 드로우 수를 줄인다
public static class MeshMerger
{
    // 합친 메시는 부른 쪽에서 지워야 한다. 합칠 게 없으면 null
    public static Mesh Merge(Transform root, Transform[] excluded)
    {
        List<MeshRenderer> parts = new();
        Collect(root, excluded, parts);
        if (parts.Count < 2) return null;

        Dictionary<Material, List<CombineInstance>> groups = new();
        foreach (MeshRenderer part in parts)
            AddPart(root, part, groups);

        Mesh merged = Combine(groups.Values);
        merged.name = $"{root.name} Merged";

        GameObject body = new("Merged") { layer = parts[0].gameObject.layer };
        body.transform.SetParent(root, false);
        body.AddComponent<MeshFilter>().sharedMesh = merged;
        body.AddComponent<MeshRenderer>().sharedMaterials = groups.Keys.ToArray();

        foreach (MeshRenderer part in parts)
            part.enabled = false;

        return merged;
    }

    private static void Collect(Transform current, Transform[] excluded, List<MeshRenderer> parts)
    {
        if (current.TryGetComponent(out MeshRenderer part) && part.enabled)
            parts.Add(part);

        foreach (Transform child in current)
        {
            if (child.gameObject.activeSelf && !excluded.Contains(child))
                Collect(child, excluded, parts);
        }
    }

    private static void AddPart(Transform root, MeshRenderer part, Dictionary<Material, List<CombineInstance>> groups)
    {
        Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
        Material[] materials = part.sharedMaterials;

        for (int i = 0; i < mesh.subMeshCount; i++)
        {
            if (!groups.TryGetValue(materials[i], out List<CombineInstance> group))
                groups[materials[i]] = group = new List<CombineInstance>();

            group.Add(new CombineInstance
            {
                mesh = mesh,
                subMeshIndex = i,
                transform = root.worldToLocalMatrix * part.transform.localToWorldMatrix
            });
        }
    }

    // 재질마다 하나로 합친 뒤, 재질 수만큼의 서브메시로 묶는다
    private static Mesh Combine(IEnumerable<List<CombineInstance>> groups)
    {
        List<CombineInstance> layers = new();
        foreach (List<CombineInstance> group in groups)
        {
            Mesh layer = new();
            layer.CombineMeshes(group.ToArray());
            layers.Add(new CombineInstance { mesh = layer });
        }

        Mesh merged = new();
        merged.CombineMeshes(layers.ToArray(), false, false);

        foreach (CombineInstance layer in layers)
            Object.Destroy(layer.mesh);

        return merged;
    }
}
