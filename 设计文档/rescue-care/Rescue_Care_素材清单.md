# 内旋护理（Rescue_Care）素材清单

> 链路：`Rescue_Care`（野生动物救助站 · 体侧内旋双侧 10 目标）
> 负责人：欧阳煐杰
> 版本：v1.1（2026-12-01 同步状态列）
> 用途：B3 素材清单与占位方案；11/29 前替换第一版正式素材

---

## 1. 使用原则

1. **占位优先**：先用 Unity 基础几何体和纯色材质跑通 S0–S3、10 次命中与结算，不被素材卡住。
2. **存放位置**：
   - 只属于本链路的模型、贴图、音效、动画 → `Assets/Chains/Rescue_Care/`（建议按 `Art/Models`、`Art/Materials`、`Art/Prefabs`、`Audio` 分子目录）；
   - 救助站两条链路共用的资源 → `Assets/Themes/Rescue/`；
   - 不往 `Assets/Res/` 加新文件，不移动或重命名已有资源。
3. **命名**：统一 `RC_` 前缀，例如 `RC_Char_Deer`、`RC_Prop_Bedding_Dirty`、`RC_VFX_Hit`、`RC_SFX_Hit`。
4. **授权**：外部素材记录来源与许可证；课程源码和未授权资源不外传。

---

## 2. 清单

| ID | 类别 | 资源 | 用途 | 数量 | 现有候选 / 来源 | 占位方案 | 替换截止 | 状态 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| C01 | 角色 | 小鹿模型 | 场景主体，受伤到恢复 | 1 | 外部模型包 `deer-idle.zip`（Blender 3.6.23 转 FBX），存于 `Themes/Rescue/Art/Models/DeerRigged/` | 胶囊身体 + 球体头 + 4 根圆柱腿，棕色材质，高约 1.2 m | 11/29 | 已完成（外部许可证待补录） |
| C02 | 动画 | 小鹿待机 / 抬头 / 站立 / 轻跳 | 随 S0–S3 变化 | 3–4 段 | DOTween 阶段动作 | 用 DOTween 做低头、抬头、站立、轻跳；不依赖 Animator | 11/29 | 部分完成（抬头 / 前腿前伸 + 颤抖 / 贴花递减；按任务 6 不做站立、轻跳与卧姿动画） |
| P01 | 场景道具 | 垫料（脏 / 干净） | 10 块垫料，命中逐块清洁 | 10 组 × 2 材质 | 程序化 Cube + `RC_Mat_Bedding_Dirty/Clean` | 0.6 × 0.08 × 0.6 的 Cube；脏 `#5B4636`，干净 `#D9C7A3`；左右各 5 块 | 11/29 | 已完成（含脏污贴花与草秆细节） |
| P02 | 场景道具 | 围栏 | 围出护理区 | 4–8 段 | `Themes/Rescue/Art/Models/Env/fence_planks.fbx` | Cube / Cylinder 拼接，木色材质 | 11/29 | 已完成（三面围合） |
| P03 | 场景道具 | 护理点（药箱、水盆、毛巾） | 装饰与引导视线 | 3 | 护理台 / 药箱 / 水盆 / 毛巾 | Cube + Cylinder + Quad，纯色材质 | 11/29 | 已完成 |
| P04 | 环境 | 地面 / 草地 | 护理区地面 | 1 | 复用 `Theme_Rescue` 现有环境 + 地面暗角 | 复用场景地面，不新增 | 11/27 | 已完成（复用） |
| P05 | 环境 | 树木 / 石头点缀 | 丰富背景 | 若干 | `Themes/Rescue/Art/Models/Env/`（植物、木桶、木地板等） | 复用现有低多边形模型 | 11/29 | 已完成（复用） |
| V01 | 特效 | 命中粒子 | 每次命中反馈 | 1 | `Assets/Res/Perfabs/Effects` 星形粒子 | 默认 ParticleSystem，暖黄色，0.3 秒 | 11/27 | 已完成 |
| V02 | 特效 | 阶段恢复 / 完成粒子 | S2、S3 表现 | 2 | 复用暖色粒子 `RC_VFX_Stage` | 默认 ParticleSystem，颜色由灰转暖 | 11/29 | 已完成 |
| V03 | 特效 | 灰尘粒子 | S0 脏污氛围 | 1 | prefab 内 `DustFX` | 低透明度灰色粒子，S1 后减弱 | 11/27 | 已完成（第 3 次命中关闭） |
| A01 | 音效 | 命中音效 | 每次命中 | 1 | `Assets/Res/Audios/Star Up0.wav`、`收集.mp3` | 直接复用 `Star Up0.wav` | 11/27 | 已完成（复用） |
| A02 | 音效 | 失误提示音 | 超时提示 | 1 | `Assets/Res/Audios/Click.wav` | 复用 `Click.wav`，降低音量 | 11/28 | 已完成（复用） |
| A03 | 音效 | 完成音效 | S3 / 结算 | 1 | `Assets/Res/Audios/收集.mp3`、`BGM` | 复用 `收集.mp3` | 11/29 | 已完成（复用） |
| A04 | 语音 | 引导语音 3 段 | 情境、动作、失误 | 3 | `Chains/Rescue_Care/Audio/RC_Voice_Guide_01–03.wav` | 先只做字幕，不做语音 | 11/29 | 部分完成（已接入，来源与许可证待补录） |
| A05 | 音乐 | BGM | 救助站氛围 | 1 | `Assets/Res/Audios/BGM` + 主题环境音 `RC_Amb_Cabin.wav` | 复用现有 BGM | 11/27 | 已完成（复用） |
| U01 | UI | 链路图标 | 链路菜单按钮 | 1 | `Themes/Rescue/Art/Textures/RC_Icon_Chain.png`、`RC_Icon_Feed.png` | 小鹿简笔图标或纯色块 | 11/29 | 已完成（两条链路各一枚） |
| L01 | 灯光 | 冷暖切换 | S0 冷、S2/S3 暖 | 1 组 | prefab 内阶段灯 | 调整现有灯光颜色与强度 | 11/27 | 已完成（冷 0.6 → 暖 1.4 插值） |

