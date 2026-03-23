# 脚本清单索引（HotUpdate）

> 目的：把 `Assets/HotUpdate/Scripts` 下的脚本“都看一次”后，输出一个按目录分组的索引：每个脚本做什么、依赖哪些单例/系统、关键入口函数。
> 
> 说明：由于脚本数量较多，本索引以“功能定位 + 与其它模块的连接点”为主，不会逐行复述实现。

---

## 0) 全局基础

### `Assets/HotUpdate/Scripts/GameRoot.cs`
- 作用：游戏入口与 YooAsset `Package` 持有者；提供加载资源/加载场景的统一入口。
- 被引用：UI 面板加载（`UIManager`）、结算回主菜单（`GameOverPanel`）等。

---

## 1) Data（数据/存档/表）

### `Assets/HotUpdate/Scripts/Data/CurrencyData.cs`
- 单例：`CurrencyData.Instance`
- 永久数据：`Coin/Diamond/Stamina/TalentPoints` + PlayerPrefs 存取 + 事件回调。
- 本局临时结算（不存档）：`CoinThisRun/OutExpThisRun/TalentPointsThisRun` + `SubmitRunToOutGame()`。

### `Assets/HotUpdate/Scripts/Data/OutGameProgression.cs`
- 单例：`OutGameProgression.Instance`
- 作用：局外经验/等级曲线，`AddExp()` 自动升级并给钻石奖励。

### `Assets/HotUpdate/Scripts/Data/InGameRunData.cs`
- 单例：`InGameRunData.Instance`
- 说明：结算临时数据已迁移到 `CurrencyData`，此类目前为兼容保留。

### `Assets/HotUpdate/Scripts/Data/DataManager.cs`
- 单例：`DataManager.Instance`
- 作用：加载/缓存数据表，提供 `IsLoaded/LoadTable/GetData` 等。
- 调用方向：天赋节点 `TalentNode` 运行时加载“天赋表”。

### `Assets/HotUpdate/Scripts/Data/SkillsData.cs`
- 作用：技能相关配置数据容器（供技能系统读取）。

### `Assets/HotUpdate/Scripts/Data/TbItem.cs`
- 作用：道具/物品表数据结构（与 `ItemAttractor/HpItemAttractor` 相关）。

### `Assets/HotUpdate/Scripts/Data/DataTest.cs`
- 作用：测试脚本（用于验证数据表加载/访问）。

---

## 2) UI（界面）

### `Assets/HotUpdate/Scripts/UI/UIManager.cs`
- 单例：`UIManager.Instance`
- 作用：面板加载 + 面板栈管理交互。

### `Assets/HotUpdate/Scripts/UI/MainPanel.cs`
- 作用：主菜单面板。
- 依赖：`CurrencyData`（订阅 coin/stamina/diamond）+ `UIManager`（打开 TalentPanel）+ `GameRoot`（进游戏）。

### `Assets/HotUpdate/Scripts/UI/TalentPanel.cs`
- 作用：天赋树入口面板（显示天赋点、打开/关闭动效）。
- 依赖：`CurrencyData`（天赋点显示/事件）+ `UIManager`（移除面板）。

### `Assets/HotUpdate/Scripts/UI/TalentNodePanel.cs`
- 作用：单个天赋节点详情面板（按钮交互、刷新显示）。

### `Assets/HotUpdate/Scripts/UI/ChooseSkillPanel.cs`
- 作用：局内升级时弹出，三选一技能。
- 依赖：`SkillManager`（抽取/启用技能）+ `UIManager`（自身面板逻辑）。

### `Assets/HotUpdate/Scripts/UI/GameOverPanel.cs`
- 作用：结算面板。
- 依赖：`CurrencyData`（本局临时结算显示与提交）+ `PoolManager/UIManager`（退出前销毁）+ `GameRoot`（回主菜单）。

---

## 3) Player（玩家）

### `Assets/HotUpdate/Scripts/Player/PlayerController.cs`
- 作用：玩家控制聚合（输入/移动/攻击等的协调）。

### `Assets/HotUpdate/Scripts/Player/PlayerMove.cs`
- 作用：玩家移动实现，通常也提供静态位置供敌人追踪。

### `Assets/HotUpdate/Scripts/Player/PlayerHp.cs`
- 作用：玩家血量、受伤与死亡流程。

### `Assets/HotUpdate/Scripts/Player/PlayerExp.cs`
- 作用：局内经验与等级。
- 关键：升级时 `UIManager.ShowPanel("ChooseSkillPanel")` 并 `Time.timeScale=0`。

### `Assets/HotUpdate/Scripts/Player/PlayerAttack.cs`
- 作用：玩家攻击/普攻逻辑（生成子弹、触发技能等）。

### `Assets/HotUpdate/Scripts/Player/PlayerEnemyDetection.cs`
- 作用：敌人探测/索敌（供技能/攻击决策）。

### `Assets/HotUpdate/Scripts/Player/PlayerItemDetector.cs`
- 作用：道具探测/拾取相关。

