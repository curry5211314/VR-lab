using DG.Tweening;
using UnityEngine;

namespace Group07.Chains
{
    /// <summary>
    /// 小鹿恢复表现（卧姿原地微动作版）：
    /// S1 抬头 → S2 抬头并淡化约一半伤口贴花 → S3 前肢抬离草垫、轻微颤抖、伤口贴花全部褪去。
    /// 模型绑定姿态即卧姿，且后腿骨骼存在 FK/IK 拆分的蒙皮缺陷，因此不再做四脚站立；
    /// S3 仅用前腿抬起 + 躯体轻颤来表现「虚弱地想把前肢撑起来」。
    /// liftRotations 烘焙的是「前腿抬离草垫」的目标姿态（含抬头），其余骨骼保持躺卧。
    /// </summary>
    public class DeerRecoveryPose : MonoBehaviour
    {
        [Header("绑定（编辑期烘焙的抬前腿目标）")]
        [SerializeField] private Transform root;
        [SerializeField] private DeerIdleMotion idleMotion;
        [SerializeField] private Transform[] bones = new Transform[0];
        [SerializeField] private Quaternion[] liftRotations = new Quaternion[0];
        [SerializeField] private int[] headChainIndices = new int[0];
        [SerializeField] private Renderer[] hideOnStand = new Renderer[0];

        [Header("节奏")]
        [SerializeField] private float headUpBlend = 0.6f;
        [SerializeField] private float headUpDuration = 0.8f;
        [SerializeField] private float liftDuration = 0.9f;

        [Header("颤抖（S3 保持时）")]
        [SerializeField] private float trembleAmplitude = 0.006f;
        [SerializeField] private float trembleSpeed = 42f;

        private Quaternion[] restRotations;
        private Vector3 restRootPosition;
        private Quaternion restRootRotation;
        private Tween decalTween;
        private int currentStage;

        public bool IsTransitioning { get; private set; }

        private void Awake()
        {
            CacheRest();
        }

        private void CacheRest()
        {
            restRotations = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                restRotations[i] = bones[i] != null ? bones[i].localRotation : Quaternion.identity;
            }

            if (root != null)
            {
                restRootPosition = root.localPosition;
                restRootRotation = root.localRotation;
            }
        }

        /// <summary>由 DeerCareFlow 在命中/完成时调用：1 抬头、2 抬头+淡化半贴花、3 抬前腿+颤抖+贴花全褪、0 复位。</summary>
        public void SetStage(int stage, bool instant = false)
        {
            if (stage <= 0)
            {
                ResetToRest(instant);
                return;
            }

            if (restRotations == null || restRotations.Length != bones.Length)
            {
                CacheRest();
            }

            if (stage == 1)
            {
                if (currentStage >= 2)
                {
                    return;
                }

                currentStage = 1;
                PlayHeadUp(instant);
            }
            else if (stage == 2)
            {
                if (currentStage >= 2)
                {
                    return;
                }

                currentStage = 2;
                PlayHeadUp(instant);
                SetDecalFraction(0.5f, instant ? 0f : headUpDuration * 0.6f);
            }
            else
            {
                currentStage = 3;
                PlayHeadUp(instant);
                PlayLift(instant);
                SetDecalFraction(1f, instant ? 0f : liftDuration * 0.7f);
            }
        }

