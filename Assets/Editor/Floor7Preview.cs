using System.Linq;
using System.IO;
using SeventhFloor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Memotret denah dan tiap ruangan ke folder Library/Floor7Preview untuk diperiksa tanpa bermain.</summary>
public static class Floor7Preview
{
    const string OutputDir = "Library/Floor7Preview";

    [MenuItem("Floor7/3. Foto Lantai")]
    public static void Capture()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(OutputDir);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.125f, 0.118f, 0.11f);
        RenderSettings.reflectionIntensity = 0.06f;

        var cam = new GameObject("Kamera Foto").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Floor7/Lantai7.prefab");

        for (int seed = 1; seed <= 3; seed++)
        {
            var builder = Object.Instantiate(prefab).GetComponent<FloorBuilder>();
            builder.Build(seed, seed);

            RenderSettings.ambientLight = Color.white * 0.7f;
            cam.orthographic = true;
            cam.orthographicSize = 27;
            cam.farClipPlane = 100;
            cam.transform.SetPositionAndRotation(new Vector3(0, 50, 0), Quaternion.Euler(90, 0, 0));
            Shoot(cam, $"denah-{seed}", 1000, 1000);
            RenderSettings.ambientLight = new Color(0.125f, 0.118f, 0.11f);

            if (seed == 1)
            {
                cam.orthographic = false;
                cam.fieldOfView = 75;
                cam.nearClipPlane = 0.05f;
                foreach (var room in builder.Layout.Rooms)
                {
                    var center = builder.Layout.AreaCenter(room.Area);
                    var half = new Vector3(room.Area.width, 0, room.Area.height) * (FloorLayout.CellSize * 0.5f) - new Vector3(0.6f, 0, 0.6f);
                    PlaceAndLook(cam, center + new Vector3(half.x, 1.6f, -half.z), center + Vector3.up * 0.8f);
                    Shoot(cam, $"ruang-{room.Type}-a", 960, 540);
                    PlaceAndLook(cam, center + new Vector3(-half.x, 1.6f, half.z * 0.3f), center + new Vector3(half.x, 0.8f, -half.z * 0.3f));
                    Shoot(cam, $"ruang-{room.Type}-b", 960, 540);
                }
                cam.transform.SetPositionAndRotation(builder.PlayerSpawn + Vector3.up * 1.6f, builder.PlayerSpawnRotation);
                Shoot(cam, "mulai", 960, 540);
                cam.transform.rotation = builder.PlayerSpawnRotation * Quaternion.Euler(0, 180, 0);
                cam.transform.position -= cam.transform.forward * 1.2f;
                Shoot(cam, "lift", 960, 540);
                CaptureCurse(cam, builder);
            }
            if (seed == 1) CaptureCorridors(cam, builder);
            Object.DestroyImmediate(builder.gameObject);
        }
        Debug.Log($"Floor7: foto disimpan di {Path.GetFullPath(OutputDir)}");
    }

    /// <summary>Tiap gerakan kamera cutscene di akhir gerakannya, tanpa menjalankan ceritanya.</summary>
    [MenuItem("Floor7/7. Foto Adegan")]
    public static void CaptureScenes()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(OutputDir);
        void Take(CutsceneDirector d, string shot, string file, bool start = false)
        {
            var m = d.shots.First(s => s.name == shot);
            d.view.transform.SetPositionAndRotation(start ? m.from : m.to, start ? m.fromLook : m.toLook);
            d.view.fieldOfView = m.fov;
            d.screen.gameObject.SetActive(false);
            Shoot(d.view, "set-" + file, 960, 540);
        }

        EditorSceneManager.OpenScene("Assets/Scenes/IntroCutscene.unity");
        var intro = Object.FindFirstObjectByType<IntroDirector>();
        intro.son.gameObject.SetActive(false);
        intro.motherShadow.gameObject.SetActive(false);
        intro.photoCrack.SetActive(false);
        intro.corridorSet.SetActive(false);
        Take(intro, "kamar", "01-kamar", true);
        Take(intro, "kamar", "02-kamar");
        Take(intro, "meja", "03-meja");
        intro.photo.SetPositionAndRotation(intro.photoFallen.position, intro.photoFallen.rotation);
        intro.photoCrack.SetActive(true);
        intro.floorLight.enabled = true;
        intro.sun.intensity *= 0.6f;
        Take(intro, "lantai", "04-lantai");
        intro.roomSet.SetActive(false);
        intro.corridorSet.SetActive(true);
        intro.hand.gameObject.SetActive(false);
        Take(intro, "lorong", "05-lorong", true);
        void Doors(LiftCabin c, float open)
        {
            c.leftDoor.localPosition += Vector3.left * (c.slideDistance * open);
            c.rightDoor.localPosition += Vector3.right * (c.slideDistance * open);
        }
        Doors(intro.cabin, 1f);
        Take(intro, "lorong", "06-lorong");
        intro.hand.gameObject.SetActive(true);
        intro.hand.SetPositionAndRotation(intro.handPress.position, intro.handPress.rotation);
        intro.cabin.Press(true);
        Take(intro, "tombol", "07-tombol");
        intro.hand.SetPositionAndRotation(intro.handAway.position, intro.handAway.rotation);
        Take(intro, "tombol", "08-tangan");
        intro.hand.gameObject.SetActive(false);
        Doors(intro.cabin, -0.8f);
        Take(intro, "lift", "09-lift");
        Doors(intro.cabin, -0.2f);
        Take(intro, "angka", "10-angka");

        EditorSceneManager.OpenScene("Assets/Scenes/OutroCutscene.unity");
        var interlude = Object.FindFirstObjectByType<InterludeDirector>();
        interlude.figure.gameObject.SetActive(false);
        Take(interlude, "pintu", "11-pintu");
        Shader.SetGlobalFloat("_F7Curse", 0.45f);
        Shader.SetGlobalFloat("_F7Cracks", 0.55f);
        interlude.figure.gameObject.SetActive(true);
        for (int i = 0; i < interlude.figureSteps.Length; i++)
        {
            interlude.figure.SetPositionAndRotation(interlude.figureSteps[i].position, interlude.figureSteps[i].rotation);
            Take(interlude, "sudut", $"1{i + 2}-sosok");
        }
        Shader.SetGlobalFloat("_F7Curse", 0f);
        Shader.SetGlobalFloat("_F7Cracks", 0f);

        EditorSceneManager.OpenScene("Assets/Scenes/EndingScene.unity");
        var ending = Object.FindFirstObjectByType<EndingDirector>();
        Doors(ending.cabin, 1f);
        Take(ending, "lift", "15-kamar-malam");
        void Look(Vector3 from, Vector3 to, string file)
        {
            PlaceAndLook(ending.view, from, to);
            Shoot(ending.view, "set-" + file, 960, 540);
        }
        var her = ending.mother.transform.position + Vector3.up * 0.5f;
        Look(new Vector3(0.95f, 1.58f, -2.0f), her, "16-malam");
        Look(new Vector3(0.0f, 1.58f, 0.1f), her, "17-malam");
        ending.mother.neck.Rotate(Vector3.up, ending.mother.turnAngle * 0.3f, Space.World);
        ending.mother.head.Rotate(Vector3.up, ending.mother.turnAngle * 0.7f, Space.World);
        Look(new Vector3(0.0f, 1.58f, 0.1f), her + Vector3.up * 0.2f, "18-menoleh");
        Debug.Log("Floor7: foto adegan selesai.");
    }

    public static void RebuildAndCaptureScenes()
    {
        Floor7Setup.SetupCutscenes();
        CaptureScenes();
    }

    static void CaptureCorridors(Camera cam, FloorBuilder builder)
    {
        int n = 0;
        foreach (var set in builder.GetComponentsInChildren<WallSet>().Where(s => s.name.Contains("Lorong")).Take(6))
        {
            var t = set.transform;
            PlaceAndLook(cam, t.position + t.forward * 2.6f + t.right * 1.3f + Vector3.up * 1.6f, t.position + Vector3.up * 0.7f);
            Shoot(cam, $"lorong-{++n}", 960, 540);
        }
    }

    /// <summary>Ruang keluarga, lorong, loker, dan pintu di keempat tahap kutukan.</summary>
    static void CaptureCurse(Camera cam, FloorBuilder builder)
    {
        var center = builder.Layout.AreaCenter(builder.Layout.Room(RoomType.RuangKeluarga).Area);
        var locker = Object.FindObjectsByType<Locker>(FindObjectsSortMode.InstanceID)[0].transform;
        var door = Object.FindObjectsByType<Door>(FindObjectsSortMode.InstanceID)[0].transform;
        for (int stage = 0; stage < 4; stage++)
        {
            Shader.SetGlobalFloat("_F7Curse", CurseDirector.Levels[stage]);
            int n = 0;
            foreach (var l in builder.GetComponentsInChildren<CurseLamp>())
            {
                bool fire = stage == 3 || stage == 2 && n++ % 2 == 0;
                l.electric.SetActive(!fire);
                l.fire.SetActive(fire);
                l.source.color = fire ? l.fireColor : new Color(1f, 0.82f, 0.6f);
                l.source.transform.localPosition = Vector3.up * (fire ? l.fireHeight : 2.85f);
            }
            foreach (var p in builder.GetComponentsInChildren<CurseProp>(true)) p.Apply(stage);
            foreach (var p in builder.GetComponentsInChildren<CursePhoto>(true)) p.Apply(stage);
            PlaceAndLook(cam, center + new Vector3(4.8f, 1.6f, -4.6f), center + new Vector3(-1f, 0.6f, 0.5f));
            Shoot(cam, $"kutukan-ruang-{stage}", 960, 540);
            PlaceAndLook(cam, locker.position + locker.forward * 2.4f + locker.right * 0.9f + Vector3.up * 1.6f, locker.position + Vector3.up);
            Shoot(cam, $"kutukan-loker-{stage}", 960, 540);
            PlaceAndLook(cam, door.position + door.forward * 2.6f + door.right * 0.7f + Vector3.up * 1.6f, door.position + Vector3.up * 1.1f);
            Shoot(cam, $"kutukan-pintu-{stage}", 960, 540);
        }
        Shader.SetGlobalFloat("_F7Curse", 0f);
    }

    public static void SetupAndAngel()
    {
        AssetDatabase.Refresh();
        Floor7Setup.SetupMainScene();
        Angel();
    }

    /// <summary>Ketiga pose Angel, badan penuh dan wajah.</summary>
    public static void Angel()
    {
        Directory.CreateDirectory(OutputDir);
        EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity");
        var angel = Object.FindFirstObjectByType<AngelAI>();
        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            if (root != angel.gameObject) root.SetActive(false);
        angel.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var cam = new GameObject("Kamera Foto").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.03f, 0.035f);
        cam.nearClipPlane = 0.03f;
        var key = new GameObject("Lampu").AddComponent<Light>();
        key.type = LightType.Spot;
        key.range = 8;
        key.spotAngle = 80;
        key.intensity = 14;
        key.shadows = LightShadows.Soft;
        foreach (var pose in new[] { "idle", "point", "attack" })
        {
            angel.visual.GantiPose(pose);
            cam.fieldOfView = 50;
            PlaceAndLook(cam, new Vector3(0.7f, 1.5f, 2.6f), new Vector3(0, 1.1f, 0));
            key.transform.position = new Vector3(-1.2f, 2.6f, 2f);
            key.transform.LookAt(new Vector3(0, 1.2f, 0));
            Shoot(cam, $"angel-{pose}-badan", 600, 700);
            var skin = angel.GetComponentsInChildren<SkinnedMeshRenderer>().First();
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            var top = baked.vertices.Select(v => skin.transform.TransformPoint(v)).Where(v => v.y > 1.8f && Mathf.Abs(v.x) < 0.12f && v.z > -0.12f).ToArray();
            var head = new Vector3(top.Average(v => v.x), 1.92f, top.Average(v => v.z));
            Debug.Log($"Floor7 pose {pose} kepala {head} depan {top.Max(v => v.z):F2} bahan {string.Join(",", skin.sharedMaterials.Select(m => m.name))}");
            cam.fieldOfView = 40;
            PlaceAndLook(cam, head + new Vector3(0.1f, 0, 0.9f), head);
            Shoot(cam, $"angel-{pose}-wajah", 700, 700);
        }
    }

    static void PlaceAndLook(Camera cam, Vector3 position, Vector3 target)
    {
        cam.transform.position = position;
        cam.transform.LookAt(target);
    }

    static void Shoot(Camera cam, string name, int width, int height)
    {
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        File.WriteAllBytes($"{OutputDir}/{name}.png", tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }
}
