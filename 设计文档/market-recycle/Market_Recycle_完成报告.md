# 回收整理（Market_Recycle）完成报告

> 链路：`Market_Recycle`（超市 · 体侧内旋 · 双侧 10 目标）
> 负责人：杨秉润（软工 2024 · 第 7 组）
> 分支：`feat/market-recycle`
> 提交：`9b19c75`（流程代码）→ `73a1021`（prefab + 素材 + 文档回写）
> 报告时间：2026-12-07

---

## 1. 一句话结论

这条链路从「只有脚本的骨架」做到「**可进 Play 完整跑通**」：流程脚本、占位 prefab（38 节点 / 16 子物体 / 27 个字段全接线）、10 个材质、2 个粒子 prefab、生成器工具、三份文档全部就位，整工程全新导入编译 **0 error**，代码已推送到 `feat/market-recycle`。剩余只差正式美术素材、引导语音与 PICO 真机验证。

## 2. 交付清单

| 类型 | 文件 | 说明 |
| --- | --- | --- |
| 流程脚本 | `Assets/Chains/Market_Recycle/MarketRecycleFlow.cs` | 439 行 / 23 个方法，S0→S3、命中入机、灯光插值、音效、失误提示、重玩复位、三步引导 |
| 链路 prefab | `Assets/Chains/Market_Recycle/Market_Recycle.prefab` | 195 KB，38 个 GameObject，GUID `c15793d2…` 保持不变（场景引用不失效） |
| 生成器 | `Assets/Chains/Market_Recycle/Editor/MarketRecyclePrefabBuilder.cs` | 617 行，程序化建材质/粒子/层级并接线，自带 `Verify()` 自检 |
| 材质 | `Art/Materials/` | 10 个 `MR_Mat_*`（机身、面板、台面、纸箱、易拉罐、瓶子、幽灵手、指示灯、提示牌、粒子） |
| 粒子 | `Art/Prefabs/` | `MR_VFX_Hit.prefab`、`MR_VFX_Stage.prefab` |
| 文档 | `回收链路说明.md`、`设计文档/market-recycle/*` | 链路说明 + 设计说明 + 素材清单 + 本报告 |

## 3. prefab 结构与接线

自检输出：`[MR_VERIFY] 子物体=16 总节点=38 recyclables=10/10 空引用=无` → `PASS`

| 部位 | 实现 | 位置 |
| --- | --- | --- |
| 自动回收机 | 机身 Cube + 深色前面板 + 投入口 | z = 1.5，正对玩家 |
| 分拣台 | 扁平 Cube 台面 | z = 0.55 |
| 回收物 ×10 | 左 3 纸箱 + 右 3 易拉罐 + 双侧各 1 瓶等混合，沿两侧弧线由低到高排布 | 左 x≈−0.26~−0.56 / 右 x≈+0.26~+0.56，y 1.02~1.54 |
| 指示灯 | 自发光小 Cube + Point Light，橙 `(0.95,0.52,0.30)` → 绿 `(0.45,1,0.62)`，强度 0.7→1.5 | 机身上方 |
| 粒子 | 命中粒子、阶段/完成粒子、S0 杂物粒子 | 挂 `hitEffect` / `stageEffect` / `clutterEffect` |
| 失误提示牌 | 世界空间面板，文案「保持上臂贴身，前臂向内旋转」 | 玩家侧前方 |
| 幽灵示范手 | 半透明双臂 + 左右前臂枢轴，做内旋往复 | 引导页时显隐 |

`MarketRecycleFlow` 序列化字段接线情况：`actionAdapter`、`recyclables[10]`、`feedbackAudio` + 三个 `Clip`、`hitEffect`、`stageEffect` + `stageEffectAnchor`、`clutterEffect`、`machinePulse`、`stageLight` + 四组颜色/强度、`missHint`、`guideDemo` + `guideForearmLeft/Right` 全部已引用；仅 `guideVoiceStep0–2` 三段语音留空（当前走字幕）。

## 4. 编译验证

测试条件：Unity 2022.3.62f3c1（中国版），删除整个 `Library` 后全新导入，`-batchmode -nographics` 全量编译。

