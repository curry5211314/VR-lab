using System;
using System.IO;
using Group07.ActionCore;
using Group07.Story;
using Group07.Story.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;

namespace Group07.Chains.Editor
{
    public sealed class RescueFeedDesktopTest : EditorWindow
    {
        private const string ScenePath = "Assets/Scenes/Theme_Rescue.unity";
        private const string ChainId = "Rescue_Feed";
        private const string WindowTitle = "前屈投喂桌面测试";

        private RescueFeedFlow preview;
        private StoryRoundController round;
        private StoryGuidePanel guide;
        private StoryHudBinder hud;
        private int leftTargets;
        private int rightTargets;
        private bool started;
        private bool captureFeedback;
        private string pendingScreenshot;
        private float screenshotTime;

        [MenuItem("Group07/前屈投喂桌面测试")]
        private static void Open()
        {
            GetWindow<RescueFeedDesktopTest>(WindowTitle);
        }

        private void OnInspectorUpdate()
        {
            if (EditorApplication.isPlaying)
            {
                if (!string.IsNullOrEmpty(pendingScreenshot) && Time.time >= screenshotTime)
                {
                    string kind = pendingScreenshot;
                    pendingScreenshot = null;
                    SaveScreenshot(kind);
                }
                Repaint();
            }
            else
            {
                pendingScreenshot = null;
            }
        }

