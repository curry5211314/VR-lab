using System;
using System.Collections.Generic;
using System.IO;
using Group07.ActionCore;
using Group07.Chains;
using UnityEditor;
using UnityEngine;

namespace Group07.ChainTools
{
    /// <summary>
    /// Market_Recycle 占位 prefab 生成器。
    /// 用基础几何体 + 纯色材质把回收机、分拣台、10 件回收物、指示灯、粒子、提示牌、示范手搭出来，
    /// 并按字段顺序接好 MarketRecycleFlow 的全部引用。后续换正式素材时只需替换 Art/ 下的资产。
    ///
    /// 命令行：
    /// Unity.exe -batchmode -nographics -quit -projectPath "工程路径" \
    ///   -executeMethod Group07.ChainTools.MarketRecyclePrefabBuilder.Build
    /// </summary>
    public static class MarketRecyclePrefabBuilder
    {
        private const string ChainDir = "Assets/Chains/Market_Recycle";
        private const string ArtDir = ChainDir + "/Art";
        private const string MatDir = ArtDir + "/Materials";
        private const string VfxDir = ArtDir + "/Prefabs";
        private const string PrefabPath = ChainDir + "/Market_Recycle.prefab";

        private const string FontPath = "Assets/Res/HarmonyOS_Sans_SC_Regular.ttf";
        private const string SfxHit = "Assets/Res/Audios/Star Up0.wav";
        private const string SfxMiss = "Assets/Res/Audios/Click.wav";
        private const string SfxDone = "Assets/Res/Audios/收集.mp3";

        // 10 件回收物的位置：左 0–4、右 5–9，按星星生成的「3 弧线 + 2 上方」大致排布
        private static readonly Vector3[] ItemPositions =
        {
            new Vector3(-0.46f, 1.02f, 0.46f),
            new Vector3(-0.52f, 1.20f, 0.52f),
            new Vector3(-0.56f, 1.38f, 0.56f),
            new Vector3(-0.36f, 1.50f, 0.50f),
            new Vector3(-0.26f, 1.54f, 0.44f),
            new Vector3(0.46f, 1.02f, 0.46f),
            new Vector3(0.52f, 1.20f, 0.52f),
            new Vector3(0.56f, 1.38f, 0.56f),
            new Vector3(0.36f, 1.50f, 0.50f),
            new Vector3(0.26f, 1.54f, 0.44f)
        };

        [MenuItem("Tools/Group07/Market_Recycle/生成占位 Prefab")]
        public static void BuildMenu()
        {
            Build();
        }

