#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>ワールド座標の三角形を格子で絞って、近接・平行・投影重複を調べる。</summary>
public static class FindCoplanarFaces
{
    const float Gap = .003f, Dot = .999f;
    static float cellSize = 4f;
    const int MaxCellsPerTriangle = 256, MaxPerCell = 1000;
    const string Csv = @"D:\Bonchan\Roomies_save_reports\fix_plan_20261208\zfight.csv";
    struct Face { public Vector3 a,b,c,n,min,max; public int renderer, tri; }
    struct Pair { public int count; public float gap; public Vector3 position; }
    static readonly Dictionary<Vector3Int,List<int>> grid = new();
    static readonly List<Face> faces = new();
    static readonly Dictionary<(int,int),Pair> pairs = new();
    static readonly HashSet<int> candidates = new();
    static readonly HashSet<Vector3Int> saturated = new();
    static string[] paths;
    static Bounds? area;
    static string targetCsv = Csv;
    static int skippedMeshes, skippedLarge, saturatedFaces;

    [MenuItem("Roomies/Debug/Find Coplanar Faces")]
    public static void RunOpenScene() { area=null; cellSize=4f; targetCsv=Csv; Scan(SceneManager.GetActiveScene()); }
    public static void RunBatch() { area=null; cellSize=4f; targetCsv=Csv; Scan(EditorSceneManager.OpenScene("Assets/_Scenes/GameRoom.unity")); }
    public static void RunByBuildings()
    {
        var scene=EditorSceneManager.OpenScene("Assets/_Scenes/GameRoom.unity");
        var locations=new[] {
            ("police", new Bounds(new Vector3(6.625f,2.5f,17.925f),new Vector3(12.8f,9f,11f))),
            ("house", new Bounds(new Vector3(17.9f,4f,18.7f),new Vector3(11f,9f,11f))),
            ("store", new Bounds(new Vector3(26.1f,2.5f,-13.7f),new Vector3(16f,6f,11f))),
            ("casino", new Bounds(new Vector3(7.8f,7f,-13.7f),new Vector3(19f,15f,13f))),
            ("road", new Bounds(new Vector3(0,2,0),new Vector3(80f,4f,9f)))
        };
        string folder=Path.GetDirectoryName(Csv);
        var merged=new StringBuilder("area,renderer_a,renderer_b,pairs,min_gap_m,x,y,z\n");
        foreach(var location in locations)
        {
            area=location.Item2; cellSize=2f; targetCsv=Path.Combine(folder,"zfight_"+location.Item1+".csv");
            Debug.Log("[Coplanar] AREA "+location.Item1); Scan(scene);
            foreach(var line in File.ReadLines(targetCsv).Skip(1)) merged.AppendLine(location.Item1+","+line);
        }
        File.WriteAllText(Path.Combine(folder,"zfight_buildings.csv"),merged.ToString(),new UTF8Encoding(false));
        area=null; cellSize=4f; targetCsv=Csv;
    }
    static void Scan(Scene scene)
    {
        grid.Clear(); faces.Clear(); pairs.Clear(); saturated.Clear(); skippedMeshes=skippedLarge=saturatedFaces=0;
        var renderers=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).Where(r=>r.enabled && r.gameObject.activeInHierarchy && (!area.HasValue || r.bounds.Intersects(area.Value))).ToArray();
        paths=renderers.Select(r=>PathOf(r.transform)).ToArray();
        for(int r=0;r<renderers.Length;r++)
        {
            if (r % 250 == 0) Debug.Log($"[Coplanar] renderer {r}/{renderers.Length}, triangles {faces.Count}");
            var filter=renderers[r].GetComponent<MeshFilter>(); if(filter==null || filter.sharedMesh==null) continue;
            var mesh=filter.sharedMesh;
            try
            {
                var v=mesh.vertices; var m=filter.transform.localToWorldMatrix;
                for(int i=0;i<v.Length;i++) v[i]=m.MultiplyPoint3x4(v[i]);
                for(int sub=0;sub<mesh.subMeshCount;sub++)
                {
                    if(mesh.GetTopology(sub)!=MeshTopology.Triangles) continue;
                    var tri=mesh.GetTriangles(sub);
                    for(int i=0;i+2<tri.Length;i+=3) Add(v[tri[i]],v[tri[i+1]],v[tri[i+2]],r,i/3);
                }
            }
            catch(Exception e) { skippedMeshes++; Debug.LogWarning("[Coplanar] skip "+paths[r]+": "+e.Message); }
        }
        var output=new StringBuilder("renderer_a,renderer_b,pairs,min_gap_m,x,y,z\n");
        foreach(var entry in pairs.OrderBy(e=>e.Value.gap).ThenByDescending(e=>e.Value.count))
        {
            var p=entry.Value;
            output.AppendLine($"{Quote(paths[entry.Key.Item1])},{Quote(paths[entry.Key.Item2])},{p.count},{p.gap.ToString("F6",System.Globalization.CultureInfo.InvariantCulture)},{p.position.x.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)},{p.position.y.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)},{p.position.z.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)}");
        }
        File.WriteAllText(targetCsv,output.ToString(),new UTF8Encoding(false));
        File.WriteAllText(Path.ChangeExtension(targetCsv,".status.txt"),$"renderers={renderers.Length}\ntriangles_indexed={faces.Count}\npairs={pairs.Count}\nunreadable_meshes={skippedMeshes}\nlarge_triangles_skipped={skippedLarge}\nsaturated_cells={saturated.Count}\nsaturated_face_insertions={saturatedFaces}\n");
        Debug.Log($"[Coplanar] {pairs.Count} renderer pairs; {faces.Count} triangles; unreadable {skippedMeshes}; large skipped {skippedLarge}; saturated cells {saturated.Count}; {Csv}");
    }
    static void Add(Vector3 a,Vector3 b,Vector3 c,int renderer,int tri)
    {
        Vector3 cross=Vector3.Cross(b-a,c-a); if(cross.sqrMagnitude<1e-12f) return;
        var f=new Face {a=a,b=b,c=c,n=cross.normalized,renderer=renderer,tri=tri,min=Vector3.Min(a,Vector3.Min(b,c)),max=Vector3.Max(a,Vector3.Max(b,c))};
        if(area.HasValue && !area.Value.Intersects(new Bounds((f.min+f.max)*.5f, f.max-f.min+Vector3.one*Gap*2f))) return;
        Vector3 low=area.HasValue?Vector3.Max(f.min,area.Value.min):f.min;
        Vector3 high=area.HasValue?Vector3.Min(f.max,area.Value.max):f.max;
        Vector3Int lo=Key(low-Vector3.one*Gap), hi=Key(high+Vector3.one*Gap);
        long cells=(long)(hi.x-lo.x+1)*(hi.y-lo.y+1)*(hi.z-lo.z+1);
        if(cells>MaxCellsPerTriangle){skippedLarge++;return;}
        candidates.Clear();
        for(int x=lo.x;x<=hi.x;x++) for(int y=lo.y;y<=hi.y;y++) for(int z=lo.z;z<=hi.z;z++)
            if(grid.TryGetValue(new Vector3Int(x,y,z),out var list)) foreach(int index in list) candidates.Add(index);
        foreach(int index in candidates)
        {
            var g=faces[index]; if(!OverlapBounds(f,g) || Mathf.Abs(Vector3.Dot(f.n,g.n))<Dot) continue;
            float d=Mathf.Max(Mathf.Abs(Vector3.Dot(f.n,g.a-f.a)),Mathf.Max(Mathf.Abs(Vector3.Dot(f.n,g.b-f.a)),Mathf.Abs(Vector3.Dot(f.n,g.c-f.a))));
            if(d>Gap || !OverlapProjected(f,g)) continue;
            var key=f.renderer<=g.renderer ? (f.renderer,g.renderer) : (g.renderer,f.renderer);
            pairs.TryGetValue(key,out var p); p.count++; if(p.count==1 || d<p.gap){p.gap=d;p.position=(f.a+f.b+f.c+g.a+g.b+g.c)/6f;} pairs[key]=p;
        }
        int id=faces.Count; faces.Add(f);
        for(int x=lo.x;x<=hi.x;x++) for(int y=lo.y;y<=hi.y;y++) for(int z=lo.z;z<=hi.z;z++)
        {
            var key=new Vector3Int(x,y,z); if(!grid.TryGetValue(key,out var list)) grid[key]=list=new List<int>();
            if(list.Count<MaxPerCell) list.Add(id); else {saturated.Add(key);saturatedFaces++;}
        }
    }
    static bool OverlapBounds(Face a,Face b)=>a.min.x<=b.max.x+Gap && b.min.x<=a.max.x+Gap && a.min.y<=b.max.y+Gap && b.min.y<=a.max.y+Gap && a.min.z<=b.max.z+Gap && b.min.z<=a.max.z+Gap;
    static bool OverlapProjected(Face a,Face b)
    {
        Vector3 axis=Mathf.Abs(a.n.y)<.9f?Vector3.up:Vector3.right;
        Vector3 u=Vector3.Cross(a.n,axis).normalized, v=Vector3.Cross(a.n,u);
        Vector2 P(Vector3 q)=>new(Vector3.Dot(q,u),Vector3.Dot(q,v));
        var x=new[]{P(a.a),P(a.b),P(a.c)}; var y=new[]{P(b.a),P(b.b),P(b.c)};
        for(int side=0;side<2;side++) { var t=side==0?x:y; for(int i=0;i<3;i++) { var e=t[(i+1)%3]-t[i]; var n=new Vector2(-e.y,e.x).normalized; if(n.sqrMagnitude<.5f) continue; float amin=float.PositiveInfinity,amax=float.NegativeInfinity,bmin=amin,bmax=amax; for(int k=0;k<3;k++){float ap=Vector2.Dot(x[k],n),bp=Vector2.Dot(y[k],n);amin=Mathf.Min(amin,ap);amax=Mathf.Max(amax,ap);bmin=Mathf.Min(bmin,bp);bmax=Mathf.Max(bmax,bp);} if(Mathf.Min(amax,bmax)-Mathf.Max(amin,bmin)<=.0001f) return false; } }
        return true;
    }
    static Vector3Int Key(Vector3 p)=>new(Mathf.FloorToInt(p.x/cellSize),Mathf.FloorToInt(p.y/cellSize),Mathf.FloorToInt(p.z/cellSize));
    static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
    static string Quote(string s)=>"\""+s.Replace("\"","\"\"")+"\"";
}
#endif
