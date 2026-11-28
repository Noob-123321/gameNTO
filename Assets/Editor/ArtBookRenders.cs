using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Рендеры объектов отсека для страниц артбука «Сцена» и «Объекты».
/// Один и тот же свет, ракурс и фон у всех кадров, чтобы страница выглядела цельно.
/// Меню: Tools/Art Book/Render Object Sheet
/// </summary>
public static class ArtBookRenders
{
    const string OutDir = "ArtBook/renders";
    const int Width = 1400;
    const int Height = 1050;

    struct Target
    {
        public string root;      // имя корневого объекта в сцене
        public string file;      // имя файла
        public float yaw;        // поворот камеры вокруг объекта, градусы
        public float pitch;      // наклон, градусы
        public float pad;        // запас вокруг объекта
    }

    static readonly Target[] Targets =
    {
        new Target { root = "oxy",      file = "obj_oxygen_gauge", yaw = -18f, pitch = 6f,  pad = 1.35f },
        new Target { root = "реактор",  file = "obj_reactor",      yaw = 28f,  pitch = 10f, pad = 1.25f },
        new Target { root = "Save",     file = "obj_safe",         yaw = 24f,  pitch = 8f,  pad = 1.30f },
        new Target { root = "Лампа",    file = "obj_lamp",         yaw = 18f,  pitch = -14f, pad = 1.45f },
        new Target { root = "door",     file = "obj_door",         yaw = 14f,  pitch = 4f,  pad = 1.20f },
        new Target { root = "quest_!",  file = "obj_notes",        yaw = 12f,  pitch = 2f,  pad = 1.30f },
    };

    [MenuItem("Tools/Art Book/Render Object Sheet")]
    public static void RenderObjects()
    {
        string abs = Path.Combine(Application.dataPath, "..", OutDir);
        Directory.CreateDirectory(abs);

        var cleanup = new List<GameObject>();
        var camGo = new GameObject("__artbook_cam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.035f, 0.040f, 0.046f);
        cam.fieldOfView = 34f;
        cleanup.Add(camGo);

        // мягкий трёхточечный свет, одинаковый для всех кадров
        cleanup.Add(MakeLight("__artbook_key",  new Vector3(-2.2f, 2.6f, -2.6f), 55f, new Color(1.0f, 0.94f, 0.84f), 9f));
        cleanup.Add(MakeLight("__artbook_fill", new Vector3(2.8f, 0.9f, -2.0f), 22f, new Color(0.62f, 0.74f, 1.0f), 6f));
        cleanup.Add(MakeLight("__artbook_rim",  new Vector3(0.6f, 1.8f, 3.0f), 30f, new Color(0.75f, 0.86f, 1.0f), 7f));

        int ok = 0;
        foreach (var t in Targets)
        {
            var root = GameObject.Find(t.root);
            if (root == null) { Debug.LogWarning("ArtBook: объект не найден — " + t.root); continue; }
            if (RenderOne(cam, root, t, Path.Combine(abs, t.file + ".png"))) ok++;
        }

        // общий план отсека
        var room = GameObject.Find("kolodeckakoyta");
        if (room != null)
        {
            var wide = new Target { root = "kolodeckakoyta", file = "scene_compartment", yaw = -34f, pitch = 12f, pad = 1.05f };
            RenderOne(cam, room, wide, Path.Combine(abs, "scene_compartment.png"), new Vector3(4.6f, 3.4f, 3.9f));
        }

        foreach (var g in cleanup) if (g != null) Object.DestroyImmediate(g);
        AssetDatabase.Refresh();
        Debug.Log("ArtBook: отрендерено кадров " + ok + " в " + abs);
    }

    static bool RenderOne(Camera cam, GameObject root, Target t, string path)
    {
        return RenderOne(cam, root, t, path, null);
    }

    static bool RenderOne(Camera cam, GameObject root, Target t, string path, Vector3? fixedEye)
    {
        var rends = root.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) { Debug.LogWarning("ArtBook: нет рендереров — " + root.name); return false; }

        var b = rends[0].bounds;
        foreach (var r in rends) b.Encapsulate(r.bounds);

        float radius = Mathf.Max(b.extents.magnitude, 0.15f);
        Vector3 eye;
        if (fixedEye.HasValue)
        {
            eye = fixedEye.Value;
        }
        else
        {
            var q = Quaternion.Euler(t.pitch, t.yaw, 0f);
            eye = b.center + q * (Vector3.back * radius * 2.6f * t.pad);
        }

        cam.transform.position = eye;
        cam.transform.LookAt(b.center);

        // рамка по вертикали: объект вписан с запасом
        float dist = Vector3.Distance(eye, b.center);
        float halfFov = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float fit = radius / Mathf.Max(0.01f, Mathf.Sin(halfFov));
        if (dist < fit * t.pad)
        {
            cam.transform.position = b.center + (eye - b.center).normalized * fit * t.pad;
            cam.transform.LookAt(b.center);
        }

        var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        return true;
    }

    static GameObject MakeLight(string name, Vector3 offsetFromOrigin, float intensity, Color color, float range)
    {
        var go = new GameObject(name);
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.intensity = intensity;
        l.color = color;
        l.range = range;
        l.shadows = LightShadows.None;
        go.transform.position = offsetFromOrigin;
        return go;
    }
}
