using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Bukan tes: memotret isi perabot dan semua set untuk diperiksa dengan mata, ke Library/Floor7Preview.</summary>
[Explicit]
public class FotoPeriksa
{
    const string Dir = "Library/Floor7Preview";

    static IEnumerator Muat(int seed)
    {
        Directory.CreateDirectory(Dir);
        RunSession.NewGame(seed);
        Time.timeScale = 6f;
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return new WaitForSeconds(9f);
        Time.timeScale = 1f;
        AngelAI.Instance.StopHunt();
        yield return null;
    }

    /// <summary>Foto setiap laci, pintu, dan peti yang terbuka di Lobi, Gudang, dan lorong pada denah pemain.</summary>
    [UnityTest, Timeout(300000)]
    public IEnumerator FotoIsi()
    {
        yield return Muat(319398291);
        foreach (var f in Directory.GetFiles(Dir, "isi-*.png")) File.Delete(f);
        var pemain = GameObject.FindGameObjectWithTag("Player").transform;
        pemain.GetComponent<PlayerMovement>().enabled = false;
        pemain.GetComponent<CharacterController>().enabled = false;
        foreach (var kanvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) kanvas.enabled = false;
        var utama = Camera.main;
        var kam = new GameObject("Kamera Foto").AddComponent<Camera>();
        kam.CopyFrom(utama);
        kam.fieldOfView = 48f;
        kam.targetTexture = new RenderTexture(640, 480, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var senter = kam.gameObject.AddComponent<Light>();
        senter.type = LightType.Spot; senter.range = 6f; senter.spotAngle = 80f; senter.intensity = 9f;
        var gambar = new Texture2D(640, 480, TextureFormat.RGB24, false);
        int nomor = 0;
        foreach (var tempat in FloorBuilder.Instance.Furniture.Where(f => f.Room == null || f.Room == RoomType.Lobi || f.Room == RoomType.Gudang).OrderBy(f => f.Room).ToArray())
        {
            tempat.seconds = 0.05f;
            tempat.Toggle();
            yield return new WaitForSeconds(0.15f);
            var tengah = tempat.slots.Aggregate(Vector3.zero, (j, s) => j + s.point.position) / tempat.slots.Length;
            var depan = tempat.front.forward; depan.y = 0;
            var mata = new Vector3(tengah.x, 0, tengah.z) + depan.normalized * 0.75f;
            mata.y = Mathf.Max(1.3f, tengah.y + 0.5f);
            if (tengah.y < 0.35f && tempat.frontOnly) mata.y = 0.8f;
            kam.transform.SetPositionAndRotation(mata, Quaternion.LookRotation(tengah - mata));
            yield return null;
            kam.Render();
            RenderTexture.active = kam.targetTexture;
            gambar.ReadPixels(new Rect(0, 0, 640, 480), 0, 0);
            RenderTexture.active = null;
            string nama = $"{tempat.Room?.ToString() ?? "Lorong"}-{tempat.body.name.Split(' ')[0]}-{tempat.name}".Replace('/', '_');
            File.WriteAllBytes($"{Dir}/isi-{nomor++:00}-{nama}.png", gambar.EncodeToPNG());
            tempat.Toggle();
            yield return new WaitForSeconds(0.12f);
        }
    }

    /// <summary>Foto semua set dinding dan ruangan satu per satu, dengan cahaya terang.</summary>
    [UnityTest, Timeout(300000)]
    public IEnumerator FotoSet()
    {
        Directory.CreateDirectory(Dir);
        foreach (var f in Directory.GetFiles(Dir, "set-*.png")) File.Delete(f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.white * 0.75f;
        var matahari = new GameObject("Matahari").AddComponent<Light>();
        matahari.type = LightType.Directional; matahari.intensity = 1.1f; matahari.shadows = LightShadows.Soft;
        matahari.transform.rotation = Quaternion.Euler(50, 150, 0);
        var kam = new GameObject("Kamera Foto").AddComponent<Camera>();
        kam.nearClipPlane = 0.05f; kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = new Color(0.32f, 0.36f, 0.4f);
        kam.targetTexture = new RenderTexture(720, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var gambar = new Texture2D(720, 540, TextureFormat.RGB24, false);
        var lantai = GameObject.CreatePrimitive(PrimitiveType.Plane); lantai.transform.localScale = Vector3.one * 2f;
        var tembok = GameObject.CreatePrimitive(PrimitiveType.Cube); tembok.transform.position = new Vector3(0, 1.5f, -0.05f); tembok.transform.localScale = new Vector3(4, 3, 0.1f);
        void Jepret(string nama, Vector3 dari, Vector3 ke, float sudut)
        {
            kam.fieldOfView = sudut;
            kam.transform.SetPositionAndRotation(dari, Quaternion.LookRotation(ke - dari));
            kam.Render();
            RenderTexture.active = kam.targetTexture;
            gambar.ReadPixels(new Rect(0, 0, 720, 540), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes($"{Dir}/{nama}.png", gambar.EncodeToPNG());
        }
        foreach (var jalan in Directory.GetFiles("Assets/Prefabs/Floor7", "*.prefab"))
        {
            string nama = Path.GetFileNameWithoutExtension(jalan);
            bool set = nama.StartsWith("Set ");
            if (!set && !nama.StartsWith("Ruang ")) continue;
            var benda = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(jalan), Vector3.zero, Quaternion.identity);
            foreach (var l in benda.GetComponentsInChildren<LODGroup>()) l.enabled = false;
            tembok.SetActive(set);
            yield return null;
            if (set) Jepret("set-" + nama.Substring(4), new Vector3(0.75f, 1.55f, 3f), new Vector3(0, 0.75f, 0.2f), 42f);
            else
                for (int i = 0; i < 4; i++)
                {
                    var arah = Quaternion.Euler(0, i * 90f, 0) * Vector3.forward;
                    float jauh = nama.EndsWith("KamarMandi") ? (i % 2 == 0 ? 3.9f : 1.9f) : nama.EndsWith("RuangKeluarga") ? 5.7f : nama.EndsWith("KamarOrangTua") && i % 2 == 1 ? 5.7f : 3.7f;
                    Jepret($"set-0{nama}-{i}", arah * (jauh - 2.6f) + Vector3.up * 1.9f, arah * jauh + Vector3.up * 0.7f, 62f);
                }
            Object.Destroy(benda);
            yield return null;
        }
    }
}
