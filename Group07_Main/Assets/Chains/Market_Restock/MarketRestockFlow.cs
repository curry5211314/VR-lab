using System.Collections.Generic;
using Group07.Story;
using Group07.Story.UI;
using UnityEngine;

namespace Group07.Chains
{
    public sealed class MarketRestockFlow : StoryFlowBase, IStoryGuideProvider
    {
        private const int SlotsPerSide = 4;
        private static readonly float[] TimeLimits = { 8f, 6f, 4f };

        [SerializeField] private MarketRestockWorld storePrefab;
        [SerializeField] private Font font;

        private StoryContext context;
        private StoryRoundController round;
        private StoryAppController app;
        private MarketRestockWorld store;
        private GameObject hiddenBackdrop;
        private MarketRestockTask task;
        private DoubleSpace2Csv csv;
        private MainControl action;
        private int difficulty;
        private bool ownsStage;
        private bool ownsRecording;

        public override string ChainId => "Market_Restock";
        public override string DisplayName => "前屈补货";
        public override int TargetCount => SlotsPerSide * 2;

        private int ArmLength => action.shoulderLength > 0 ? action.shoulderLength
            : Mathf.Max(1, Mathf.RoundToInt(PlayerPrefs.GetFloat("shoulderLeng", 60f)));

        public override void BindContext(StoryContext storyContext)
        {
            context = storyContext;
            round = context != null ? context.GetComponent<StoryRoundController>() : null;
            app = context != null ? context.GetComponent<StoryAppController>() : null;
        }

        public List<StoryGuidePanel.GuideStep> BuildGuideSteps() => new List<StoryGuidePanel.GuideStep>
        {
            new StoryGuidePanel.GuideStep { title = "前屈补货", body = "拿起商品，向前抬臂送到亮起的托盘，松手上架。左右各有 4 个货位。" },
            new StoryGuidePanel.GuideStep { title = "留意空位", body = "从拿起商品开始计时。超时会标出未填的货位，这次不计入上架数，随后继续下一个货位。" },
#if UNITY_EDITOR
            new StoryGuidePanel.GuideStep { title = "桌面试玩", body = "按住鼠标左键拖动物品，到目的地再松开。" }
#else
            new StoryGuidePanel.GuideStep { title = "头显操作", body = "完成身体追踪校准，用对应手柄侧握键拿取和松开。" }
#endif
        };

        public override void OnRoundStart(StorySide side, int level)
        {
            ClearShift();
            action = MainControl._instance;
            csv = DoubleSpace2Csv._instance;
            if (context == null || context.mainCamera == null || round == null || app == null
                || action == null || csv == null || storePrefab == null || !storePrefab.HasShelfSlots(SlotsPerSide))
            {
                Debug.LogError("[Market] 理货场景缺少任务绑定。", this);
                round?.Abort();
                if (app != null) app.LoadTheme(StoryTheme.Market);
                return;
            }

            difficulty = Mathf.Clamp(level, 0, 2);
            csv.StopRecording();
            RetirePreviousTargets(action.StarLs);
            RetirePreviousTargets(action.StarRs);
            var bindings = context.GetComponent<MarketSceneBindings>();
            GameObject backdrop = bindings != null ? bindings.LegacyBackdrop : null;
            if (backdrop != null && backdrop.activeSelf)
            {
                hiddenBackdrop = backdrop;
                hiddenBackdrop.SetActive(false);
            }
            store = Instantiate(storePrefab, transform);
            task = store.gameObject.AddComponent<MarketRestockTask>();
            task.Initialize(context.mainCamera, font, store, SlotsPerSide, ArmLength, TimeLimits[difficulty],
                StartStage, RecordAttempt, Leave, FindWrist(csv.tf_handL), FindWrist(csv.tf_handR));
        }

        private static Collider FindWrist(Transform joint) => joint != null ? joint.GetComponentInChildren<Collider>() : null;

