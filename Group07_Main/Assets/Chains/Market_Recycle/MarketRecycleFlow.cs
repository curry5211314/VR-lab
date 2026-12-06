using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Group07.ActionCore;
using Group07.Story;
using Group07.Story.UI;
using UnityEngine;

namespace Group07.Chains
{
    /// <summary>
    /// 超市 - 回收整理（体侧内旋链路，左右双侧共 10 个目标）。
    /// 命中把对应回收物送进回收机并推进 S0→S1→S2，完成进入 S3（回收机出票）。
    /// 失误只提示，不扣进度、不倒退阶段；所有表现都限制在本链路 prefab 内。
    /// </summary>
    public class MarketRecycleFlow : StoryFlowBase, IStoryGuideProvider
    {
        [SerializeField] private TiCeNActionAdapter actionAdapter;

        [Header("回收物（顺序：L0-L4, R0-R4，共 10 个）")]
        [SerializeField] private Transform[] recyclables = new Transform[10];

        [Header("反馈（可选）")]
        [SerializeField] private AudioSource feedbackAudio;
        [SerializeField] private AudioClip hitClip;
        [SerializeField] private AudioClip missClip;
        [SerializeField] private AudioClip completeClip;
        [SerializeField] private GameObject missHint;
        [SerializeField] private GameObject hitEffect;
        [SerializeField] private float hitEffectScale = 0.6f;
        [SerializeField] private GameObject stageEffect;
        [SerializeField] private Transform stageEffectAnchor;

        [Header("阶段表现（可选）")]
        [SerializeField] private GameObject clutterEffect;      // S0 散落杂物 / 灰尘
        [SerializeField] private Transform machinePulse;        // 回收机外观，命中时轻微脉冲
        [SerializeField] private Light stageLight;
        [SerializeField] private Color idleLightColor = new Color(0.95f, 0.52f, 0.30f);
        [SerializeField] private Color doneLightColor = new Color(0.45f, 1f, 0.62f);
        [SerializeField] private float idleIntensity = 0.7f;
        [SerializeField] private float doneIntensity = 1.5f;

        [Header("引导示范（可选）")]
        [SerializeField] private GameObject guideDemo;
        [SerializeField] private Transform guideForearmLeft;
        [SerializeField] private Transform guideForearmRight;
        [SerializeField] private float guideSweepOut = -20f;
        [SerializeField] private float guideSweepIn = 35f;
        [SerializeField] private float guideSweepDuration = 1.2f;

        [Header("引导语音（可选，未配置时纯字幕）")]
        [SerializeField] private AudioClip guideVoiceStep0;
        [SerializeField] private AudioClip guideVoiceStep1;
        [SerializeField] private AudioClip guideVoiceStep2;

        private StoryStateController state;
        private int hitCount;
        private Coroutine missRoutine;
        private Vector3[] restPositions;
        private Vector3[] restScales;

        public override string ChainId => "Market_Recycle";
        public override string DisplayName => "回收";
        public override int TargetCount => 10; // 左右各 5 个内旋目标

        public List<StoryGuidePanel.GuideStep> BuildGuideSteps()
        {
            return new List<StoryGuidePanel.GuideStep>
            {
                new StoryGuidePanel.GuideStep
                {
                    title = "情境：打烊前的回收区",
                    body = "收银台旁的回收机卡住了，十件可回收物散落在分拣台上。请把它们送回回收机，让超市恢复整洁。",
                    voice = guideVoiceStep0
                },
                new StoryGuidePanel.GuideStep
                {
                    title = "动作：体侧内旋",
                    body = "双臂贴身、屈肘约 90°，前臂向内旋转，依次触碰身体两侧亮起的回收格。可先跟着场内的蓝色示范手臂做一次。",
                    voice = guideVoiceStep1
                },
                new StoryGuidePanel.GuideStep
                {
                    title = "失误：只提示不扣进度",
                    body = "保持上臂贴身；超时没碰到目标只会提示，不扣进度。左右手交替完成全部 10 个目标。",
                    voice = guideVoiceStep2
                }
            };
        }

        private void Awake()
        {
            CacheRestTransform();
            ShowGuideDemo();
        }

        public override void BindContext(StoryContext context)
        {
            state = context != null ? context.stateController : null;
            if (state == null && context != null)
            {
                state = context.GetComponent<StoryStateController>();
            }
        }

