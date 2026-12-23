using System;
using System.Linq;
using SeventhFloor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

/// <summary>Tampilan akhir: pasca-proses, antialiasing, dan jumpscare.</summary>
public static partial class Floor7Setup
{
    const string LookDir = "Assets/Art/Look";

    static VolumeProfile Profile(string name, Action<VolumeProfile> fill)
    {
        string path = $"{LookDir}/{name}.asset";
        AssetDatabase.DeleteAsset(path);
        System.IO.Directory.CreateDirectory(LookDir);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        fill(profile);
        foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
        EditorUtility.SetDirty(profile);
        return profile;
    }

    /// <summary>Apartemen: cukup bersih, sedikit butiran film.</summary>
    static VolumeProfile ApartmentLook() => Profile("Apartemen", p =>
    {
        p.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
        var bloom = p.Add<Bloom>();
        bloom.threshold.Override(1f);
        bloom.intensity.Override(0.35f);
        bloom.scatter.Override(0.6f);
        var color = p.Add<ColorAdjustments>();
        color.postExposure.Override(0.85f);
        color.contrast.Override(8f);
        color.saturation.Override(-6f);
        var vignette = p.Add<Vignette>();
        vignette.intensity.Override(0.24f);
        vignette.smoothness.Override(0.4f);
        var grain = p.Add<FilmGrain>();
        grain.type.Override(FilmGrainLookup.Medium1);
        grain.intensity.Override(0.18f);
        grain.response.Override(0.8f);
    });

    /// <summary>Dungeon: warna memudar, bayangan dingin, api hangat. Bobotnya mengikuti sebaran batu.</summary>
    static VolumeProfile DungeonLook() => Profile("Dungeon", p =>
    {
        var bloom = p.Add<Bloom>();
        bloom.threshold.Override(0.85f);
        bloom.intensity.Override(0.8f);
        bloom.scatter.Override(0.72f);
        bloom.tint.Override(new Color(1f, 0.86f, 0.7f));
        var color = p.Add<ColorAdjustments>();
        color.postExposure.Override(0.95f);
        color.contrast.Override(16f);
        color.saturation.Override(-22f);
        var tone = p.Add<SplitToning>();
        tone.shadows.Override(new Color(0.40f, 0.50f, 0.54f));
        tone.highlights.Override(new Color(0.60f, 0.50f, 0.40f));
        var vignette = p.Add<Vignette>();
        vignette.intensity.Override(0.36f);
        vignette.smoothness.Override(0.45f);
        var grain = p.Add<FilmGrain>();
        grain.type.Override(FilmGrainLookup.Medium1);
        grain.intensity.Override(0.34f);
        grain.response.Override(0.7f);
        p.Add<ChromaticAberration>().intensity.Override(0.1f);
    });

    /// <summary>Dipasang di prefab lantai karena bobotnya diatur CurseDirector.</summary>
    static Volume DungeonVolume(Transform floor)
    {
        var volume = Group(floor, "Tampilan Dungeon", Vector3.zero).gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1f;
        volume.weight = 0f;
        volume.sharedProfile = DungeonLook();
        return volume;
    }

    static void SetupLook(Camera cam)
    {
        var volume = GameObject.Find("Global Volume").GetComponent<Volume>();
        volume.sharedProfile = ApartmentLook();
        EditorUtility.SetDirty(volume);
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.High;
        EditorUtility.SetDirty(data);
    }

    static Jumpscare SetupJumpscare(Camera cam, AngelAI angel)
    {
        var scare = Ensure<Jumpscare>(cam.gameObject);
        scare.cryingHead = Face(angel, angel.visual.visualIdle);
        scare.attackHead = Face(angel, angel.visual.visualAttack);
        EditorUtility.SetDirty(scare);
        return scare;
    }

    /// <summary>Titik tengah wajah dari kaki Angel, diukur dari mesh pose tersebut.</summary>
    public static Vector3 Face(AngelAI angel, GameObject pose)
    {
        var skin = pose.GetComponentInChildren<SkinnedMeshRenderer>(true);
        var baked = new Mesh();
        skin.BakeMesh(baked, true);
        var all = baked.vertices;
        // Bagian kedua adalah kepala: wajah, rambut, dan leher.
        var head = baked.GetIndices(1).Distinct()
            .Select(i => angel.transform.InverseTransformPoint(skin.transform.TransformPoint(all[i])))
            .Select(v => Vector3.Scale(v, angel.transform.lossyScale)).ToArray();
        Object.DestroyImmediate(baked);
        float top = head.Max(v => v.y);
        var face = head.Where(v => v.y > top - 0.26f).ToArray();
        return new Vector3((face.Min(v => v.x) + face.Max(v => v.x)) / 2f, top - 0.14f, face.Max(v => v.z) - 0.06f);
    }
}
