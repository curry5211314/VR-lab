using System.Collections;
using System.Collections.Generic;
using Group07.ActionCore;
using Group07.Story;
using Group07.Story.UI;
using UnityEngine;

namespace Group07.Chains
{
    /// <summary>
    /// 野生动物救助站 - 投喂（前屈链路）。
    /// </summary>
    public class RescueFeedFlow : StoryFlowBase, IStoryGuideProvider
    {
        private const float FlightDuration = 0.65f;
        private const float DropStart = 0.72f;
        private const float HintDuration = 2.5f;

        [SerializeField] private QianQuActionAdapter actionAdapter;
        [SerializeField] private Transform foodRoot;
        [SerializeField] private Transform foodTemplate;
        [SerializeField] private GameObject missHint;

        private StoryContext context;
        private Coroutine missHintRoutine;
        private int nextFoodSlot;

        public override string ChainId => "Rescue_Feed";
        public override string DisplayName => "投喂";
        public override int TargetCount => 16; // 左右各 8 个前屈目标

        public List<StoryGuidePanel.GuideStep> BuildGuideSteps()
        {
            return new List<StoryGuidePanel.GuideStep>
            {
                new StoryGuidePanel.GuideStep
                {
                    title = "给小鹿喂食",
                    body = "小鹿在等今天的食物。每碰到一颗亮起的星星，就有一份食物落进食盆。"
                },
                new StoryGuidePanel.GuideStep
                {
                    title = "向前抬臂",
                    body = "站稳，躯干保持直立。抬起亮星同侧的手臂，向前够到目标，再跟随下一颗星星。"
                },
                new StoryGuidePanel.GuideStep
                {
                    title = "查看投喂点",
                    body = "超时会亮起食盆旁的投喂点提示，本次不计入有效投喂。跟随下一颗亮星继续。"
                }
            };
        }

        public override void BindContext(StoryContext storyContext)
        {
            context = storyContext;
        }

        public override void OnRoundStart(StorySide side, int difficulty)
        {
            ResetPresentation();

            if (actionAdapter == null)
            {
                actionAdapter = GetComponent<QianQuActionAdapter>();
            }

            if (actionAdapter != null)
            {
                actionAdapter.BeginAction(difficulty);
            }
        }

        public override void OnTargetHit(StoryHitInfo hit)
        {
            if (foodRoot == null || foodTemplate == null)
            {
                return;
            }

            int slot = nextFoodSlot++;
            bool isLeft = hit.side == StorySide.Left;
            Transform hand = context == null ? null : (isLeft ? context.leftHand : context.rightHand);
            Vector3 launch = hand != null
                ? foodRoot.InverseTransformPoint(hand.position) + new Vector3(0f, 0.06f, 0.10f)
                : new Vector3(isLeft ? -0.28f : 0.28f, 0.30f, -0.50f);

            Transform food = Instantiate(foodTemplate, foodRoot, false);
            food.localPosition = launch;
            food.gameObject.SetActive(true);
            StartCoroutine(FlyIntoBowl(food, launch, slot));
        }

        public override void OnTargetMiss(int index)
        {
            if (missHint == null)
            {
                return;
            }

            if (missHintRoutine != null)
            {
                StopCoroutine(missHintRoutine);
            }

            missHint.SetActive(true);
            missHintRoutine = StartCoroutine(HideMissHintAfterDelay());
        }

        public override void OnRoundAbort()
        {
            ResetPresentation();
        }

        private static IEnumerator FlyIntoBowl(Transform food, Vector3 launch, int slot)
        {
            // Spread the food through the bowl so each successful hit leaves something visible.
            int layer = slot / 8;
            float heading = (slot % 8) * 45f + layer * 22.5f;
            float radius = 0.095f + layer * 0.035f;
            Vector3 landing = Quaternion.Euler(0f, heading, 0f)
                * new Vector3(radius, 0.034f + layer * 0.023f, 0f);
            Vector3 aboveBowl = new Vector3(landing.x, 0.24f, landing.z);
            Quaternion landedRotation = Quaternion.Euler(12f, heading, 18f);

            for (float elapsed = 0f; elapsed < FlightDuration; elapsed += Time.deltaTime)
            {
                float progress = elapsed / FlightDuration;
                if (progress < DropStart)
                {
                    float travel = progress / DropStart;
                    food.localPosition = Vector3.Lerp(launch, aboveBowl, travel)
                        + Vector3.up * (Mathf.Sin(travel * Mathf.PI) * 0.22f);
                }
                else
                {
                    float drop = (progress - DropStart) / (1f - DropStart);
                    food.localPosition = Vector3.Lerp(aboveBowl, landing, drop * drop);
                }

                food.localRotation = landedRotation * Quaternion.Euler(360f * progress, 0f, 0f);
                yield return null;
            }

            food.localPosition = landing;
            food.localRotation = landedRotation;
        }

        private IEnumerator HideMissHintAfterDelay()
        {
            yield return new WaitForSeconds(HintDuration);
            missHint.SetActive(false);
            missHintRoutine = null;
        }

        private void ResetPresentation()
        {
            StopAllCoroutines();
            missHintRoutine = null;
            nextFoodSlot = 0;

            if (missHint != null)
            {
                missHint.SetActive(false);
            }

            if (foodRoot != null)
            {
                foreach (Transform food in foodRoot)
                {
                    food.gameObject.SetActive(false);
                    Destroy(food.gameObject);
                }
            }
        }
    }
}