        private void OnGUI()
        {
            if (!EditorApplication.isPlaying)
            {
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                {
                    if (GUILayout.Button("打开救助站并进入 Play Mode")
                        && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    {
                        EditorSceneManager.OpenScene(ScenePath);
                        EditorApplication.EnterPlaymode();
                    }
                }
                return;
            }

            if (SceneManager.GetActiveScene().path != ScenePath)
            {
                if (GUILayout.Button("进入野生动物救助站"))
                {
                    SceneManager.LoadScene("Theme_Rescue");
                }
                return;
            }

            if (preview == null || round == null || round.Flow != preview)
            {
                if (GUILayout.Button("载入投喂引导"))
                {
                    LoadPreview();
                }
                return;
            }

            EditorGUILayout.HelpBox("点击按钮模拟动作事件。通过 Game 窗口查看实际场景和反馈。", MessageType.Info);
            if (!started)
            {
                EditorGUILayout.LabelField($"引导 {guide.StepIndex + 1} / {guide.StepCount}");
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(guide.StepIndex == 0))
                    {
                        if (GUILayout.Button("上一页")) guide.Prev();
                    }
                    using (new EditorGUI.DisabledScope(guide.StepIndex >= guide.StepCount - 1))
                    {
                        if (GUILayout.Button("下一页")) guide.Next();
                    }
                }
                using (new EditorGUI.DisabledScope(guide.StepIndex < guide.StepCount - 1))
                {
                    if (GUILayout.Button("开始测试")) Begin();
                }
            }
            else
            {
                EditorGUILayout.LabelField($"有效投喂 {round.HitCount} / {round.TargetCount}    失误 {round.MissCount}");
                captureFeedback = EditorGUILayout.ToggleLeft("自动截图（入盆与超时）", captureFeedback);
                using (new EditorGUI.DisabledScope(!round.IsRunning))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        using (new EditorGUI.DisabledScope(leftTargets >= round.TargetCount / 2))
                        {
                            if (GUILayout.Button("左手命中")) Submit(StorySide.Left, false);
                        }
                        using (new EditorGUI.DisabledScope(rightTargets >= round.TargetCount / 2))
                        {
                            if (GUILayout.Button("右手命中")) Submit(StorySide.Right, false);
                        }
                    }
                    if (GUILayout.Button("模拟一次超时"))
                    {
                        Submit(leftTargets <= rightTargets ? StorySide.Left : StorySide.Right, true);
                    }
                }
                if (!round.IsRunning && GUILayout.Button("重玩")) Begin();
            }

            if (GUILayout.Button("保存 Game 画面"))
            {
                SaveScreenshot("game");
            }
        }

        private void LoadPreview()
        {
            StoryChainLoader loader = FindObjectOfType<StoryChainLoader>();
            StoryContext context = FindObjectOfType<StoryContext>();
            round = FindObjectOfType<StoryRoundController>();
            guide = FindObjectOfType<StoryGuidePanel>(true);
            hud = FindObjectOfType<StoryHudBinder>();
            StoryChainMenu menu = FindObjectOfType<StoryChainMenu>(true);
            if (loader == null || context == null || context.mainCamera == null || round == null
                || guide == null || hud == null || menu == null)
            {
                Debug.LogError("桌面测试无法找到救助站的相机、链路或 HUD。");
                return;
            }

            preview = loader.Load(ChainId) as RescueFeedFlow;
            if (preview == null)
            {
                Debug.LogError("桌面测试无法从链路目录载入投喂预制体。");
                return;
            }

            // This instance exists only in Play Mode. Feed the same round controller with
            // desktop test events without starting the hardware targets and their timers.
            QianQuActionAdapter adapter = preview.GetComponent<QianQuActionAdapter>();
            if (adapter != null)
            {
                DestroyImmediate(adapter);
            }

            // The PICO Live Preview loader can still supply an XR view on a desktop with no headset.
            var xrManager = XRGeneralSettings.Instance?.Manager;
            if (xrManager != null && xrManager.activeLoader != null)
            {
                xrManager.StopSubsystems();
            }

            Camera camera = context.mainCamera;
            XROrigin rig = camera.GetComponentInParent<XROrigin>();
            foreach (Behaviour component in camera.GetComponents<Behaviour>())
            {
                if (component != null && component.GetType().Name == "TrackedPoseDriver")
                {
                    component.enabled = false;
                }
            }
            camera.transform.SetParent(null, false);
            camera.transform.localScale = Vector3.one;
            Vector3 cameraPosition = new Vector3(0.28f, 1.56f, 0.08f);
            Vector3 lookAt = new Vector3(0.02f, 1.13f, 1.92f);
            camera.transform.SetPositionAndRotation(cameraPosition, Quaternion.LookRotation(lookAt - cameraPosition));
            camera.GetUniversalAdditionalCameraData().allowXRRendering = false;
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.useOcclusionCulling = false;
            camera.fieldOfView = 47f;
            camera.ResetWorldToCameraMatrix();
            camera.ResetProjectionMatrix();
            if (rig != null)
            {
                rig.gameObject.SetActive(false);
            }

            context.leftHand = CreateHand("DesktopLeftHand", new Vector3(-0.39f, 1.20f, 0.52f));
            context.rightHand = CreateHand("DesktopRightHand", new Vector3(0.39f, 1.20f, 0.52f));
            started = false;
            menu.Hide();
            guide.SetSteps(preview.BuildGuideSteps());
            hud.ShowGuide();
        }

        private Transform CreateHand(string objectName, Vector3 position)
        {
            Transform hand = new GameObject(objectName).transform;
            hand.SetParent(preview.transform, false);
            hand.localPosition = position;
            return hand;
        }

        private void Begin()
        {
            leftTargets = 0;
            rightTargets = 0;
            started = true;
            pendingScreenshot = null;
            hud.BeginWithSide(StorySide.Right, 1);
        }

        private void Submit(StorySide side, bool missed)
        {
            bool isLeft = side == StorySide.Left;
            int index = isLeft ? leftTargets++ : rightTargets++;
            if (missed)
            {
                StoryActionBus.RaiseTargetMiss(index);
            }
            else
            {
                StoryActionBus.RaiseTargetHit(index, isLeft);
            }

            if (captureFeedback)
            {
                // Capture the timeout promptly, or wait until the food has landed.
                pendingScreenshot = missed ? "timeout" : "hit";
                screenshotTime = Time.time + (missed ? 0.1f : 0.85f);
            }
        }

        private static void SaveScreenshot(string kind)
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".screenshots", "RescueFeed"));
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, $"RescueFeed_{kind}_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log($"Game 画面将保存到 {path}");
        }
    }
}
