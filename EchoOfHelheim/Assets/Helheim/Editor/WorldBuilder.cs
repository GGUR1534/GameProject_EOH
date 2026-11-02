using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;
using UnityEditor;
using System.IO;

namespace Helheim
{
    public static class WorldBuilder
    {
        static TMP_FontAsset font;
        public static TMP_FontAsset Font
        {
            get
            {
                if (!font) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Helheim/Art/HelheimFont.asset");
                if (!font)
                {
                    Directory.CreateDirectory("Assets/Helheim/Art");
                    font = TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("HelheimFont"));
                    font.name = "Helheim Font";
                    var characters = new System.Text.StringBuilder();
                    for (int c = 32; c < 256; c++) characters.Append((char)c);
                    font.TryAddCharacters(characters.ToString());
                    AssetDatabase.CreateAsset(font, "Assets/Helheim/Art/HelheimFont.asset");
                    AssetDatabase.AddObjectToAsset(font.material, font);
                    foreach (var atlas in font.atlasTextures) if (atlas) AssetDatabase.AddObjectToAsset(atlas, font);
                    EditorUtility.SetDirty(font);
                }
                return font;
            }
        }
        static Material Material(string name, Color color, float glow = 0)
        {
            Directory.CreateDirectory("Assets/Helheim/Art/Materials");
            string path = "Assets/Helheim/Art/Materials/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new System.InvalidOperationException("URP/Lit shader missing. Open using the supplied URP project settings.");
            var template = Resources.Load<Material>(glow > 0 ? "RuntimeGlow" : "RuntimeLit");
            var m = template ? new Material(template) : new Material(shader);
            m.name = name; m.color = color;
            m.SetFloat("_Smoothness", .25f);
            if (glow > 0)
            {
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", color * glow);
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
        public static GameObject Shape(string name, PrimitiveType kind, Vector3 position, Vector3 scale, Material mat, Transform parent = null, bool solid = false)
        {
            var go = GameObject.CreatePrimitive(kind); go.name = name;
            go.transform.SetParent(parent, false); go.transform.localPosition = position; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>(); if (!solid) Object.DestroyImmediate(col);
            return go;
        }
        public static TextMeshPro Label(string text, Vector3 position, float size, Transform parent = null)
        {
            var go = new GameObject("Label " + text); go.transform.SetParent(parent, false); go.transform.localPosition = position;
            var tmp = go.AddComponent<TextMeshPro>(); tmp.font = Font; tmp.text = text; tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center; tmp.color = new Color(.7f, .88f, .9f);
            tmp.rectTransform.sizeDelta = new Vector2(8, 2); go.transform.rotation = Quaternion.Euler(55, 0, 0);
            return tmp;
        }
        public static void Build(HelheimGame g)
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Scene authoring only runs in Edit mode.");
            g.Stone = Material("Basalt", new Color(.12f, .19f, .23f));
            g.Dark = Material("Obsidian", new Color(.035f, .065f, .09f));
            g.Gold = Material("Amber resonance", new Color(.95f, .57f, .18f), 1.3f);
            g.Cyan = Material("Glacial memory", new Color(.18f, .8f, .95f), 1.2f);
            g.Water = Material("Blackwater", new Color(.025f, .23f, .3f), .15f);
            g.Red = Material("Warning", new Color(.95f, .2f, .2f), 1);
            g.White = Material("Spirit", new Color(.65f, .82f, .8f), .6f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.38f, .45f, .5f);
            RenderSettings.fog = true; RenderSettings.fogColor = new Color(.035f, .065f, .09f); RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .012f;
            var light = new GameObject("Pale moon").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.5f; light.color = new Color(.65f, .8f, 1); light.shadows = LightShadows.Soft; light.transform.rotation = Quaternion.Euler(55, -35, 0);
            var camera = new GameObject("Main Camera").AddComponent<Camera>(); camera.tag = "MainCamera"; camera.orthographic = true; camera.orthographicSize = 11.5f;
            camera.backgroundColor = RenderSettings.fogColor; camera.clearFlags = CameraClearFlags.SolidColor; camera.farClipPlane = 130;
            camera.transform.position = new Vector3(0, 19, -11); camera.transform.rotation = Quaternion.Euler(55, 0, 0);
            camera.gameObject.AddComponent<AudioListener>();
            var cameraData = camera.GetUniversalAdditionalCameraData(); cameraData.renderPostProcessing = true; cameraData.volumeLayerMask = 1;
            var volume = new GameObject("Helheim atmosphere").AddComponent<Volume>(); volume.isGlobal = true;
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Helheim/Art/Atmosphere.asset");
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, "Assets/Helheim/Art/Atmosphere.asset");
                profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
                var bloom = profile.Add<Bloom>(); bloom.intensity.Override(.5f); bloom.threshold.Override(1);
                profile.Add<Vignette>().intensity.Override(.24f);
                foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
                EditorUtility.SetDirty(profile);
            }
            volume.sharedProfile = profile;