> 目标星星本身沿用现有 `Star` 预制体与碰撞判定，不新增、不修改 `Star.cs`。如只换外观，做材质变体，不改判定逻辑。

---

## 3. 占位实现方案

### 3.1 小鹿

- 身体：Capsule，缩放约 `(0.5, 0.6, 0.9)`；头：Sphere；腿：4 个 Cylinder。
- 颜色：棕色 `#8B5A2B`，腹部浅色 `#D2B48C`。
- 反应：用 DOTween 做 `DOLocalMoveY` / `DOScale`，不依赖 Animator，先保证状态变化可见。

### 3.2 垫料

- 10 个 Cube，尺寸 `0.6 × 0.08 × 0.6`，左右各 5 个，围绕小鹿摆成两排。
- 两个材质：`RC_Mat_Bedding_Dirty`（深褐）、`RC_Mat_Bedding_Clean`（米黄）。
- 命中时只替换对应块的材质，不做整体切换，保证“逐块清洁”的反馈。

### 3.3 围栏与护理点

- 围栏：6 段 Cube 立柱 + 2 根横杆，木色；或用 `PUI4.0` 现有低多边形围栏。
- 护理点：药箱（Cube）、水盆（Cylinder 压扁）、毛巾（Quad），放在小鹿两侧，作为视觉引导。

### 3.4 特效与音效

- 命中：短粒子 + `Star Up0.wav`，延迟不超过 0.3 秒。
- 失误：世界空间提示牌“保持上臂贴身，前臂向内旋转”2 秒 + `Click.wav`。
- 完成：暖色粒子 + `收集.mp3`。

---

## 4. 导入与性能约定

| 类型 | 约定 |
| --- | --- |
| 模型 | Scale 1；关闭 Read/Write；面数尽量低，单模型不超过 5k 三角面 |
| 贴图 | 1024 或 2048；URP/Lit；关闭不必要的 Mip 变化 |
| 音效 | 短音效 Decompress On Load；BGM Streaming；统一音量后混音 |
| 粒子 | 同屏粒子系统不超过 5 个；命中粒子生命周期不超过 1 秒 |
| Prefab | 无 Missing Script；所有引用在 prefab 内自包含 |

---

## 5. 替换检查清单

- [ ] 小鹿模型与材质替换后，prefab 无丢失引用
- [ ] 10 块垫料与 `hit.side + index` 映射仍然正确
- [ ] 命中 / 失误 / 完成音效音量一致，不刺耳
- [ ] 粒子在 PICO 真机上不卡顿（12/4–12/5 复测）
- [ ] 新增素材都在 `Assets/Chains/Rescue_Care/` 或 `Assets/Themes/Rescue/`
- [ ] 未修改 `Assets/Res/`、`Star.cs`、`MainControl` 目标顺序
- [ ] 素材来源与许可证记录在链路 README（B12）
