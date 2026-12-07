# 回收整理（Market_Recycle）素材清单
> 链路：`Market_Recycle`（超市 · 体侧内旋双侧 10 目标）
> 负责人：杨秉润
> 版本：v1.0（2026-12-06）
> 用途：先占位跑通 S0–S3 与结算，再逐步替换正式素材

---

## 0. 当前落地状态（2026-12-07）

占位素材已全部生成并接进 prefab，链路可进 Play 走完整流程；下表「状态」列即为本次回写结果。

| 已落地 | 位置 |
| --- | --- |
| 9 个材质 | `Assets/Chains/Market_Recycle/Art/Materials/`（`MR_Mat_MachineBody/Panel/SortingTable/RecyclableBox/RecyclableCan/RecyclableBottle/GhostArm/Indicator/MissHintPanel/VfxWhite`） |
| 2 个粒子 prefab | `Assets/Chains/Market_Recycle/Art/Prefabs/MR_VFX_Hit.prefab`、`MR_VFX_Stage.prefab` |
| 链路 prefab | `Assets/Chains/Market_Recycle/Market_Recycle.prefab`，38 节点 / 16 子物体，10 件回收物、指示灯、提示牌、幽灵手已接线 |
| 生成器 | `Assets/Chains/Market_Recycle/Editor/MarketRecyclePrefabBuilder.cs`，菜单 `Tools/Group07/Market_Recycle/生成占位 Prefab` |

仍未做：P04 货架/购物篮、P05 环保积分小票、A04 三段引导语音、U01 链路图标。

## 1. 使用原则

1. **占位优先**：先用 Unity 基础几何体 + 纯色材质跑通 S0–S3、10 次命中与结算，不被素材卡住。
2. **存放位置**：
   - 只属于本链路的模型、贴图、音效、动画 → `Assets/Chains/Market_Recycle/`（建议 `Art/Models`、`Art/Materials`、`Art/Prefabs`、`Audio` 分子目录）；
   - 超市两条链路（回收 / 补货）共用的货架、纸箱、环境 → `Assets/Themes/Market/`；
   - 不往 `Assets/Res/` 加新文件，不移动或重命名已有资源。
3. **命名**：统一 `MR_` 前缀，例如 `MR_Prop_Recyclable_Box`、`MR_Mat_RecycleBin`、`MR_VFX_Hit`、`MR_SFX_Hit`。
4. **授权**：外部素材记录来源与许可证；课程源码和未授权资源不外传。

## 2. 清单

| ID | 类别 | 资源 | 用途 | 数量 | 现有候选 / 来源 | 占位方案 | 替换截止 | 状态 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| P01 | 场景道具 | 可回收物 | 10 件命中目标道具，逐件入机 | 10 | 暂无 | Cube（纸箱 0.35 m 见方）+ Cylinder（易拉罐）+ 细长 Capsule（塑料瓶），纯色材质 | 待定 | 已做（占位） |
| P02 | 场景道具 | 自动回收机 | 故事主体，指示灯随阶段变化 | 1 | 暂无 | 大 Cube 机身 + 前面板 Quad + 顶部指示灯（自发光小 Cube） | 待定 | 已做（占位） |
| P03 | 场景道具 | 分拣台 / 传送带 | 承托 10 件回收物 | 1 | 暂无 | 扁平 Cube（1.6 × 0.9 × 0.6 m），深灰材质 | 待定 | 已做（占位） |
| P04 | 场景道具 | 货架 / 购物篮点缀 | 强化超市语境 | 2–4 | 需与 `Market_Restock` 共用 | Cube 拼接货架 + 纸箱堆 | 待定 | 待做 |
| P05 | 场景道具 | 环保积分小票 | S3 完成时的结果物 | 1 | 暂无 | 白色 Quad 从回收机出口滑出，DOTween 位移 | 待定 | 待做 |
| P06 | 环境 | 地面 / 灯光 / 背景 | 超市空间 | 1 套 | 复用 `Theme_Market` 现有环境 | 复用场景环境，不新增 | 待定 | 复用 |
| V01 | 特效 | 命中粒子 | 每次命中反馈 | 1 | `Assets/Res/Perfabs/Effects` 星形粒子 | 默认 ParticleSystem，绿色，0.3 秒 | 待定 | 已接 |
| V02 | 特效 | 阶段 / 完成粒子 | S1、S2、S3 表现 | 1 | 复用 V01 做暖绿变体 | 默认 ParticleSystem，颜色由橙转绿 | 待定 | 已接 |
| V03 | 特效 | 杂物 / 灰尘粒子 | S0 凌乱氛围 | 1 | 暂无 | 低透明度灰色粒子，S1 后关闭 | 待定 | 已接 |
| V04 | 特效 | 幽灵示范手 | 引导期的内旋示范 | 2 | 可参考救助站 `Themes/Rescue/Art/Models` 的幽灵手 OBJ | 半透明白色胶囊手臂 + 前臂往复旋转 | 待定 | 已做（占位） |
| A01 | 音效 | 命中音效 | 每次命中 | 1 | `Assets/Res/Audios/Star Up0.wav` | 直接复用 | 待定 | 已接 |
| A02 | 音效 | 失误提示音 | 超时提示 | 1 | `Assets/Res/Audios/Click.wav` | 复用，降低音量 | 待定 | 已接 |
| A03 | 音效 | 完成音效（出票） | S3 / 结算 | 1 | `Assets/Res/Audios/收集.mp3` | 复用 | 待定 | 已接 |
| A04 | 语音 | 引导语音 3 段 | 情境、动作、失误 | 3 | 暂无（可参考救助站链路录制方式） | 先只做字幕，语音留空 | 待定 | 未做 |
| A05 | 音乐 | BGM / 环境音 | 超市氛围 | 1 | 复用 `Assets/Res/Audios/BGM` | 复用现有 BGM | 待定 | 复用 |
| U01 | UI | 链路图标 | 链路菜单按钮 | 1 | 需与 `Market_Restock` 各一枚 | 回收箭头简笔图标或纯色块 | 待定 | 待做 |
| L01 | 灯光 | 指示灯冷暖切换 | S0 橙 → S3 绿 | 1 | 暂无 | prefab 内一盏 Point Light，颜色从 `(0.95,0.52,0.30)` 插值到 `(0.45,1,0.62)` | 待定 | 已做（占位） |
| L02 | 灯光 | 回收区环境光 | 与主题场景协调 | 1 | 复用场景灯光 | 不新增 | 待定 | 复用 |