        private static void RetirePreviousTargets(List<Star> targets)
        {
            foreach (Star target in targets)
            {
                if (target == null) continue;
                target.gameObject.SetActive(false);
                Destroy(target.gameObject);
            }
            targets.Clear();
        }

        private BoxCollider[][] StartStage(bool desktop, Transform heading)
        {
            action.OnSceneInit(ActionAnim.QianQu, difficulty, SlotsPerSide, null, string.Empty, 0);
            ownsStage = true;
            action.handIndex = "Double";
            action.actName = "前屈";
            int armLength = ArmLength;
            if (!desktop)
            {
                csv.SetStartData(action.actName, difficulty, armLength, action.handIndex);
                ownsRecording = true;
            }

            Transform spine = action.starCreater_L_tcNx != null ? action.starCreater_L_tcNx.tf_center_sp1 : null;
            if (spine == null) spine = context.bodyRoot;
            return new[]
            {
                MakeRoute(0, desktop, heading, spine, csv.tf_shoulderL, armLength),
                MakeRoute(1, desktop, heading, spine, csv.tf_shoulderR, armLength)
            };
        }

        private static BoxCollider[] MakeRoute(int sideIndex, bool desktop, Transform heading,
            Transform spine, Transform joint, float armLength)
        {
            float side = sideIndex == 0 ? -1f : 1f;
            Transform parent = desktop || spine == null ? heading : spine;
            var route = new GameObject(sideIndex == 0 ? "左手动作路径" : "右手动作路径").transform;
            route.SetParent(parent, false);
            var targets = new BoxCollider[SlotsPerSide + 1];
            float radius = armLength / 100f;
            Vector3 pivot = desktop ? Vector3.zero : joint.position + heading.right * (side * .05f);

            for (int index = 0; index < targets.Length; index++)
            {
                Quaternion direction = Quaternion.Euler(90f - index * 30f, 0f, 0f);

                var target = new GameObject("理货定位 " + index).transform;
                target.SetParent(route, false);
                target.SetPositionAndRotation(desktop ? DesktopPoint(heading, side, index)
                    : pivot + heading.rotation * (direction * Vector3.forward * radius), heading.rotation);
                var box = target.gameObject.AddComponent<BoxCollider>();
                box.size = Vector3.one * .10f;
                box.isTrigger = true;
                box.enabled = false;
                targets[index] = box;
            }

            return targets;
        }

        private static Vector3 DesktopPoint(Transform heading, float side, int index)
        {
            return heading.TransformPoint(new Vector3(side * (index == 0 ? .48f : .52f), -.49f + index * .19f, 1.62f));
        }

        private void RecordAttempt(int side, int index, int count, bool hit)
        {
            if (side == 0) action.triggerIndex_L = index;
            else action.triggerIndex_R = index;
            action.score = count;
            if (ownsRecording) csv.RecFIT("NONE");
            int targetId = side * SlotsPerSide + index;
            if (hit) StoryActionBus.RaiseTargetHit(targetId, side == 0);
            else StoryActionBus.RaiseTargetMiss(targetId);
        }

        public override void OnRoundComplete(StoryRoundResult result)
        {
            StopRecording();
        }

        public override void OnRoundAbort() => ClearShift();

        private void Leave()
        {
            round.Abort();
            app.LoadTheme(StoryTheme.Market);
        }

        private void StopRecording()
        {
            if (!ownsStage) return;
            if (ownsRecording && csv != null) csv.StopRecording();
            ownsRecording = false;
            if (action != null) action.isGaming = false;
            ownsStage = false;
        }

        private void ClearShift()
        {
            StopRecording();
            if (hiddenBackdrop != null) hiddenBackdrop.SetActive(true);
            hiddenBackdrop = null;
            if (task != null) task.enabled = false;
            if (store == null) return;
            store.gameObject.SetActive(false);
            Destroy(store.gameObject);
            store = null;
            task = null;
        }

        private void OnDestroy() => ClearShift();
    }
}