            var world = new GameObject("The three reaches").transform;
            var floor = Material("Weathered slate", new Color(.1f, .155f, .19f));
            Shape("Continuous collision floor", PrimitiveType.Cube, new Vector3(0, -.3f, 29), new Vector3(18, .6f, 64), g.Stone, world, true);
            for (int z = -2; z < 62; z += 2)
            {
                for (int x = -8; x <= 8; x += 2)
                    Shape("Cut basalt", PrimitiveType.Cube, new Vector3(x, .02f, z), new Vector3(1.92f, .08f, 1.92f), ((x + z) % 4 == 0) ? floor : g.Stone, world);
                foreach (int side in new[] { -1, 1 })
                {
                    Shape("Boundary", PrimitiveType.Cube, new Vector3(side * 9.1f, .6f, z), new Vector3(.5f, 1.2f, 2), g.Dark, world, true);
                    if (z % 6 == 0)
                    {
                        Shape("Broken pillar", PrimitiveType.Cube, new Vector3(side * 8.4f, 1.3f, z), new Vector3(.7f, 2.6f, .7f), g.Stone, world);
                        Shape("Memory lantern", PrimitiveType.Sphere, new Vector3(side * 8.4f, 2.8f, z), Vector3.one * .3f, z < 20 ? g.Gold : g.Cyan, world);
                    }
                }
            }
            Shape("South boundary", PrimitiveType.Cube, new Vector3(0, .8f, -3), new Vector3(18, 2, .5f), g.Dark, world, true);
            Shape("North boundary", PrimitiveType.Cube, new Vector3(0, .8f, 61), new Vector3(18, 2, .5f), g.Dark, world, true);
            g.Gate = Shape("Frost seal", PrimitiveType.Cube, new Vector3(0, 1.3f, 19), new Vector3(18, 2.6f, .4f), g.Cyan, world, true).transform;
            Label("I  /  THE FORGOTTEN THRESHOLD", new Vector3(0, .3f, 4), 3.5f, world);
            Label("II  /  THE FROZEN CHANNEL", new Vector3(0, .3f, 22), 3.5f, world);
            Label("III  /  SANCTUARY OF ECHOES", new Vector3(0, .3f, 47), 3.5f, world);
            var wetGround = Shape("Wet ground", PrimitiveType.Cube, new Vector3(-3.5f, .12f, 26), new Vector3(7, .08f, 6), g.Water, world);
            g.WetArea = Area("Wet detection", wetGround.transform, Vector3.zero, Vector3.one);
            Label("WET GROUND", new Vector3(-3.5f, .25f, 24), 2, world);
            var channel = Shape("Channel", PrimitiveType.Cube, new Vector3(0, .13f, 35), new Vector3(18, .12f, 6), g.Water, world);
            g.RiverArea = Area("River detection", channel.transform, Vector3.zero, Vector3.one);
            g.FrostCastArea = Area("Frost casting area", channel.transform, Vector3.zero, new Vector3(12f / 18, 1, 3));
            g.Ice = Shape("Temporary ice bridge", PrimitiveType.Cube, new Vector3(0, .22f, 35), new Vector3(4.3f, .12f, 6.2f), g.Cyan, world).transform;
            g.Ice.gameObject.SetActive(false);
            g.Ice.SetParent(channel.transform, true);
            g.IceArea = Area("Safe crossing", g.Ice, Vector3.zero, Vector3.one);
            Label("FROST CROSSING", new Vector3(0, .3f, 30.3f), 2.3f, world);
            for (int z = 33; z <= 37; z += 2) Shape("Crossing markers", PrimitiveType.Cube, new Vector3(0, .23f, z), new Vector3(.3f, .1f, .3f), g.White, world);

            var player = new GameObject("Wanderer"); player.transform.position = new Vector3(0, 1, 2);
            var controller = player.AddComponent<CharacterController>(); controller.height = 1.8f; controller.radius = .38f; controller.stepOffset = .3f;
            var mover = player.AddComponent<Wanderer>();
            var body = new GameObject("Cloak and blade").transform; body.SetParent(player.transform, false); mover.Body = body;
            Shape("Cloak", PrimitiveType.Capsule, new Vector3(0, 0, 0), new Vector3(.7f, .75f, .7f), g.Dark, body);
            Shape("Hood", PrimitiveType.Sphere, new Vector3(0, .65f, 0), Vector3.one * .6f, g.Stone, body);
            Shape("Face light", PrimitiveType.Cube, new Vector3(0, .63f, .28f), new Vector3(.25f, .08f, .07f), g.Cyan, body);
            var blade = new GameObject("Blade pivot").transform; blade.SetParent(body, false); mover.Blade = blade;
            Shape("Soul blade", PrimitiveType.Cube, new Vector3(.5f, .05f, .6f), new Vector3(.12f, .12f, 1.5f), g.White, blade);
            Shape("Bell", PrimitiveType.Sphere, new Vector3(-.5f, 0, .1f), Vector3.one * .3f, g.Gold, body);
            var follow = camera.gameObject.AddComponent<FollowCamera>(); follow.Target = player.transform;
            g.SetPlayer(mover, camera);