        public override void OnRoundStart(StorySide side, int difficulty)
        {
            hitCount = 0;
            HideGuideDemo();
            HideMissHint();
            ResetRecyclables();
            ResetVisuals();

            if (clutterEffect != null)
            {
                clutterEffect.SetActive(true);
            }
            if (state != null)
            {
                state.ResetToStart();
            }
            if (actionAdapter == null)
            {
                actionAdapter = GetComponent<TiCeNActionAdapter>();
            }
            if (actionAdapter != null)
            {
                actionAdapter.BeginAction(difficulty);
            }
        }

        public override void OnTargetHit(StoryHitInfo hit)
        {
            hitCount++;

            int newStage = -1;
            if (hitCount == 3)
            {
                newStage = 1;
            }
            else if (hitCount == 6)
            {
                newStage = 2;
            }

            // 先做反馈（此时回收物还在原位），再把它收进回收机
            PlayHitReaction(hit.side, hit.index);
            CollectRecyclable(hit.side, hit.index);

            if (newStage >= 0)
            {
                if (state != null)
                {
                    state.SetStage(newStage);
                }
                ApplyStageVisual(newStage, false);
                if (clutterEffect != null)
                {
                    clutterEffect.SetActive(false);
                }
                SpawnStageEffect();
            }
        }

        public override void OnTargetMiss(int index)
        {
            PlayClip(missClip);
            ShowMissHint();
            Debug.Log("[MarketRecycleFlow] 失误提示：保持上臂贴身，前臂向内旋转。");
        }

        public override void OnRoundComplete(StoryRoundResult result)
        {
            HideMissHint();
            PlayClip(completeClip);
            SpawnStageEffect();
            if (state != null)
            {
                state.SetStage(3);
            }
            ApplyStageVisual(3, false);
            if (clutterEffect != null)
            {
                clutterEffect.SetActive(false);
            }
            if (machinePulse != null)
            {
                machinePulse.DOKill();
                machinePulse.localScale = Vector3.one;
                machinePulse.DOPunchScale(Vector3.one * 0.08f, 0.5f, 4, 0.4f);
            }
        }

        public override void OnRoundAbort()
        {
            HideMissHint();
            ResetRecyclables();
            ResetVisuals();
            if (clutterEffect != null)
            {
                clutterEffect.SetActive(true);
            }
            if (state != null)
            {
                state.ResetToStart();
            }
        }

        /// <summary>命中反馈：粒子、回收机脉冲、音效。</summary>
        private void PlayHitReaction(StorySide side, int index)
        {
            Transform item = GetRecyclable(side, index);
            if (hitEffect != null && item != null)
            {
                GameObject fx = Instantiate(hitEffect, item.position, Quaternion.identity);
                fx.transform.localScale = Vector3.one * hitEffectScale;
                Destroy(fx, 2f);
            }
            if (machinePulse != null)
            {
                machinePulse.DOKill();
                machinePulse.localScale = Vector3.one;
                machinePulse.DOPunchScale(Vector3.one * 0.04f, 0.25f, 3, 0.5f);
            }
            PlayClip(hitClip);
        }

        /// <summary>命中后把回收物上抛、缩小并隐藏，等效于「被回收机吸走」。</summary>
        private void CollectRecyclable(StorySide side, int index)
        {
            Transform item = GetRecyclable(side, index);
            if (item == null)
            {
                return;
            }
            item.DOKill();
            Sequence seq = DOTween.Sequence();
            seq.Append(item.DOLocalMoveY(item.localPosition.y + 0.25f, 0.18f).SetEase(Ease.OutQuad));
            seq.Join(item.DOScale(Vector3.one * 0.001f, 0.22f).SetEase(Ease.InBack));
            seq.OnComplete(() =>
            {
                if (item != null)
                {
                    item.gameObject.SetActive(false);
                }
            });
        }

        /// <summary>阶段恢复 / 完成时在回收机处播放一次暖色粒子。</summary>
        private void SpawnStageEffect()
        {
            if (stageEffect == null)
            {
                return;
            }
            Transform anchor = stageEffectAnchor != null
                ? stageEffectAnchor
                : (machinePulse != null ? machinePulse : transform);
            GameObject fx = Instantiate(stageEffect, anchor.position, Quaternion.identity);
            Destroy(fx, 3f);
        }