        public void ResetToRest(bool instant)
        {
            KillTweens();
            currentStage = 0;
            IsTransitioning = false;

            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] != null)
                {
                    bones[i].localRotation = restRotations[i];
                }
            }

            if (root != null)
            {
                root.localPosition = restRootPosition;
                root.localRotation = restRootRotation;
            }

            SetDecalFraction(0f, 0f);
            ResumeIdleMotion();
        }

        private void PlayHeadUp(bool instant)
        {
            float duration = instant ? 0f : headUpDuration;
            Quaternion[] headTargets = HasPose(liftRotations) ? liftRotations : restRotations;

            for (int i = 0; i < headChainIndices.Length; i++)
            {
                int index = headChainIndices[i];
                if (index < 0 || index >= bones.Length || bones[index] == null)
                {
                    continue;
                }

                Quaternion target = Quaternion.Slerp(restRotations[index], headTargets[index], headUpBlend);
                bones[index].DOKill();
                if (duration <= 0f)
                {
                    bones[index].localRotation = target;
                }
                else
                {
                    bones[index].DOLocalRotateQuaternion(target, duration).SetEase(Ease.OutCubic);
                }
            }
        }

        /// <summary>S3：身体仍卧着，只把前腿抬离草垫（过渡到 liftRotations），完成后由 Update 驱动轻微颤抖。</summary>
        private void PlayLift(bool instant)
        {
            float duration = instant ? 0f : liftDuration;
            SuspendIdleMotion();

            if (!HasPose(liftRotations))
            {
                FinishLift();
                return;
            }

            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == null)
                {
                    continue;
                }

                Quaternion target = liftRotations[i];
                bones[i].DOKill();
                if (duration <= 0f)
                {
                    bones[i].localRotation = target;
                }
                else
                {
                    bones[i].DOLocalRotateQuaternion(target, duration).SetEase(Ease.InOutCubic);
                }
            }

            if (root == null || duration <= 0f)
            {
                FinishLift();
                return;
            }

            IsTransitioning = true;
            // 用一个极短延时把 IsTransitioning 复位，随后 Update 接管颤抖；不与骨骼 tween 冲突。
            DOTween.Sequence().AppendInterval(duration).OnComplete(FinishLift);
        }

        private void FinishLift()
        {
            IsTransitioning = false;
        }

        private void Update()
        {
            // S3 站定后，让整只鹿极轻地高频颤抖，表现虚弱。
            if (root == null || currentStage < 3 || IsTransitioning)
            {
                return;
            }

            float t = Time.time * trembleSpeed;
            float a = trembleAmplitude;
            root.localPosition = restRootPosition + new Vector3(Mathf.Sin(t) * a, 0f, Mathf.Sin(t * 0.77f + 1.3f) * a * 0.6f);
            root.localRotation = Quaternion.AngleAxis(Mathf.Sin(t * 1.13f) * 0.7f, Vector3.forward) * restRootRotation;
        }

        private void SuspendIdleMotion()
        {
            if (idleMotion != null)
            {
                idleMotion.enabled = false;
            }
        }

        private void ResumeIdleMotion()
        {
            if (idleMotion != null)
            {
                idleMotion.Rebase();
                idleMotion.enabled = true;
            }
        }

        private bool HasPose(Quaternion[] pose)
        {
            return pose != null && pose.Length == bones.Length;
        }

        private void KillTweens()
        {
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] != null)
                {
                    bones[i].DOKill();
                }
            }

            if (root != null)
            {
                root.DOKill();
            }

            if (decalTween != null && decalTween.IsActive())
            {
                decalTween.Kill();
            }
        }

        /// <summary>按比例显隐贴花：0 全可见、0.5 隐藏前一半、1 全部隐藏。</summary>
        private void SetDecalFraction(float fraction, float delay)
        {
            if (hideOnStand == null || hideOnStand.Length == 0)
            {
                return;
            }

            if (decalTween != null && decalTween.IsActive())
            {
                decalTween.Kill();
            }

            if (delay <= 0f)
            {
                ApplyDecalFraction(fraction);
                return;
            }

            decalTween = DOVirtual.DelayedCall(delay, delegate { ApplyDecalFraction(fraction); });
        }

        private void ApplyDecalFraction(float fraction)
        {
            int count = hideOnStand.Length;
            int hideCount = Mathf.Clamp(Mathf.RoundToInt(count * Mathf.Clamp01(fraction)), 0, count);

            for (int i = 0; i < count; i++)
            {
                if (hideOnStand[i] != null)
                {
                    hideOnStand[i].enabled = i >= hideCount;
                }
            }
        }
    }
}
