using System.Collections.Generic;
using Group07.Story;
using Group07.Story.UI;
using UnityEngine;

namespace Group07.Chains
{
    public sealed class MarketRestockFlow : StoryFlowBase, IStoryGuideProvider
    {
        private const int SlotsPerSide = 4;
        private const int ProductCount = SlotsPerSide * 2;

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
        private bool recycling;
        private bool ownsStage;
        private bool ownsRecording;

        public override string ChainId => "Market_Restock";
        public override string DisplayName => "营业前理货 · 上架 8 件、回收 2 盒";
        public override int TargetCount => ProductCount + 2;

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
            new StoryGuidePanel.GuideStep { title = "前屈补货", body = "拿起商品，向前抬臂送到亮起的托盘，松手上架。左右各补 4 件。" },
            new StoryGuidePanel.GuideStep { title = "内旋回收", body = "补货结束后从取货筐拿起空盒，贴肘沿亮点向内转，到回收筐后松手。" },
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
            task.Initialize(context.mainCamera, font, store, SlotsPerSide, ArmLength,
                StartStage, RecordPlacement, Leave, FindWrist(csv.tf_handL), FindWrist(csv.tf_handR));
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

        private BoxCollider[][] StartStage(bool recycle, bool desktop, Transform heading)
        {
            recycling = recycle;
            action.OnSceneInit(recycle ? ActionAnim.TiCeNXuan_Both : ActionAnim.QianQu, difficulty, SlotsPerSide,
                null, string.Empty, 0);
            ownsStage = true;
            action.handIndex = "Double";
            action.actName = recycle ? "体侧内旋" : "前屈";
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
                MakeRoute(0, recycle, desktop, heading, spine, recycle ? csv.tf_elbowL : csv.tf_shoulderL, armLength),
                MakeRoute(1, recycle, desktop, heading, spine, recycle ? csv.tf_elbowR : csv.tf_shoulderR, armLength)
            };
        }

        private static BoxCollider[] MakeRoute(int sideIndex, bool recycle, bool desktop, Transform heading,
            Transform spine, Transform joint, float armLength)
        {
            float side = sideIndex == 0 ? -1f : 1f;
            Transform parent = desktop || spine == null ? heading : spine;
            var route = new GameObject(sideIndex == 0 ? "左手动作路径" : "右手动作路径").transform;
            route.SetParent(parent, false);
            var targets = new BoxCollider[SlotsPerSide + 1];
            float radius = recycle ? (armLength / 100f + .02f) * .5f : armLength / 100f;
            Vector3 pivot = desktop ? Vector3.zero : joint.position;
            if (!desktop && !recycle) pivot += heading.right * (side * .05f);
            Quaternion direction = Quaternion.Euler(90f, 0f, 0f);

            for (int index = 0; index < targets.Length; index++)
            {
                if (recycle)
                {
                    // Three pitch steps followed by two mirrored inward steps, as in TiCeNX.
                    direction *= index < 3 ? Quaternion.Euler(-30f, 0f, 0f) : Quaternion.Euler(0f, -side * 20f, 0f);
                }
                else direction = Quaternion.Euler(90f - index * 30f, 0f, 0f);

                var target = new GameObject("理货定位 " + index).transform;
                target.SetParent(route, false);
                target.SetPositionAndRotation(desktop ? DesktopPoint(heading, side, index, recycle)
                    : pivot + heading.rotation * (direction * Vector3.forward * radius), heading.rotation);
                var box = target.gameObject.AddComponent<BoxCollider>();
                box.size = Vector3.one * .10f;
                box.isTrigger = true;
                box.enabled = false;
                targets[index] = box;
            }

            return targets;
        }

        private static Vector3 DesktopPoint(Transform heading, float side, int index, bool recycle)
        {
            return heading.TransformPoint(recycle
                ? new Vector3(side * (.66f - index * .125f), -.46f + Mathf.Min(index, 2) * .12f, 1.68f)
                : new Vector3(side * (index == 0 ? .48f : .52f), -.49f + index * .19f, 1.62f));
        }

        private void RecordPlacement(int side, int index, int count, bool stageFinished)
        {
            if (side == 0) action.triggerIndex_L = index;
            else action.triggerIndex_R = index;
            action.score = count;
            if (ownsRecording) csv.RecFIT("NONE");
            if (stageFinished) StopRecording();
            StoryActionBus.RaiseTargetHit(recycling ? ProductCount + side + 1 : side * SlotsPerSide + index, side == 0);
        }

        public override void OnRoundComplete(StoryRoundResult result)
        {
            StopRecording();
            if (action != null) action.actName = "超市理货";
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
