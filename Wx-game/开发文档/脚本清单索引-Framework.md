# 脚本清单索引（Framework）

> 目的：补齐 `Assets/Framework` 中常用基础设施的索引，便于理解 HotUpdate 依赖了哪些底层组件。

---

## Base

### `Assets/Framework/Base/BaseSingleton.cs`
- 作用：MonoBehaviour 单例基类：
  - 首次 Awake 绑定静态实例并 `DontDestroyOnLoad`
  - 重复实例会 Destroy
  - **已增强**：对象 Destroy 时若是当前实例则清空静态引用，允许后续重建。

---

## Skill

### `Assets/Framework/Skill/SkillManager.cs`
- 单例：`SkillManager.Instance`
- 作用：技能数据-技能实例映射与管理：Add/Get/按名称查找/启用技能等。
- 被引用：`ChooseSkillPanel`、技能系统。

---

> 如果你希望我把 `Assets/Framework` 下其它目录也全部纳入，请告诉我该目录下实际使用的模块范围（或我也可以直接全量扫一遍生成更完整的索引）。