> 目标星星本身沿用现有 `Star` 预制体与碰撞判定，不新增、不修改 `Star.cs`。如只换外观，做材质变体，不改判定逻辑。

## 3. 占位实现方案

### 3.1 可回收物
- 纸箱：Cube，缩放约 `(0.35, 0.35, 0.35)`，牛皮纸色 `#C89B6A`。
- 塑料瓶：Capsule，缩放约 `(0.08, 0.18, 0.08)`，半透明浅蓝。
- 易拉罐：Cylinder，缩放约 `(0.09, 0.13, 0.09)`，银灰 `#C9CDD2`。
- 每侧 5 件，围绕分拣台摆成两排；命中时上抛 0.25 m + 缩放到 0.001 并 `SetActive(false)`（已由 `MarketRecycleFlow.CollectRecyclable` 实现）。

### 3.2 回收机
- 机身：Cube `(1.2, 1.8, 0.9)`，深灰 `#3A3F45`；前面板：Quad，深色玻璃感；投入口：黑色小 Cube。
- 指示灯：自发光小 Cube + Point Light，挂在 `stageLight` 与 `machinePulse` 字段上。
- 命中时整机 `DOPunchScale` 轻微脉冲（代码已实现）；S3 脉冲幅度加大并出票。

### 3.3 分拣台与点缀
- 分拣台：扁平 Cube，深灰；四周可加金属边条。
- 货架与购物篮与「补货」链路共用，放 `Assets/Themes/Market/Art/Models/Env/`。

### 3.4 特效与音效
- 命中：短粒子 + `Star Up0.wav`，延迟 ≤ 0.3 秒。
- 失误：世界空间提示牌「保持上臂贴身，前臂向内旋转」2 秒 + `Click.wav`。
- 完成：暖绿粒子 + `收集.mp3` + 出票动画。

## 4. 导入与性能约定

| 类型 | 约定 |
| --- | --- |
| 模型 | Scale 1；关闭 Read/Write；单模型不超过 5k 三角面 |
| 贴图 | 1024 或 2048；URP/Lit；关闭不必要的 Mip 变化 |
| 音效 | 短音效 Decompress On Load；BGM Streaming；统一音量后混音 |
| 粒子 | 同屏粒子系统不超过 5 个；命中粒子生命周期不超过 1 秒 |
| Prefab | 无 Missing Script；所有引用在 prefab 内自包含 |

## 5. 替换检查清单

- [ ] 回收机与回收物替换后，prefab 无丢失引用
- [ ] 10 件回收物与 `hit.side + index` 映射仍然正确（左 0–4、右 5–9）
- [ ] 命中 / 失误 / 完成音效音量一致，不刺耳
- [ ] 粒子在 PICO 真机上不卡顿
- [ ] 新增素材都在 `Assets/Chains/Market_Recycle/` 或 `Assets/Themes/Market/`
- [ ] 未修改 `Assets/Res/`、`Star.cs`、`MainControl` 目标顺序
- [ ] 素材来源与许可证记录在链路 README
