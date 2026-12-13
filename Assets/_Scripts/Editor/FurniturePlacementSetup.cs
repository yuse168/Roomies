#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FurniturePlacementSetup
{
    [MenuItem("Roomies/Furniture/Set Placement Surfaces")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Scenes/GameRoom.unity");
        int layer = LayerMask.NameToLayer("FurnitureSurface");
        if (layer < 0) throw new System.Exception("FurnitureSurface layer missing");
        var surfaces = Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(c => c.CompareTag("Room") || c.CompareTag("Ground") || c.name == "Landing collider")
            .Where(c => !c.isTrigger).ToArray();
        if (!surfaces.Any(c=>c.CompareTag("Room")) || !surfaces.Any(c=>c.CompareTag("Ground")) || !surfaces.Any(c=>c.name=="Landing collider"))
            throw new System.Exception("Expected house, ground and delivery landing surfaces");
        foreach (var surface in surfaces) { surface.gameObject.layer=layer; EditorUtility.SetDirty(surface.gameObject); }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        File.WriteAllLines(@"D:\Bonchan\Roomies_save_reports\fix_20261208\furniture_surface_setup.txt",surfaces.Select(c=>$"{Path(c.transform)} layer={c.gameObject.layer} tag={c.tag}"));
    }
    static string Path(Transform t)=>t.parent == null ? t.name : Path(t.parent)+"/"+t.name;
}
#endif