        private void ApplyStageVisual(int stage, bool instant)
        {
            if (stageLight == null)
            {
                return;
            }
            float t = Mathf.Clamp01(stage / 3f);
            Color color = Color.Lerp(idleLightColor, doneLightColor, t);
            float intensity = Mathf.Lerp(idleIntensity, doneIntensity, t);
            stageLight.DOKill();
            if (instant)
            {
                stageLight.color = color;
                stageLight.intensity = intensity;
            }
            else
            {
                stageLight.DOColor(color, 0.4f);
                stageLight.DOIntensity(intensity, 0.4f);
            }
        }

        private void ResetVisuals()
        {
            ApplyStageVisual(0, true);
            if (machinePulse != null)
            {
                machinePulse.DOKill();
                machinePulse.localScale = Vector3.one;
            }
        }

        // ---------- 回收物索引与复位 ----------

        private void CacheRestTransform()
        {
            if (recyclables == null || recyclables.Length == 0)
            {
                return;
            }
            restPositions = new Vector3[recyclables.Length];
            restScales = new Vector3[recyclables.Length];
            for (int i = 0; i < recyclables.Length; i++)
            {
                if (recyclables[i] == null)
                {
                    continue;
                }
                restPositions[i] = recyclables[i].localPosition;
                restScales[i] = recyclables[i].localScale;
            }
        }

        /// <summary>回收物索引：左侧 0–4，右侧 5–9，与 Star 的 index 一一对应。</summary>
        private Transform GetRecyclable(StorySide side, int index)
        {
            if (recyclables == null || recyclables.Length == 0)
            {
                return null;
            }
            int offset = side == StorySide.Left ? 0 : 5;
            int i = Mathf.Clamp(offset + index, 0, recyclables.Length - 1);
            return recyclables[i];
        }

        private void ResetRecyclables()
        {
            if (recyclables == null)
            {
                return;
            }
            for (int i = 0; i < recyclables.Length; i++)
            {
                Transform item = recyclables[i];
                if (item == null)
                {
                    continue;
                }
                item.DOKill();
                item.gameObject.SetActive(true);
                if (restPositions != null && i < restPositions.Length)
                {
                    item.localPosition = restPositions[i];
                }
                if (restScales != null && i < restScales.Length)
                {
                    item.localScale = restScales[i];
                }
            }
        }

        // ---------- 音效与失误提示 ----------

        private void PlayClip(AudioClip clip)
        {
            if (feedbackAudio != null && clip != null)
            {
                feedbackAudio.PlayOneShot(clip);
            }
        }

        private void ShowMissHint()
        {
            if (missHint == null)
            {
                return;
            }
            if (missRoutine != null)
            {
                StopCoroutine(missRoutine);
            }
            missRoutine = StartCoroutine(ShowMissHintRoutine());
        }

        private IEnumerator ShowMissHintRoutine()
        {
            missHint.SetActive(true);
            yield return new WaitForSeconds(2f);
            missHint.SetActive(false);
            missRoutine = null;
        }

        private void HideMissHint()
        {
            if (missRoutine != null)
            {
                StopCoroutine(missRoutine);
                missRoutine = null;
            }
            if (missHint != null)
            {
                missHint.SetActive(false);
            }
        }

        // ---------- 引导示范 ----------

        /// <summary>引导阶段的简化示范：两只手臂前臂来回内旋，开始后隐藏。</summary>
        private void ShowGuideDemo()
        {
            if (guideDemo != null)
            {
                guideDemo.SetActive(true);
            }
            StartGuideSweep(guideForearmLeft, 1f);
            StartGuideSweep(guideForearmRight, -1f);
        }

        private void StartGuideSweep(Transform pivot, float direction)
        {
            if (pivot == null)
            {
                return;
            }
            pivot.DOKill();
            pivot.localRotation = Quaternion.Euler(0f, guideSweepOut * direction, 0f);
            pivot.DOLocalRotate(new Vector3(0f, guideSweepIn * direction, 0f), guideSweepDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }

        private void HideGuideDemo()
        {
            if (guideDemo != null)
            {
                guideDemo.SetActive(false);
            }
            if (guideForearmLeft != null)
            {
                guideForearmLeft.DOKill();
            }
            if (guideForearmRight != null)
            {
                guideForearmRight.DOKill();
            }
        }
    }
}