            AddRelic(g, RelicKind.Soul, new Vector3(-4, .8f, 5), "SOUL");
            AddRelic(g, RelicKind.Soul, new Vector3(4, .8f, 7), "SOUL");
            AddRelic(g, RelicKind.Soul, new Vector3(1, .8f, 14), "SOUL");
            AddRelic(g, RelicKind.Rune, new Vector3(-3, .8f, 10), "?", 0);
            AddRelic(g, RelicKind.Rune, new Vector3(3, .8f, 12), "?", 1);
            AddRelic(g, RelicKind.Upgrade, new Vector3(0, .8f, 17), "FROST ALTAR");
            AddRelic(g, RelicKind.Purify, new Vector3(6, .8f, 16), "PURIFY");
            AddRelic(g, RelicKind.Purify, new Vector3(5, .8f, 30), "PURIFY");
            AddRelic(g, RelicKind.Key, new Vector3(0, 1, 41), "CHANNEL SHARD");
            AddRelic(g, RelicKind.Purify, new Vector3(-6, .8f, 44), "PURIFY");
            AddRelic(g, RelicKind.Portal, new Vector3(0, .8f, 53), "RETURN GATE");
            foreach (int side in new[] { -1, 1 }) Shape("Gate monolith", PrimitiveType.Cube, new Vector3(side * 2.5f, 2, 57), new Vector3(.9f, 4, 1), g.Stone, world);
            Shape("Gate lintel", PrimitiveType.Cube, new Vector3(0, 4.2f, 57), new Vector3(6, .7f, 1), g.Stone, world);
            g.Portal = Shape("Return light", PrimitiveType.Cube, new Vector3(0, 1.9f, 57), new Vector3(4, 3.8f, .15f), g.Cyan, world).transform; g.Portal.gameObject.SetActive(false);
            g.EscapeArea = Area("Escape detection", g.Portal, Vector3.zero, new Vector3(.85f, 1, 3.4f / .15f));
            AddEnemy(g, new Vector3(-4, 1, 13), false, 5, 18);
            AddEnemy(g, new Vector3(6, 1, 11), true, 5, 18);
            AddEnemy(g, new Vector3(-4, 1, 26), false, 23, 30.5f);
            AddEnemy(g, new Vector3(6, 1, 28), true, 23, 30.5f);
            AddEnemy(g, new Vector3(-5, 1, 49), false, 40, 59);
            AddEnemy(g, new Vector3(5, 1, 51), true, 40, 59);
            AddEnemy(g, new Vector3(3, 1, 56), false, 40, 59);
        }
        public static BoxCollider Area(string name, Transform parent, Vector3 position, Vector3 size)
        {
            var obj = new GameObject(name); obj.transform.SetParent(parent, false); obj.transform.localPosition = position;
            var area = obj.AddComponent<BoxCollider>(); area.isTrigger = true; area.size = size;
            return area;
        }
        static void AddRelic(HelheimGame g, RelicKind kind, Vector3 p, string label, int index = 0)
        {
            var obj = new GameObject(label); obj.transform.position = p;
            var r = obj.AddComponent<Relic>(); r.Kind = kind; r.Index = index;
            var mat = kind == RelicKind.Soul || kind == RelicKind.Rune ? g.Gold : g.Cyan;
            Shape("Pedestal", PrimitiveType.Cylinder, new Vector3(0, -.55f, 0), new Vector3(1, .25f, 1), g.Dark, obj.transform);
            r.Ornament = Shape("Relic", kind == RelicKind.Rune ? PrimitiveType.Cube : PrimitiveType.Sphere, Vector3.zero, Vector3.one * .55f, mat, obj.transform).transform;
            r.Label = Label(label, new Vector3(0, 1, 0), 2.5f, obj.transform);
        }
        static void AddEnemy(HelheimGame g, Vector3 p, bool hunter, float minZ, float maxZ)
        {
            var obj = new GameObject(hunter ? "Listening wraith" : "Wandering wraith"); obj.transform.position = p;
            var e = obj.AddComponent<Wraith>(); e.Hunter = hunter; e.Health = hunter ? 4 : 3; e.MinZ = minZ; e.MaxZ = maxZ;
            e.Body = Shape("Spirit body", PrimitiveType.Capsule, Vector3.zero, new Vector3(.65f, .8f, .65f), hunter ? g.Gold : g.White, obj.transform).GetComponent<Renderer>();
            Shape("Hollow face", PrimitiveType.Sphere, new Vector3(0, .5f, -.29f), Vector3.one * .28f, g.Dark, obj.transform);
            e.Label = Label("", new Vector3(0, 1.5f, 0), 2.2f, obj.transform);
        }
    }
}