        public static void Build()
        {
            try
            {
                EnsureFolder(ArtDir);
                EnsureFolder(MatDir);
                EnsureFolder(VfxDir);

                var mats = CreateMaterials();
                var vfxHit = CreateHitEffect(mats["Vfx"]);
                var vfxStage = CreateStageEffect(mats["Vfx"]);
                AssetDatabase.SaveAssets();

                GameObject root = BuildHierarchy(mats, vfxHit, vfxStage);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                UnityEngine.Object.DestroyImmediate(root);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                if (prefab == null)
                {
                    throw new Exception("SaveAsPrefabAsset 返回 null");
                }

                Verify();
                Debug.Log("[MR_BUILD] 完成：" + PrefabPath);
            }
            catch (Exception e)
            {
                Debug.LogError("[MR_BUILD_FAIL] " + e);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }

        // ---------------- 材质 ----------------

        private static Dictionary<string, Material> CreateMaterials()
        {
            var d = new Dictionary<string, Material>();
            d["Body"] = MakeMat("MR_Mat_MachineBody", new Color(0.227f, 0.247f, 0.271f), 0.15f, 0.35f);
            d["Panel"] = MakeMat("MR_Mat_MachinePanel", new Color(0.137f, 0.149f, 0.169f), 0.3f, 0.55f);
            d["Table"] = MakeMat("MR_Mat_SortingTable", new Color(0.431f, 0.455f, 0.486f), 0.1f, 0.4f);
            d["Box"] = MakeMat("MR_Mat_RecyclableBox", new Color(0.784f, 0.608f, 0.416f), 0f, 0.15f);
            d["Can"] = MakeMat("MR_Mat_RecyclableCan", new Color(0.788f, 0.804f, 0.824f), 0.8f, 0.65f);
            d["Bottle"] = MakeTransparentMat("MR_Mat_RecyclableBottle", new Color(0.66f, 0.85f, 0.94f, 0.65f));
            d["Ghost"] = MakeTransparentMat("MR_Mat_GhostArm", new Color(0.62f, 0.86f, 1f, 0.35f));
            d["Indicator"] = MakeEmissiveMat("MR_Mat_Indicator", new Color(0.95f, 0.52f, 0.30f));
            d["Hint"] = MakeMat("MR_Mat_MissHintPanel", new Color(0.102f, 0.114f, 0.129f), 0.05f, 0.25f);
            d["Vfx"] = MakeParticleMat("MR_Mat_VfxWhite", Color.white);
            return d;
        }

        private static Material MakeMat(string name, Color color, float metallic, float smoothness)
        {
            Shader shader = PickShader("Universal Render Pipeline/Lit", "Standard");
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return SaveMat(mat, name);
        }

        private static Material MakeTransparentMat(string name, Color color)
        {
            var mat = MakeMat(name, color, 0f, 0.2f);
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);          // Transparent
                mat.SetFloat("_Blend", 0f);            // Alpha
                mat.SetFloat("_ZWrite", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.SetOverrideTag("RenderType", "Transparent");
            }
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static Material MakeEmissiveMat(string name, Color color)
        {
            var mat = MakeMat(name, color, 0f, 0.6f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 3f);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static Material MakeParticleMat(string name, Color color)
        {
            Shader shader = PickShader(
                "Universal Render Pipeline/Particles/Unlit",
                "Particles/Standard Unlit",
                "Sprites/Default",
                "Universal Render Pipeline/Lit");
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            mat.color = color;
            return SaveMat(mat, name);
        }

        private static Material SaveMat(Material mat, string name)
        {
            string path = MatDir + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.shader = mat.shader;
                existing.CopyPropertiesFromMaterial(mat);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Shader PickShader(params string[] names)
        {
            foreach (string n in names)
            {
                Shader s = Shader.Find(n);
                if (s != null) return s;
            }
            return Shader.Find("Standard");
        }

        // ---------------- 粒子 prefab ----------------

        private static GameObject CreateHitEffect(Material mat)
        {
            var go = new GameObject("MR_VFX_Hit");
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.11f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 1f, 0.68f));
            main.gravityModifier = 0.6f;
            main.maxParticles = 64;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = false;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 26) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.7f, 1f, 0.8f), 0f), new GradientColorKey(new Color(0.3f, 0.9f, 0.5f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            return SaveVfx(go, "MR_VFX_Hit");
        }

        private static GameObject CreateStageEffect(Material mat)
        {
            var go = new GameObject("MR_VFX_Stage");
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1.6f;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.72f, 0.42f));
            main.gravityModifier = -0.15f;
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = false;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.35f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.72f, 0.42f), 0f), new GradientColorKey(new Color(0.45f, 1f, 0.62f), 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            return SaveVfx(go, "MR_VFX_Stage");
        }

        private static GameObject CreateClutterEffect(Material mat)
        {
            var go = new GameObject("ClutterEffect");
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 3f;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.18f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.72f, 0.73f, 0.75f, 0.45f));
            main.gravityModifier = -0.02f;
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 7f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.4f, 0.18f, 0.6f);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return go;
        }

        private static GameObject SaveVfx(GameObject go, string name)
        {
            string path = VfxDir + "/" + name + ".prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        // ---------------- 层级 ----------------

        private static GameObject BuildHierarchy(Dictionary<string, Material> mats, GameObject vfxHit, GameObject vfxStage)
        {
            var root = new GameObject("Market_Recycle");
            var flow = root.AddComponent<MarketRecycleFlow>();
            var adapter = root.AddComponent<TiCeNActionAdapter>();

            // 动作适配器参数：内旋双侧 endIndex = 4 → 10 个目标
            var aso = new SerializedObject(adapter);
            aso.FindProperty("endIndex").intValue = 4;
            aso.ApplyModifiedPropertiesWithoutUndo();

            // ---- 回收机 ----
            var machine = new GameObject("Machine");
            machine.transform.SetParent(root.transform, false);
            machine.transform.localPosition = new Vector3(0f, 0f, 1.5f);
            MakeBox(machine.transform, "MachineBody", new Vector3(0f, 0.85f, 0f),
                new Vector3(1.2f, 1.7f, 0.85f), mats["Body"]);
            MakeBox(machine.transform, "MachinePanel", new Vector3(0f, 1.05f, -0.44f),
                new Vector3(0.95f, 0.85f, 0.04f), mats["Panel"]);
            MakeBox(machine.transform, "InputSlot", new Vector3(0f, 0.62f, -0.45f),
                new Vector3(0.55f, 0.2f, 0.06f), mats["Panel"]);
            MakeBox(machine.transform, "IndicatorLamp", new Vector3(0f, 1.6f, -0.44f),
                new Vector3(0.18f, 0.1f, 0.06f), mats["Indicator"]);

            var stageAnchor = new GameObject("StageEffectAnchor");
            stageAnchor.transform.SetParent(machine.transform, false);
            stageAnchor.transform.localPosition = new Vector3(0f, 1.72f, -0.2f);

            var lightGo = new GameObject("StageLight");
            lightGo.transform.SetParent(machine.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.72f, -0.35f);
            var stageLight = lightGo.AddComponent<Light>();
            stageLight.type = LightType.Point;
            stageLight.range = 4f;
            stageLight.color = new Color(0.95f, 0.52f, 0.30f);
            stageLight.intensity = 0.7f;
            stageLight.shadows = LightShadows.None;

            // ---- 分拣台 ----
            var table = new GameObject("SortingTable");
            table.transform.SetParent(root.transform, false);
            table.transform.localPosition = Vector3.zero;
            MakeBox(table.transform, "TableTop", new Vector3(0f, 0.82f, 0.55f),
                new Vector3(1.5f, 0.08f, 0.7f), mats["Table"]);
            MakeBox(table.transform, "TableLegL", new Vector3(-0.65f, 0.39f, 0.55f),
                new Vector3(0.07f, 0.78f, 0.6f), mats["Table"]);
            MakeBox(table.transform, "TableLegR", new Vector3(0.65f, 0.39f, 0.55f),
                new Vector3(0.07f, 0.78f, 0.6f), mats["Table"]);

            // ---- 10 件回收物 ----
            var recyclables = new Transform[10];
            for (int i = 0; i < 10; i++)
            {
                int kind = i % 3;               // 0 纸箱 / 1 塑料瓶 / 2 易拉罐
                GameObject item;
                switch (kind)
                {
                    case 0:
                        item = MakeBox(root.transform, "Recyclable_" + i, ItemPositions[i],
                            Vector3.one * 0.22f, mats["Box"]);
                        break;
                    case 1:
                        item = MakePrimitive(root.transform, "Recyclable_" + i, PrimitiveType.Capsule,
                            ItemPositions[i], new Vector3(0.09f, 0.14f, 0.09f), mats["Bottle"]);
                        break;
                    default:
                        item = MakePrimitive(root.transform, "Recyclable_" + i, PrimitiveType.Cylinder,
                            ItemPositions[i], new Vector3(0.10f, 0.10f, 0.10f), mats["Can"]);
                        break;
                }
                recyclables[i] = item.transform;
            }

            // ---- 杂物粒子（S0 氛围，S1 关闭）----
            GameObject clutter = CreateClutterEffect(mats["Vfx"]);
            clutter.transform.SetParent(root.transform, false);
            clutter.transform.localPosition = new Vector3(0f, 0.95f, 0.55f);

            // ---- 失误提示牌 ----
            GameObject hint = BuildMissHint(root.transform, mats);

            // ---- 引导示范手 ----
            Transform foreL, foreR;
            GameObject guideDemo = BuildGuideArms(root.transform, mats, out foreL, out foreR);

            // ---- 反馈音源 ----
            var audioGo = new GameObject("FeedbackAudio");
            audioGo.transform.SetParent(root.transform, false);
            audioGo.transform.localPosition = new Vector3(0f, 1.2f, 0.6f);
            var audio = audioGo.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            audio.volume = 0.85f;

            // ---- 接线 ----
            var so = new SerializedObject(flow);
            so.FindProperty("actionAdapter").objectReferenceValue = adapter;

            var arr = so.FindProperty("recyclables");
            arr.arraySize = 10;
            for (int i = 0; i < 10; i++)
            {
                arr.GetArrayElementAtIndex(i).objectReferenceValue = recyclables[i];
            }

            so.FindProperty("feedbackAudio").objectReferenceValue = audio;
            so.FindProperty("hitClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxHit);
            so.FindProperty("missClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxMiss);
            so.FindProperty("completeClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDone);

            so.FindProperty("missHint").objectReferenceValue = hint;
            so.FindProperty("hitEffect").objectReferenceValue = vfxHit;
            so.FindProperty("hitEffectScale").floatValue = 0.6f;
            so.FindProperty("stageEffect").objectReferenceValue = vfxStage;
            so.FindProperty("stageEffectAnchor").objectReferenceValue = stageAnchor.transform;

            so.FindProperty("clutterEffect").objectReferenceValue = clutter;
            so.FindProperty("machinePulse").objectReferenceValue = machine.transform;
            so.FindProperty("stageLight").objectReferenceValue = stageLight;
            so.FindProperty("idleLightColor").colorValue = new Color(0.95f, 0.52f, 0.30f);
            so.FindProperty("doneLightColor").colorValue = new Color(0.45f, 1f, 0.62f);
            so.FindProperty("idleIntensity").floatValue = 0.7f;
            so.FindProperty("doneIntensity").floatValue = 1.5f;

            so.FindProperty("guideDemo").objectReferenceValue = guideDemo;
            so.FindProperty("guideForearmLeft").objectReferenceValue = foreL;
            so.FindProperty("guideForearmRight").objectReferenceValue = foreR;
            so.ApplyModifiedPropertiesWithoutUndo();

            return root;
        }

        private static GameObject BuildMissHint(Transform parent, Dictionary<string, Material> mats)
        {
            var hint = new GameObject("MissHint");
            hint.transform.SetParent(parent, false);
            hint.transform.localPosition = new Vector3(0f, 1.78f, 0.85f);

            var panel = MakeQuad(hint.transform, "Panel", Vector3.zero,
                new Vector3(0.95f, 0.3f, 1f), mats["Hint"]);

            var textGo = new GameObject("Label");
            textGo.transform.SetParent(hint.transform, false);
            textGo.transform.localPosition = new Vector3(0f, 0f, -0.012f);
            var tm = textGo.AddComponent<TextMesh>();
            tm.text = "保持上臂贴身\n前臂向内旋转";
            tm.fontSize = 64;
            tm.characterSize = 0.014f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(1f, 0.86f, 0.45f);
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font != null)
            {
                tm.font = font;
                var mr = textGo.GetComponent<MeshRenderer>();
                if (mr != null && font.material != null) mr.sharedMaterial = font.material;
            }

            hint.SetActive(false);
            return hint;
        }

        private static GameObject BuildGuideArms(Transform parent, Dictionary<string, Material> mats,
            out Transform foreL, out Transform foreR)
        {
            var demo = new GameObject("GuideDemo");
            demo.transform.SetParent(parent, false);
            demo.transform.localPosition = Vector3.zero;

            foreL = BuildSingleArm(demo.transform, "GuideArmL", new Vector3(-0.30f, 1.22f, 0.55f), mats["Ghost"]);
            foreR = BuildSingleArm(demo.transform, "GuideArmR", new Vector3(0.30f, 1.22f, 0.55f), mats["Ghost"]);
            return demo;
        }

        private static Transform BuildSingleArm(Transform parent, string name, Vector3 pos, Material mat)
        {
            var arm = new GameObject(name);
            arm.transform.SetParent(parent, false);
            arm.transform.localPosition = pos;

            // 上臂：竖直向下的胶囊
            MakePrimitive(arm.transform, "UpperArm", PrimitiveType.Capsule,
                new Vector3(0f, -0.16f, 0f), new Vector3(0.085f, 0.16f, 0.085f), mat);

            // 前臂枢轴：转动这个节点即为「内旋」
            var pivot = new GameObject(name.Replace("GuideArm", "GuideForearm"));
            pivot.transform.SetParent(arm.transform, false);
            pivot.transform.localPosition = new Vector3(0f, -0.32f, 0f);
            MakePrimitive(pivot.transform, "Forearm", PrimitiveType.Capsule,
                new Vector3(0f, -0.15f, 0f), new Vector3(0.07f, 0.15f, 0.07f), mat);
            MakePrimitive(pivot.transform, "Hand", PrimitiveType.Sphere,
                new Vector3(0f, -0.31f, 0f), Vector3.one * 0.09f, mat);
            return pivot.transform;
        }

        // ---------------- 基础构件 ----------------

        private static GameObject MakePrimitive(Transform parent, string name, PrimitiveType type,
            Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static GameObject MakeBox(Transform parent, string name, Vector3 localPos,
            Vector3 localScale, Material mat)
        {
            return MakePrimitive(parent, name, PrimitiveType.Cube, localPos, localScale, mat);
        }

        private static GameObject MakeQuad(Transform parent, string name, Vector3 localPos,
            Vector3 localScale, Material mat)
        {
            return MakePrimitive(parent, name, PrimitiveType.Quad, localPos, localScale, mat);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        // ---------------- 自检 ----------------

        public static void Verify()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                throw new Exception("找不到 prefab: " + PrefabPath);
            }

            var flow = prefab.GetComponent<MarketRecycleFlow>();
            if (flow == null)
            {
                throw new Exception("prefab 上没有 MarketRecycleFlow");
            }

            var so = new SerializedObject(flow);
            var required = new[]
            {
                "actionAdapter", "recyclables", "feedbackAudio", "hitClip", "missClip", "completeClip",
                "missHint", "hitEffect", "stageEffect", "stageEffectAnchor", "clutterEffect",
                "machinePulse", "stageLight", "guideDemo", "guideForearmLeft", "guideForearmRight"
            };

            var missing = new List<string>();
            foreach (string field in required)
            {
                SerializedProperty p = so.FindProperty(field);
                if (p == null)
                {
                    missing.Add(field + "(字段不存在)");
                    continue;
                }
                if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null)
                {
                    missing.Add(field);
                }
            }

            SerializedProperty arr = so.FindProperty("recyclables");
            int count = arr != null ? arr.arraySize : 0;
            int nonNull = 0;
            for (int i = 0; i < count; i++)
            {
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue != null) nonNull++;
            }

            int childCount = prefab.transform.childCount;
            int totalObjects = prefab.GetComponentsInChildren<Transform>(true).Length;

            Debug.Log(string.Format(
                "[MR_VERIFY] 子物体={0} 总节点={1} recyclables={2}/{3} 空引用={4}",
                childCount, totalObjects, nonNull, count,
                missing.Count == 0 ? "无" : string.Join(",", missing.ToArray())));

            if (missing.Count > 0)
            {
                throw new Exception("以下字段未接引用: " + string.Join(",", missing.ToArray()));
            }
            if (count != 10 || nonNull != 10)
            {
                throw new Exception("回收物数量不对: " + nonNull + "/" + count);
            }

            Debug.Log("[MR_VERIFY] PASS");
        }
    }
}
