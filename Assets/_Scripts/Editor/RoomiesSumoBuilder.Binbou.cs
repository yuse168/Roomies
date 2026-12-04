#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;
using Kit = RoomiesRestyleKit;

/// <summary>
/// 貧乏神の見た目（Roomies のキャラと同じ「つるっとした豆の体＋点の目」を、和風のおばけにした物）。
/// 高さは 0.75m くらい。ルートは足元（宙に浮くので、ルートの下に何も無い）、正面は +Z。
/// 形と色は Codex の設定画 B1（ArtSource/Story/README.md）に合わせた：灰紫の豆の体・点の目・にやっとした口・ひたいのこぶ・白い毛・継ぎはぎの着物・縄の帯・破れたうちわ。
/// </summary>
internal static partial class RoomiesSumoBuilder
{
    static Transform BuildBinbou(Transform parent)
    {
        var root = new GameObject("Binbou").transform;
        root.SetParent(parent, false);
        root.localPosition = new Vector3(0, 3f, 0);
        var visual = Kit.Group(root, "Visual");

        Material skin = Kit.Mat("binbou_skin", "8E86A0", .25f), robe = Kit.Mat("binbou_robe", "6F6A73", .08f),
            patch = Kit.Mat("binbou_patch", "8A7A62", .08f), ink = Kit.Mat("binbou_ink", "16141A", .3f),
            teeth = Kit.Mat("binbou_teeth", "EDE6D6", .3f), hair = Kit.Mat("binbou_hair", "E6E3EE", .1f),
            fan = Kit.Mat("binbou_fan", "D9CFAE", .05f, doubleSided: true), stick = Kit.Mat("binbou_fan_stick", "6B4B32", .2f),
            aura = Kit.Mat("binbou_aura", "7B4FB8", 0f, emission: "8A55E0", emissionPower: 1.2f, alpha: .22f);

        // 体：豆の形（下が細く、頭が丸い）
        Kit.Lathe(visual, "Body", "binbou_body", new[]
        {
            new Vector2(0, 0), new Vector2(.12f, .02f), new Vector2(.2f, .1f), new Vector2(.23f, .25f), new Vector2(.24f, .42f),
            new Vector2(.22f, .56f), new Vector2(.17f, .66f), new Vector2(.09f, .72f), new Vector2(0, .74f),
        }, Vector3.zero, skin, default, 20);
        // ひたいのこぶ
        Kit.Ball(visual, "Bump", new Vector3(.05f, .66f, .14f), Vector3.one * .07f, skin);
        // 目（小さな黒い点）と、にやっとした口（歯が 2 本）
        foreach (float x in new[] { -.07f, .07f }) Kit.Ball(visual, "Eye", new Vector3(x, .52f, .21f), new Vector3(.035f, .045f, .02f), ink);
        var mouth = new Vector3[7];
        for (int i = 0; i < mouth.Length; i++)
        {
            float t = i / (mouth.Length - 1f) * 2f - 1f;
            mouth[i] = new Vector3(t * .08f, .44f - (1f - t * t) * .025f + t * .012f, .218f - t * t * .01f);
        }
        Kit.Tube(visual, "Grin", "binbou_grin", mouth, .009f, ink, false, default, default, false);
        foreach (float x in new[] { -.02f, .015f }) Kit.Box(visual, "Tooth", new Vector3(x, .427f, .215f), new Vector3(.018f, .02f, .01f), teeth, default, false);
        // 頭のてっぺんの白い毛（ひょろっと）
        // 設定画 B1：頭のてっぺんから、白い毛がふわっと何本か
        for (int i = 0; i < 6; i++)
        {
            float a = (i * 60f + 15f) * Mathf.Deg2Rad, lean = .05f + (i % 2) * .03f;
            Kit.Tube(visual, "Hair", "binbou_hair_" + i, new[]
            {
                new Vector3(0, .72f, 0),
                new Vector3(Mathf.Cos(a) * lean * .6f, .8f, Mathf.Sin(a) * lean * .6f),
                new Vector3(Mathf.Cos(a) * lean * 1.4f, .86f - (i % 3) * .02f, Mathf.Sin(a) * lean * 1.4f),
                new Vector3(Mathf.Cos(a) * lean * 2.2f, .84f - (i % 3) * .04f, Mathf.Sin(a) * lean * 2.2f),
            }, .009f, hair);
        }

        // ぼろの着物：肩から下を包む、すそが広がった筒。継ぎはぎ 2 つ
        Kit.Lathe(visual, "Robe", "binbou_robe", new[]
        {
            new Vector2(.27f, .02f), new Vector2(.255f, .1f), new Vector2(.25f, .25f), new Vector2(.245f, .36f), new Vector2(.22f, .4f),
        }, Vector3.zero, robe, default, 20);
        Kit.RBox(visual, "Patch", new Vector3(.12f, .2f, .22f), new Vector3(.09f, .08f, .02f), .01f, patch, new Vector3(0, 28, 8));
        Kit.RBox(visual, "Patch", new Vector3(-.17f, .12f, .17f), new Vector3(.07f, .07f, .02f), .01f, patch, new Vector3(0, -40, -12));
        // 縄の帯（設定画 B1：腰に縄を巻いて、前で結ぶ）
        var belt = new Vector3[17];
        for (int i = 0; i < belt.Length; i++) { float t = i * Mathf.PI * 2f / (belt.Length - 1); belt[i] = new Vector3(Mathf.Cos(t) * .255f, .2f, Mathf.Sin(t) * .255f); }
        var beltMat = Kit.Mat("binbou_belt", "C9B07A", .05f);
        Kit.Tube(visual, "Rope belt", "binbou_belt", belt, .016f, beltMat, true);
        Kit.Tube(visual, "Belt knot", "binbou_knot", new[] { new Vector3(-.03f, .2f, .26f), new Vector3(-.04f, .12f, .27f), new Vector3(-.02f, .06f, .265f) }, .014f, beltMat);
        // 襟（前で合わせる V の線）
        Kit.Tube(visual, "Collar", "binbou_collar", new[] { new Vector3(-.15f, .4f, .17f), new Vector3(0, .26f, .245f), new Vector3(.13f, .4f, .18f) }, .012f, patch);
        // 短い腕と、破れたうちわ
        foreach (float s in new[] { -1f, 1f })
            Kit.Ball(visual, "Arm", new Vector3(s * .26f, .3f, .05f), new Vector3(.08f, .13f, .08f), skin, new Vector3(0, 0, s * 25f));
        var fanRoot = Kit.Group(visual, "Fan", new Vector3(.3f, .38f, .08f));
        fanRoot.localEulerAngles = new Vector3(-10, -20, -25);
        Kit.Cyl(fanRoot, "Fan stick", new Vector3(0, .0f, 0), .015f, .16f, stick);
        Kit.RBox(fanRoot, "Fan paper", new Vector3(0, .16f, 0), new Vector3(.16f, .15f, .006f), .03f, fan);
        Kit.Box(fanRoot, "Fan tear", new Vector3(.04f, .2f, 0), new Vector3(.03f, .06f, .008f), ink, new Vector3(0, 0, 20), false);

        // うすい紫のもや（光る、透ける。影は落とさない）
        var mist = Kit.Ball(visual, "Aura", new Vector3(0, .36f, 0), new Vector3(.75f, .85f, .75f), aura);
        mist.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var glow = Kit.Lamp(root, "Binbou glow", new Vector3(0, .4f, 0), new Color(.62f, .42f, 1f), 1.2f, 3.5f);
        glow.renderMode = LightRenderMode.ForceVertex;
        return root;
    }
}
#endif
