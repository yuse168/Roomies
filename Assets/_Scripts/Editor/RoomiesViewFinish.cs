using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// GameRoom の見た目だけを更新する。既存の判定やプレハブのルートは動かさない。
internal static class RoomiesViewFinish
{
    const string Folder = "Assets/_Art/ViewFinish/";
    const string Group = "Roomies_ViewFinish";

    static T Save<T>(T value, string name) where T : Object
    {
        string path = Folder + name + (value is Mesh ? ".asset" : ".mat");
        var old = AssetDatabase.LoadAssetAtPath<T>(path);
        value.name = name;
        if (!old) { AssetDatabase.CreateAsset(value, path); return value; }
        EditorUtility.CopySerialized(value, old);
        Object.DestroyImmediate(value);
        AssetDatabase.SaveAssetIfDirty(old);
        return old;
    }

    static Material Tint(Material source, string name, Color color)
    {
        var m = new Material(source);
        m.SetColor("_BaseColor", color);
        return Save(m, name);
    }

    static void Record(Object o)
    {
        EditorUtility.SetDirty(o);
        if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }

    [MenuItem("Roomies/Art/Finish GameRoom Views")]
    internal static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            throw new System.InvalidOperationException("Exit play or prefab mode first.");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) throw new System.InvalidOperationException("Unsaved scene");
        var scene = SceneManager.GetSceneByPath("Assets/_Scenes/GameRoom.unity");
        if (!scene.isLoaded) throw new System.InvalidOperationException("Open GameRoom first");
        if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/_Art", "ViewFinish");
        var roots = scene.GetRootGameObjects();
        var old = roots.FirstOrDefault(g => g.name == Group);
        var ts = roots.Where(g => g != old).SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        if (old) Object.DestroyImmediate(old);
        var group = new GameObject(Group);
        SceneManager.MoveGameObjectToScene(group, scene);
        var root = group.transform;
        var renderers = ts.Select(t => t.GetComponent<MeshRenderer>()).Where(r => r && r.sharedMaterial).ToArray();
        Material Mat(string name) => renderers.First(r => r.sharedMaterial.name == name).sharedMaterial;
        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var boxes = new Dictionary<Material,List<CombineInstance>>();
        void Box(Material mat, Vector3 pos, Vector3 size, float yaw = 0)
        {
            if (!boxes.TryGetValue(mat, out var parts)) boxes.Add(mat, parts = new());
            parts.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(pos, Quaternion.Euler(0,yaw,0), size) });
        }
        void Put(Mesh mesh, Material mat, string name)
        {
            var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(root, false);
            obj.GetComponent<MeshFilter>().sharedMesh = Save(mesh, name);
            var r = obj.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        var lighting = new SerializedObject(ts.Select(t => t.GetComponent<RoomTimeOfDayLighting>()).First(l => l));
        var lamps = lighting.FindProperty("lamps");
        for (int i = 0; i < lamps.arraySize; i++)
        {
            var item = lamps.GetArrayElementAtIndex(i);
            var l = item.FindPropertyRelative("light").objectReferenceValue as Light;
            if (!l) continue;
            if (l.name.StartsWith("Street accent"))
            {
                l.range = 13;
                l.intensity = l.name.EndsWith("1") ? 9f : 5.4f;
            }
            else if (l.name == "Night town fill - street west") { l.intensity = 2.9f; l.range = 19; }
            else if (l.name == "Pendant light") l.intensity = 14.5f;
            else if (l.name == "Fairy glow" && l.transform.position.x < 15) l.intensity = 2.15f;
            else continue;
            item.FindPropertyRelative("night").floatValue = l.intensity;
            Record(l);
        }
        lighting.ApplyModifiedPropertiesWithoutUndo();

        var paths = new List<Rect>();
        var tile = Mat("M_Sidewalk_Slabs");
        var stone = Mat("town_stair_concrete");
        void Pad(Material mat, float x, float z, float w, float d, float h)
        {
            paths.Add(new Rect(x-w/2, z-d/2, w, d));
            Box(mat, new(x,h/2-.004f,z), new(w,h+.008f,d));
        }
        Pad(tile, 26.1f, -7.31f, 2.28f, 1.82f, .072f);
        var rails = renderers.Where(r => r.transform.parent && r.transform.parent.name == "Window wall"
            && (r.name == "Window rail" || r.name == "Window mullion")).ToArray();
        var trim = Tint(rails.First().sharedMaterial, "WindowPatina", new Color(.34f,.51f,.51f));
        foreach (var r in rails) { r.sharedMaterial = trim; Record(r); }

        // 店内の床面だけに薄い影を重ねる。透明度は頂点色で端へ抜く。
        ShopShadows(renderers, Put);
        for (int i = 0; i < 9; i++)
            Pad(stone, 14.06f + (i%2)*.065f, 6.77f + i*.75f, 1.05f,.65f,.045f);
        for (int i = 0; i < 8; i++)
            Pad(stone, 15.02f + i*.78f, 10.64f + i*.085f, .69f,.89f,.045f);
        Pad(stone,20.52f,12.12f,1.14f,.89f,.045f);

        var lights = ts.Where(t => t.name == "Store interior light").ToArray();
        for (int i = 0; i < lights.Length; i++)
        {
            var t = lights[i];
            t.localPosition = RoomiesTownRebuild.StoreLightCenters[i];
            t.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            var l = t.GetComponent<Light>();
            l.type = LightType.Spot; l.spotAngle = 146; l.innerSpotAngle = 80.3f;
            l.intensity = i == 3 ? 3.4f : 4.8f;
            Record(t); Record(l);
        }
        int k = 0;
        foreach (var t in ts.Where(t => t.name == "Floor stain"))
        {
            var d = t.GetComponent<DecalProjector>();
            if (k > 0 && d.fadeFactor > .5f)
            {
                d.size = Vector3.Scale(d.size, new Vector3(1,1,0) * (k%2 == 0 ? .72f : .86f) + Vector3.forward);
                d.fadeFactor = .21f + .07f * (k%3);
                Record(d);
            }
            k++;
        }
        Pad(stone,-10.59f,-7.47f,1.8f,2.14f,.06f);
        var wood = Mat("town_deck_wood");
        Box(wood, new(-11.93f,.215f,-8.48f), new(.62f,.43f,.56f));
        foreach (float y in new[]{.07f,.36f})
            Box(Mat("town_planter_wood"),new(-11.93f,y,-8.48f),new(.65f,.06f,.59f));
        TrimGrass(renderers, paths);

        var atlas = Mat("casino_atlas");
        var pictures = new Mesh();
        var verts = new List<Vector3>(); var uv = new List<Vector2>(); var indices = new List<int>();
        void Print(float y, float z, float w, float h, Rect rect)
        {
            int i = verts.Count;
            foreach (var p in new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up})
            {
                verts.Add(new Vector3(-.878f,y+(p.y-.5f)*h,z+(p.x-.5f)*w));
                uv.Add(rect.min + Vector2.Scale(rect.size,p));
            }
            indices.AddRange(new[]{i,i+2,i+1,i,i+3,i+2});
        }
        Print(2.068f,-10.6f,.34f,.25f,RoomiesCasinoArt.ImageRect(RoomiesCasinoArt.Img.Felt));
        Print(2.118f,-11.5f,.14f,.36f,RoomiesCasinoArt.ImageRect(RoomiesCasinoArt.Img.Banner));
        pictures.SetVertices(verts); pictures.SetUVs(0,uv); pictures.SetTriangles(indices,0); pictures.RecalculateNormals();
        var print = Tint(atlas,"LoungePrint",new Color(.72f,.69f,.66f));
        Put(pictures,print,"LoungePictures");

        Bedding(ts);
        RoomiesCasinoArt.RefreshShelfMeshes();
        foreach (var deck in ts.Where(t => t.name == "Deck" && t.parent && t.parent.name == "Visual" && t.localScale.x > 100))
        {
            var v = deck.parent;
            string suffix = v.parent.name.StartsWith("Railway near") ? "" : "Far";
            var seam = Tint(stone,"BridgeJoint"+suffix,new Color(.35f,.34f,.31f));
            var rain = Tint(stone,"BridgeWash"+suffix,new Color(.72f,.68f,.60f));
            float y = deck.localPosition.y;
            foreach (float side in new[]{-1f,1f})
            {
                void Strip(float x,float cy,float w,float h,Material mat)
                {
                    var pos = v.TransformPoint(x,cy,side*4.54f);
                    var size = new Vector3(w,h,.09f);
                    if (suffix != "" || Mathf.Abs(x) > 45 || side < 0 || w > 1)
                    {
                        Box(mat,pos,size,v.eulerAngles.y);
                        return;
                    }
                    var part = new GameObject("Deck " + mat.name, typeof(MeshFilter), typeof(MeshRenderer));
                    part.transform.SetParent(root,false);
                    part.transform.SetPositionAndRotation(pos,v.rotation);
                    part.transform.localScale = size;
                    part.GetComponent<MeshFilter>().sharedMesh = cube;
                    var r = part.GetComponent<MeshRenderer>();
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
                Strip(0,y-.44f,deck.localScale.x,.09f,seam);
                // 道路をまたぐ部分には柱がないため、側板の分割線を追加する。
                if (v.parent.name.StartsWith("Railway near"))
                    for (int x = -22; x <= 22; x += 8)
                    {
                        Strip(x,y+.15f,.105f,1.3f,seam);
                        Strip(x+.16f,y+.39f,.19f,.82f,rain);
                    }
                foreach (Transform pier in v)
                {
                    if (pier.name != "Pier") continue;
                    float x = pier.localPosition.x;
                    Strip(x,y+.15f,.09f,1.3f,seam);
                    Strip(x-.13f,y+.32f,.14f,.96f,rain);
                    Strip(x+.1f,y+.51f,.065f,.58f,rain);
                }
            }
        }
        foreach (var pair in boxes)
        {
            var mesh = new Mesh();
            mesh.CombineMeshes(pair.Value.ToArray());
            Put(mesh,pair.Key,"Finish_"+pair.Key.name);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException("GameRoom save failed");
        Debug.Log("Roomies views saved");
    }

    static void ShopShadows(MeshRenderer[] renderers, System.Action<Mesh,Material,string> put)
    {
        string[] names = { "Gondola snacks", "Gondola cups", "Drink cooler", "Counter", "Side counter", "Bread shelf", "Open chiller", "Ice freezer" };
        var mesh = new Mesh();
        var points = new List<Vector3>(); var colors = new List<Color>(); var tris = new List<int>();
        foreach (var r in renderers.Where(r => names.Contains(r.name) && r.transform.parent && r.transform.parent.name == "Visual" && r.sharedMaterial.name == "casino_atlas"))
        {
            var b = r.bounds;
            int start = points.Count;
            foreach (float size in new[]{-.075f,.015f,.155f})
                foreach (var dir in new[]{new Vector2(-1,-1),new Vector2(-1,1),new Vector2(1,1),new Vector2(1,-1)})
                {
                    points.Add(new Vector3(b.center.x + dir.x*(b.extents.x+size),.123f,b.center.z+dir.y*(b.extents.z+size)));
                    colors.Add(new Color(.07f,.045f,.035f,size < 0 ? .52f : size < .1f ? .26f : 0));
                }
            for (int i = 0; i < 8; i++)
            {
                int a = start+i, b1 = i%4 == 3 ? a-3 : a+1;
                tris.AddRange(new[]{a,a+4,b1+4,a,b1+4,b1});
            }
        }
        mesh.SetVertices(points); mesh.SetTriangles(tris,0); mesh.SetColors(colors); mesh.RecalculateNormals();
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.SetFloat("_Surface",1); m.SetFloat("_ZWrite",0); m.SetFloat("_Cull",0);
        m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
        put(mesh,Save(m,"ShelfShade"),"ShelfContacts");
    }

    // 草は交差する板2枚で1束。元の区画のメッシュは保持する。
    static void TrimGrass(MeshRenderer[] renderers, List<Rect> paths)
    {
        foreach (var r in renderers.Where(r => r.sharedMaterial.name == "M_Grass_Tuft"))
        {
            var mf = r.GetComponent<MeshFilter>();
            var source = mf.sharedMesh;
            var v = source.vertices;
            var ids = source.triangles;
            var keep = new List<int>();
            for (int i = 0; i < ids.Length; i += 12)
            {
                var b = new Bounds(v[ids[i]],Vector3.zero);
                for (int j = i+1; j < Mathf.Min(i+12,ids.Length); j++) b.Encapsulate(v[ids[j]]);
                if (paths.Any(p => p.Overlaps(Rect.MinMaxRect(b.min.x,b.min.z,b.max.x,b.max.z)))) continue;
                for (int j = i; j < Mathf.Min(i+12,ids.Length); j++) keep.Add(ids[j]);
            }
            if (keep.Count == ids.Length) continue;
            var mesh = Object.Instantiate(source);
            mesh.SetTriangles(keep,0);
            mf.sharedMesh = Save(mesh,r.transform.parent.name + "_" + r.name);
            Record(mf);
        }
    }

    static void Bedding(Transform[] ts)
    {
        var beds = ts.Where(t => t.name == "Restyle" && t.Find("Duvet") && t.Find("Pillow")).OrderBy(t => t.position.z).ToArray();
        var pillow = Save(Cloth(true),"SoftPillow");
        var duvet = Save(Cloth(false),"DrapedCover");
        var blue = beds[0].Find("Duvet").GetComponent<Renderer>().sharedMaterial;
        var sage = Tint(blue,"SageCover",new Color(.37f,.52f,.51f));
        for (int i = 0; i < beds.Length; i++)
        {
            var bed = beds[i];
            var p = bed.Find("Pillow");
            p.localRotation = Quaternion.Euler(0,i%2 == 0 ? 7 : -8,0);
            Record(p);
            foreach (Transform piece in bed)
            {
                if (piece.name == "Pillow" || piece.name == "Duvet")
                {
                    var filter = piece.GetComponent<MeshFilter>();
                    filter.sharedMesh = piece.name == "Pillow" ? pillow : duvet;
                    Record(filter);
                }
                if (i%2 == 1 && piece.name.StartsWith("Duvet"))
                {
                    var r = piece.GetComponent<Renderer>();
                    r.sharedMaterial = sage;
                    Record(r);
                }
            }
        }
    }

    // 丸い断面を重ねて、枕の中央と掛け布団の足元の垂れを作る。
    static Mesh Cloth(bool pillow)
    {
        const int nx = 32, nz = 36;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var indices = new List<int>();
        for (int layer = 0; layer < 2; layer++)
        for (int j = 0; j <= nz; j++)
        for (int i = 0; i <= nx; i++)
        {
            float u = i/(float)nx, w = j/(float)nz, x = 2*u-1, z = 2*w-1;
            float puff = Mathf.Sqrt(Mathf.Max(0,(1-x*x)*(1-z*z)));
            float sign = layer == 0 ? 1 : -1;
            float end = Mathf.Clamp01((.12f-w)/.12f);
            v.Add(pillow
                ? new Vector3(.375f*x*(1-.1f*z*z),sign*(.01f+.103f*puff)-.007f,.206f*z*(1-.11f*x*x))
                : new Vector3(.559f*x,sign*(.02f+.043f*puff) - .085f*Mathf.Pow(x,8) - .145f*end*end + .007f*Mathf.Sin(14*x+z),
                    .665f*z-.01f+.045f*end*end));
            uv.Add(new Vector2(u,w));
            int a = v.Count-1;
            if (i == 0 || j == 0) continue;
            int b = a-nx-1;
            if (layer == 0) indices.AddRange(new[]{b-1,a-1,a,b-1,a,b});
            else indices.AddRange(new[]{b-1,a,a-1,b-1,b,a});
        }
        int offset = v.Count/2;
        void Edge(int a,int b) => indices.AddRange(new[]{a,b,b+offset,a,b+offset,a+offset});
        for (int i = 0; i < nx; i++) { Edge(i,i+1); Edge(offset-i-1,offset-i-2); }
        for (int j = 0; j < nz; j++)
        {
            int a = j*(nx+1);
            Edge(a+nx+1,a); Edge(a+nx,a+2*nx+1);
        }
        var mesh = new Mesh();
        mesh.SetVertices(v); mesh.SetUVs(0,uv); mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals(); mesh.RecalculateTangents();
        return mesh;
    }
}