### `Assets/HotUpdate/Scripts/Player/PlayerHurtTrigger.cs`
- 作用：用于触发式受伤检测的辅助脚本（如果启用）。

### `Assets/HotUpdate/Scripts/Player/PlayerData.cs`
- 单例：`PlayerData.Instance`
- 作用：全局属性增幅（天赋系统写入 PlayerPrefs 的基础增幅）与回合重置。

---

## 4) Enemy（敌人/刷怪）

### `Assets/HotUpdate/Scripts/Enemy/GrindingMonster.cs`
- 作用：刷怪器，根据玩家位置/边界生成敌人。

### `Assets/HotUpdate/Scripts/Enemy/BaseEnemy.cs`
- 作用：敌人基类（HP、状态机/通用属性等）。

### `Assets/HotUpdate/Scripts/Enemy/NormalEnemy.cs`
- 作用：普通敌人实现（配合 FSM State）。

### `Assets/HotUpdate/Scripts/Enemy/EnemyData.cs`
- 作用：敌人配置数据结构。

---

## 5) FSM（状态机）

### `Assets/HotUpdate/Scripts/FSM/State/EnemyMove.cs`
- 作用：敌人移动状态（追玩家）。

### `Assets/HotUpdate/Scripts/FSM/State/BatMove.cs`
- 作用：蝙蝠移动状态。

### `Assets/HotUpdate/Scripts/FSM/State/EnemyDead.cs`
- 作用：敌人死亡状态。
- 关键：击杀时累计本局结算（已迁移为 `CurrencyData.AddOutExpThisRun/AddCoinThisRun`）并掉落经验球/血包。

### `Assets/HotUpdate/Scripts/FSM/State/BatDead.cs`
- 作用：蝙蝠死亡状态（同上）。

---

## 6) Bullet（子弹/伤害）

### `Assets/HotUpdate/Scripts/Bullet/NormalBullet.cs`
- 作用：普通子弹行为。

### `Assets/HotUpdate/Scripts/Bullet/PongBullet.cs`
- 作用：乒乓/反弹子弹行为。

### `Assets/HotUpdate/Scripts/Bullet/Hurt.cs`
- 作用：命中判定（Trigger），对 `IEnemySetHP` 扣血并回收子弹。

### `Assets/HotUpdate/Scripts/Bullet/EnemySetHP.cs`
- 作用：敌人 HP 接口实现（被子弹命中时扣血）。

---

## 7) Skills（技能）

### `Assets/HotUpdate/Scripts/Skills/IAttack.cs`
- 作用：攻击接口（技能/普攻统一约束）。

### `Assets/HotUpdate/Scripts/Skills/SkillOption.cs`
- 作用：技能选择 UI 的选项对象。

### `Assets/HotUpdate/Scripts/Skills/*Skill*.cs`
- 作用：各技能本体（水/电/光/剑/波等）。

### `Assets/HotUpdate/Scripts/Skills/Effect/*.cs`
- 作用：技能表现/特效逻辑。

### `Assets/HotUpdate/Scripts/Skills/Bullet/*.cs`
- 作用：技能生成的子弹或子弹能力。

---

## 8) TalentTree（天赋树）

### `Assets/HotUpdate/Scripts/TalentTree/TalentNode.cs`
- 作用：天赋节点按钮逻辑；加载天赋表；扣点/解锁后续节点；应用天赋效果（写入 PlayerPrefs 的全局 amp）。

### `Assets/HotUpdate/Scripts/TalentTree/TalentData.cs`
- 作用：天赋表数据结构。

### `Assets/HotUpdate/Scripts/TalentTree/NodeLine.cs`
- 作用：天赋树连线渲染（UI 线段/曲线）。

---

## 9) ObjectPool（对象池）

### `Assets/HotUpdate/Scripts/ObjectPool/PoolManager.cs`
- 单例：`PoolManager.Instance`
- 作用：对象池初始化、取对象、回收、清空与销毁。

### `Assets/HotUpdate/Scripts/ObjectPool/BasePool.cs`
- 作用：单个对象池实现。

### `Assets/HotUpdate/Scripts/ObjectPool/NormalRecycle.cs`
- 作用：统一回收组件。

### `Assets/HotUpdate/Scripts/ObjectPool/IRecycle.cs`
- 作用：回收接口。

---

## 10) Item（道具）

### `Assets/HotUpdate/Scripts/Item/ItemAttractor.cs`
- 作用：道具吸附/吸取逻辑。

### `Assets/HotUpdate/Scripts/Item/HpItemAttractor.cs`
- 作用：血包吸附/吸取逻辑。

---

## 11) Input / Camera / HurtText

### `Assets/HotUpdate/Scripts/Input/Joystick.cs`
- 作用：摇杆输入。

### `Assets/HotUpdate/Scripts/Camera/CameraShake.cs`
- 作用：镜头震动。

### `Assets/HotUpdate/Scripts/HurtText/HurtText.cs`
- 作用：伤害飘字。
