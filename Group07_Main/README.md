# 第 07 组肩部动作体验

面向 18–30 岁大学生。玩家在野生动物救助站或超市完成一组肩部动作。动作命中推进场景任务，公共界面负责引导、进度、结算和重玩。

## 打开工程

1. 在 Unity Hub 中打开本目录，使用 Unity `2022.3.62f3`。克隆仓库后运行 `git lfs pull` 取得大文件资源。
2. 打开 `Assets/Scenes/Bootstrap.unity`。正式构建包含 `Bootstrap`、`Theme_Rescue`、`Theme_Market`，启动场景为 `Bootstrap`。
3. 选择主题和任务，读完引导后开始。完成或超时的目标都会推进轮次。有效次数只在命中时增加，结算后可以重玩或返回链路菜单。
4. 无头显时可从 Unity 菜单打开 `Group07 → 前屈投喂桌面测试`，用按钮模拟命中与超时，并保存 Game 画面。

## 主题与链路

| 主题 | 前屈 | 体侧内旋 |
| --- | --- | --- |
| 野生动物救助站 | 投喂，`Rescue_Feed` | 护理，`Rescue_Care` |
| 超市理货 | 补货，`Market_Restock` | 回收，`Market_Recycle` |

各链路的脚本、预制体及专用素材位于 `Assets/Chains/`。救助站共享素材位于 `Assets/Themes/Rescue/`。故事框架、动作适配器、场景配置分别在 `Assets/StoryFramework/`、`Assets/ActionCore/`、`Assets/Scenes/`。

## PICO 构建与验收

使用 Android Build Support、Android SDK & NDK Tools、OpenJDK，构建目标为 Android / ARM64 / IL2CPP，Minimum 与 Target API 为 29。应用包名为 `com.course.group07.ticenx`。部署后先完成设备校准，再检查双手目标生成、手部命中、超时反馈、重玩和返回。验收状态见 [设计、实现与验收记录](../设计文档/第07组_设计实现与验收.md)。

## 训练记录

运行记录由 `Assets/Scripts/Tool/DoubleSpace2Csv.cs` 生成，文件名格式为 `FitRecord_{MMdd_HHmmss}_{动作名称}_{fileIndex:D2}.csv`。`FitData.csv` 记录结算的命中、失误、用时和星级。两类文件保存在 `Application.persistentDataPath/APPData`，Android 上的具体路径以设备为准。文件中的 `User` 列包含设备标识，共享测试样例前需脱敏。
