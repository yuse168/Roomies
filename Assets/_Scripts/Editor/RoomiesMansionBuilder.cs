#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Only runs when the user invokes a menu. Never edits scene YAML.</summary>
internal static class RoomiesMansionBuilder
{
    private const string Folder = "Assets/_Prefabs/Mansion";
    private const string ScenePath = "Assets/_Scenes/MansionJob.unity";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/MPLUSU-Black SDF.asset";
    private static readonly Vector3 MapOrigin = new(1000, 0, 1000);
    private static bool CanBuild => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Roomies/Mansion/1 Create Mansion Scene")]
    private static void CreateScene()
    {
        if (!CanBuild) return;
        EnsureFolder();
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            RegisterScene();
            Debug.Log("[Mansion] 館は作成済みです。手直しを保護するため作り直していません。");
            return;
        }
        var previousScene = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var root = new GameObject("Mansion_Placeholder");
        root.transform.position = MapOrigin;
        var map = root.AddComponent<MansionJobMap>();
        var environment = Child(root.transform, "Visual/Placeholder");
        Box(environment, "Outside", new(0,-.25f,0), new(36,.5f,42));
        Box(environment, "House floor", new(0,.05f,4), new(20,.2f,22));
        Box(environment, "Back wall", new(0,2,15), new(20,4,.25f));
        Box(environment, "West wall", new(-10,2,4), new(.25f,4,22));
        Box(environment, "East wall", new(10,2,4), new(.25f,4,22));
        Box(environment, "Front left", new(-6,2,-7), new(8,4,.25f));
        Box(environment, "Front right", new(6,2,-7), new(8,4,.25f));
        // Central corridor, two side rooms on each side, four open doorways.
        foreach (float x in new[] {-2.5f,2.5f})
            foreach (float z in new[] {-5f,2.5f,11f})
                Box(environment, "Corridor wall", new(x,2,z), new(.2f,4,z == 2.5f ? 6 : 4));
        foreach (float x in new[] {-6.25f,6.25f})
            Box(environment, "Room divider", new(x,2,4), new(7.5f,4,.2f));
        // Boundary keeps players away from the edge of the placeholder floor.
        Box(environment, "Boundary west", new(-18,1.5f,0),new(.3f,3,42));
        Box(environment, "Boundary east", new(18,1.5f,0),new(.3f,3,42));
        Box(environment, "Boundary back", new(0,1.5f,21),new(36,3,.3f));
        Box(environment, "Boundary front", new(0,1.5f,-21),new(36,3,.3f));
        var entry = Child(root.transform,"Anchor_Entry"); entry.localPosition = new(0,.3f,-10);
        var exit = PlaceBell(root.transform, new(4,0,-12));
        var bed = BuildTruck(root.transform);
        var bin = new GameObject("TrashBin", typeof(BoxCollider), typeof(MansionTrashBin));
        bin.transform.SetParent(root.transform,false); bin.transform.localPosition=new(-5,.8f,-12);
        var binCollider=bin.GetComponent<BoxCollider>(); binCollider.size=new(2,1.6f,2); binCollider.isTrigger=true;
        var binVisual=Child(bin.transform,"Visual/Placeholder");
        Box(binVisual,"Bin floor",new(0,-.7f,0),new(2,.2f,2));
        Box(binVisual,"Bin back",new(0,0,1),new(2,1.6f,.15f));
        Label(bin.transform,"Anchor_Sign",new(0,1.7f,0),"ゴミ捨て場\nゴミを入れて離す",2);
        SaveInstance(bin, Folder+"/TrashBin.prefab");
        var treasures = new List<DeliveryItem>(); var trash = new List<DeliveryItem>();
        string[] names={"壺","皿","絵","置物","ゴミ"};
        int[] prices={300,150,450,600,0};
        var prefabs=new GameObject[5];
        for(int i=0;i<5;i++) prefabs[i]=BuildItem(i,names[i],prices[i]);
        for(int room=0;room<4;room++)
        {
            float x=room%2==0 ? -6 : 6, z=room<2 ? -1 : 9;
            for(int kind=0;kind<5;kind++)
            {
                var item=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[kind],scene);
                item.transform.SetParent(root.transform,false);
                item.transform.localPosition=new(x+(kind%3-1)*1.4f,.8f,z+(kind/3)*2);
                treasures.Add(item.GetComponent<DeliveryItem>());
                if(kind==4) trash.Add(item.GetComponent<DeliveryItem>());
            }
        }
        var so=new SerializedObject(map);
        so.FindProperty("entry").objectReferenceValue=entry;
        so.FindProperty("exit").objectReferenceValue=exit.transform;
        so.FindProperty("truckBed").objectReferenceValue=bed;
        SetArray(so,"items",treasures); SetArray(so,"trash",trash);
        so.ApplyModifiedPropertiesWithoutUndo();
        // A prefab with a non-networked root may contain scene NetworkObjects.
        SaveInstance(root,Folder+"/MansionMap.prefab");
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorSceneManager.CloseScene(scene,true);
        if (previousScene.IsValid() && previousScene.isLoaded) SceneManager.SetActiveScene(previousScene);
        RegisterScene();
        Debug.Log("[Mansion] 仮の館を保存しました。GameRoom をアクティブにして 2 を実行してください。");
    }

    [MenuItem("Roomies/Mansion/2 Place Job Flyer In Open Scene")]
    private static void PlaceFlyer()
    {
        if(!CanBuild) return;
        var scene=SceneManager.GetActiveScene();
        if(scene.name!="GameRoom") {Debug.LogError("GameRoom を開いてアクティブにしてください。");return;}
        EnsureFolder();
        var existing=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MansionJob>(true)).FirstOrDefault();
        if(existing!=null) {Selection.activeGameObject=existing.gameObject;Debug.Log("[Mansion] 入口は配置済みです。位置をそのまま残します。");return;}
        var root=new GameObject("MansionJobFlyer",typeof(NetworkObject),typeof(BoxCollider),typeof(MansionJob));
        root.GetComponent<BoxCollider>().center=new(0,1.1f,0); root.GetComponent<BoxCollider>().size=new(1,2.2f,.4f);
        var visual=Child(root.transform,"Visual/Placeholder");
        Box(visual,"Post",new(0,.7f,0),new(.15f,1.4f,.15f),false);
        Box(visual,"Flyer",new(0,1.6f,0),new(1,1.1f,.1f),false);
        Label(root.transform,"Anchor_Sign",new(0,1.65f,-.08f),"怪しい館\n片付けバイト\n全員で参加",2.2f);
        var back=Child(root.transform,"Anchor_Return");back.localPosition=new(0,.2f,-2);
        var so=new SerializedObject(root.GetComponent<MansionJob>());
        so.FindProperty("returnAnchor").objectReferenceValue=back;so.ApplyModifiedPropertiesWithoutUndo();
        // Place beside the first house spawn; later adjustments remain editable.
        var spawn=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<SpawnPoint>(true)).OrderBy(p=>p.name).FirstOrDefault();
        root.transform.position=spawn!=null ? spawn.transform.position+new Vector3(2,0,2) : new Vector3(-3,0,-3);
        SaveInstance(root,Folder+"/JobFlyer.prefab");
        Undo.RegisterCreatedObjectUndo(root,"Place mansion flyer");
        Selection.activeGameObject=root; EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[Mansion] 家のスポーン位置のそばに入口を配置しました。場所を確認し GameRoom を保存してください。");
    }

    [MenuItem("Roomies/Mansion/3 Build Status In Open UI Scene")]
    private static void BuildUI()
    {
        if(!CanBuild) return;
        var refs=Object.FindObjectsByType<GameUIRefs>(FindObjectsInactive.Include).FirstOrDefault(r=>r.gameObject.scene.name=="GameRoomUI");
        if(refs==null){Debug.LogError("GameRoomUI を追加で開いてから実行してください。");return;}
        var existing=refs.GetComponentInChildren<MansionJobUI>(true);
        if(existing!=null){Selection.activeGameObject=existing.gameObject;return;}
        var go=new GameObject("MansionJobUI",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(MansionJobUI));
        SceneManager.MoveGameObjectToScene(go,refs.gameObject.scene);
        go.transform.SetParent(refs.transform,false);
        var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=15;
        var scaler=go.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new(1920,1080);
        var textGo=new GameObject("Status",typeof(RectTransform),typeof(TextMeshProUGUI));textGo.transform.SetParent(go.transform,false);
        var text=textGo.GetComponent<TextMeshProUGUI>();text.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        text.fontSize=25;text.alignment=TextAlignmentOptions.TopLeft;text.raycastTarget=false;text.text="片付けバイト 0/4";
        var rect=text.rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new(0,1);rect.anchoredPosition=new(30,-170);rect.sizeDelta=new(850,110);
        var uiSO=new SerializedObject(go.GetComponent<MansionJobUI>());uiSO.FindProperty("status").objectReferenceValue=text;uiSO.ApplyModifiedPropertiesWithoutUndo();
        var refsSO=new SerializedObject(refs);refsSO.FindProperty("mansionJobUI").objectReferenceValue=go.GetComponent<MansionJobUI>();refsSO.ApplyModifiedPropertiesWithoutUndo();
        Undo.RegisterCreatedObjectUndo(go,"Build mansion UI");EditorSceneManager.MarkSceneDirty(refs.gameObject.scene);
        Selection.activeGameObject=go;Debug.Log("[Mansion] 全員向けの人数・制限時間・積荷の表示を置きました。GameRoomUI を保存してください。");
    }

    private static GameObject BuildItem(int kind,string title,int price)
    {
        string path=Folder+"/Item_"+kind+".prefab";
        var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing;
        var go=new GameObject(title,typeof(NetworkObject),typeof(Rigidbody),typeof(BoxCollider),typeof(CarryableObject),typeof(DeliveryItem),typeof(NetworkTransform),typeof(NetworkRigidbody));
        var collider=go.GetComponent<BoxCollider>();collider.center=new(0,.3f,0);collider.size=new(.65f,.6f,.65f);
        var carry=go.GetComponent<CarryableObject>();carry.rb=go.GetComponent<Rigidbody>();carry.objectCollider=collider;
        carry.weightLevel=kind==3 ? 3 : 1;
        var v=Child(go.transform,"Visual/Placeholder");
        if(kind==0) Shape(v,PrimitiveType.Sphere,"Vase",new(0,.3f,0),new(.55f,.65f,.55f));
        else if(kind==1) Shape(v,PrimitiveType.Cylinder,"Plate",new(0,.12f,0),new(.65f,.08f,.65f));
        else if(kind==2) Box(v,"Painting",new(0,.35f,0),new(.8f,.7f,.08f),false);
        else if(kind==3){Shape(v,PrimitiveType.Capsule,"Statue",new(0,.35f,0),new(.35f,.35f,.35f));Box(v,"Plinth",new(0,.05f,0),new(.55f,.1f,.55f),false);}
        else Shape(v,PrimitiveType.Sphere,"Trash bag",new(0,.3f,0),new(.65f,.6f,.65f));
        var tag=Label(go.transform,"Anchor_PriceTag",new(0,1,0),title+" ¥"+price,2.5f);
        var so=new SerializedObject(go.GetComponent<DeliveryItem>());
        so.FindProperty("priceLabel").objectReferenceValue=tag;
        so.FindProperty("useCustomValue").boolValue=true;so.FindProperty("customValue").intValue=price;
        so.ApplyModifiedPropertiesWithoutUndo();
        var result=PrefabUtility.SaveAsPrefabAsset(go,path);Object.DestroyImmediate(go);return result;
    }
    private static GameObject PlaceBell(Transform parent,Vector3 p)
    {
        var go=new GameObject("ReturnBell",typeof(NetworkObject),typeof(BoxCollider),typeof(MansionReturnBell));
        go.transform.SetParent(parent,false);go.transform.localPosition=p;
        var c=go.GetComponent<BoxCollider>();c.center=new(0,1,0);c.size=new(1,2,1);
        Box(Child(go.transform,"Visual/Placeholder"),"Return post",new(0,.7f,0),new(.25f,1.4f,.25f),false);
        Label(go.transform,"Anchor_Sign",new(0,2,0),"帰る\n全員が押すと帰宅",2);
        SaveInstance(go,Folder+"/ReturnBell.prefab");return go;
    }
    private static BoxCollider BuildTruck(Transform parent)
    {
        var go=new GameObject("MansionTruck",typeof(BoxCollider));go.transform.SetParent(parent,false);go.transform.localPosition=new(8,0,-14);
        var bed=go.GetComponent<BoxCollider>();bed.isTrigger=true;bed.center=new(0,1.5f,0);bed.size=new(3,2,4);
        var v=Child(go.transform,"Visual/Placeholder");
        Box(v,"Bed",new(0,.45f,0),new(3,.3f,4));
        Box(v,"Cab",new(0,1,-3),new(3,2,2));
        Box(v,"Left",new(-1.5f,1,0),new(.15f,1,4));Box(v,"Right",new(1.5f,1,0),new(.15f,1,4));
        Box(v,"Ramp",new(0,.2f,3),new(3,.4f,2));
        Label(go.transform,"Anchor_Sign",new(0,3,0),"お宝は荷台に置く\n手に持った物は精算されません",2);
        SaveInstance(go,Folder+"/MansionTruck.prefab");return bed;
    }
    private static Transform Child(Transform parent,string path)
    {
        foreach(var name in path.Split('/')) {var go=new GameObject(name);go.transform.SetParent(parent,false);parent=go.transform;}return parent;
    }
    private static GameObject Box(Transform parent,string name,Vector3 p,Vector3 scale,bool collision=true)
    {var go=Shape(parent,PrimitiveType.Cube,name,p,scale,!collision);return go;}
    private static GameObject Shape(Transform parent,PrimitiveType type,string name,Vector3 p,Vector3 scale,bool removeCollider=true)
    {
        var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localScale=scale;
        if(removeCollider)Object.DestroyImmediate(go.GetComponent<Collider>());return go;
    }
    private static TextMeshPro Label(Transform parent,string anchor,Vector3 p,string message,float size)
    {
        var t=Child(parent,anchor);t.localPosition=p;
        var go=new GameObject("Text",typeof(RectTransform),typeof(TextMeshPro));go.transform.SetParent(t,false);
        var text=go.GetComponent<TextMeshPro>();text.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);text.text=message;text.fontSize=size;text.alignment=TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta=new(5,2);return text;
    }
    private static void SaveInstance(GameObject go,string path)
    {PrefabUtility.SaveAsPrefabAssetAndConnect(go,path,InteractionMode.UserAction);}
    private static void SetArray(SerializedObject so,string name,List<DeliveryItem> items)
    {var p=so.FindProperty(name);p.arraySize=items.Count;for(int i=0;i<items.Count;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=items[i];}
    private static void EnsureFolder()
    {if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/_Prefabs","Mansion");}
    private static void RegisterScene()
    {
        var scenes=EditorBuildSettings.scenes.ToList();var current=scenes.FirstOrDefault(s=>s.path==ScenePath);
        if(current==null)scenes.Add(new EditorBuildSettingsScene(ScenePath,true));else current.enabled=true;
        EditorBuildSettings.scenes=scenes.ToArray();
    }
}
#endif