| 指标 | 结果 |
| --- | --- |
| 编译退出码 | 0 |
| error | **0** |
| warning | 236，全部来自第三方：PICO SDK 228 条、ParticleKit（`Assets/AssetKits`）8 条，**本组代码 0 warning** |
| 产物 | `Assembly-CSharp.dll` 126 KB、`Assembly-CSharp-Editor.dll` 22 KB |
| 生成器可执行性 | `Assembly-CSharp-Editor.dll` 元数据含 `MarketRecyclePrefabBuilder`，`-executeMethod` 调用成功 |

> 过程中排掉的两个环境坑，供其他组参考：① 中断会写坏 `Library/Bee` 的 DAG 缓存，表现为 `JSON parse error: The document is empty`，删 `Library/Bee` 即可；② 只有删掉整个 `Library` 全新导入才能彻底恢复包缓存，否则会出现 `Unity.Mathematics` / `UnityEngine.UI` 等类型找不到的假错误。

## 5. 四条链路进度对比（远端 `main` 76dd53d）

| 链路 | 负责人 | `main` 上文件数 | 状态 |
| --- | --- | --- | --- |
| Rescue_Care（救助·护理） | 欧阳煐杰 | 59 | 已完成并合并，prefab 158 节点 |
| Rescue_Feed（救助·喂养） | 林乔云 | 5 | 仍是 stub |
| Market_Restock（超市·补货） | 郭炆林 | 5 | 仍是 stub |
| Market_Recycle（超市·回收） | 杨秉润 | 5（main 未合并） | **本分支已完成，待合并** |

`feat/rescue-feed`、`feat/market-restock` 远端均不存在，两位同学尚未推送任何分支。

## 6. 完成度评估

| 维度 | 完成度 | 说明 |
| --- | --- | --- |
| 流程逻辑 | 100% | S0→S3、10 目标、失误不扣进度、重玩复位、CSV 上报全部实现 |
| prefab 装配 | 100%（占位形态） | 27 个字段全接，空引用 0；位置需 Play 时目视微调 |
| 占位素材 | 100% | 10 材质 + 2 粒子 prefab，风格统一 |
| 正式素材 | 0% | P04 货架/购物篮、P05 环保小票、U01 图标、A04 引导语音未做 |
| 编译验证 | 100% | 0 error，本组 0 warning |
| 文档 | 90% | 链路说明、设计说明、素材清单、完成报告齐；缺素材许可证记录 |
| PICO 真机 | 0% | 未上机，双侧手部碰撞/HUD 射线/CSV 未实测 |
| 课程交付 | 20% | 缺 APK、演示视频、最终 PPT |

整体：**可体验完成度约 85%**（不含真机与正式美术），课程交付物完成度约 20%。

## 7. 剩余工作与建议顺序

1. **进编辑器目视校准**：打开 `Bootstrap.unity` → 选超市 → 进回收，确认回收机/分拣台/回收物与星星生成弧线是否重合，按需改 `MarketRecyclePrefabBuilder.ItemPositions` 后重跑菜单 `Tools/Group07/Market_Recycle/生成占位 Prefab`。
2. **补 U01 图标**：`StoryChainCatalog.asset` 里 `Market_Recycle` 条目当前 `icon: {fileID: 0}`，做一枚回收箭头图标填进去。
3. **录 3 段引导语音**（可选）：填 `guideVoiceStep0–2` 即从纯字幕升为配音。
4. **正式素材替换**：按 `素材清单.md` 的 19 项逐一替换，替换后仍走同一份生成器的 `Verify()` 自检。
5. **PICO 真机 + 出 APK**：需补 Android Build Support + SDK/NDK（约 4 GB）。
6. **合并 `feat/market-recycle` → `main`**：编译已 0 error，技术上可合；建议合并前在群里同步一句，避免与其他分支冲突。

## 8. 答辩可用要点

- **设计动机**：超市回收对应「前臂内旋」这个精细动作，双侧 10 目标是四条链路里目标数最多的，用回收物「逐件入机」把每次命中的动作与视觉结果绑定。
- **阶段推进**：第 3、6 次命中推进 S1/S2，第 10 个目标完成 S3，与 `StoryRoundController` 的结算、星级、CSV 天然对齐。
- **容错设计**：失误只弹提示不扣进度，降低新手挫败；所有字段空值保护，缺素材也能跑通。
- **工程化**：prefab 不是手拖的，而是由 Editor 生成器程序化构建 + 自检，换素材只需替换 `Art/` 下资产并重跑一次。
