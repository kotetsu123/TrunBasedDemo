# TrunBasedDemo 项目技术手册

> 2026-11-29 · 中文阅读版 · Unity 2022.3.62f2
>
> 玩法与资源以 `ff331965`（保罗剑盾待机）为基线。不把未接入的备用图片或 Blender 预览当成游戏现状。类名、方法名保留英文，方便在 VS 中搜索。

## 阅读导航

这份手册解释项目实际怎样运行。第一次阅读，先看 01、02、05、14、16；只想找改动入口，可以直接看 18。

- 想改人物初始数据：03、15。
- 想改回合、选人和技能效果：05 至 09。
- 想改保罗探索跑步、剑盾待机、Argo 瞬移或镜头：10；死亡表现看 11。
- 想改右上角菜单、技能页、道具页：12、13。
- 想查存档、剧情收尾和洞穴：14、16、17。
- 想知道一个需求应该从哪里改：18、19、20。

配套的[脚本索引](PROJECT_SCRIPT_INDEX_ZH.md)按当前源码列出 145 个 C# 文件、183 个类型声明，并提供常用入口。[架构图 PDF](../output/pdf/TrunBasedDemo_Code_Architecture.pdf)和 [draw.io 源文件](../output/pdf/TrunBasedDemo_Code_Architecture.drawio)是先前整理的结构图，本次未重绘；细节冲突时以当前源码和本手册为准。图中的箭头是关系，不是执行顺序。

## 01 先分清四种“角色数据”

Character 是带序列化标记的普通 C# 数据类，不是挂在物体上的组件，也不是 ScriptableObject。BaseController 才是战斗物体上负责行为的组件。它的 data 字段持有一个 Character。

同一个角色会出现在不同位置，但它们并不总是同一个对象：

1. 配置模板：CharacterDataBase、EnemyCharacterDataBase、PartyInitialData 等资源里，保存初始数值和技能引用。
2. 跨场景状态：PartyRuntimeState.PartyMembers 保存本次游戏中队员的等级、HP、MP 等变化。
3. 战斗副本：BattleSpawner 用 Character.Copy 创建战斗用数据，交给 PlayerController / EnemyController。
4. 存档记录：GameSaveData 及子数据类保存可写入 JSON 的字段和 ID，不直接保存场景组件。

因此，“Inspector 改了数值但游戏没变”不一定是修改失败。可能你改的是模板，而游戏已经有运行中的队伍；也可能读档把旧状态恢复回来了。先判断自己正在改哪一层，再决定是否需要新游戏或重新进入战斗。

Character.Copy 会复制数值、重建技能和复制技能列表，但技能资源本身仍是共享的 SkillData 引用。不要在战斗中直接改共享技能资源来表示某个角色的临时状态。

<!-- sources: Character, BaseController, PartyRuntimeState, BattleSpawner, GameSaveData -->

## 02 从新游戏到战斗，再回到探索

TitleMenuController.OnNewGameClicked 会清空队伍、背包、遇敌返回信息、教程和自动剧情完成记录，再加载 FildScene。场景名确实拼作 FildScene；目录 Filed 也保留了原有拼写。

FieldCreator 进入探索场景后初始化队伍与背包，安置玩家，再依据 FieldData 建立敌人出生点、交互物和招募点。已有 PartyRuntimeState 时，InitializeIfEmpty 不会再次重置队伍。

EncounterTrigger 接触玩家时，收集这次参与战斗的敌人，把出生点 ID、遭遇配置 ID、玩家原位置和场景名交给 FieldBattleContext。SceneTransitionController 负责淡入淡出与切场景。

BattleScene 内由 BattleSpawner 创建双方，BattleManager 接管回合。战斗结束后，玩家的战斗副本数据写回 PartyRuntimeState。结算界面根据胜利、逃跑、失败进入不同流程。

胜利和逃跑可以返回探索场景。返回时不是保留整张旧场景，而是重新加载，再根据 FieldBattleContext 恢复位置、处理被清除的出生点。普通团灭仍走重试、读档或标题；剧情演示的撤退是另外一条出口，见 16。

<!-- sources: TitleMenuController, FieldCreator, EncounterTrigger, FieldBattleContext, SceneTransitionController, ResultCharacterPanelController -->

## 03 初始数据和技能到底在哪里配

新游戏初始队伍看 PartyInitialData；招募、ID 查找和读档重建看 CharacterDataBase；敌人模板看 EnemyCharacterDataBase。不要只打开其中一个数据库，就认为所有角色都从那里初始化。

几个常用资源位置，以下均从 Assets/Scripts/Data 开始：

- 初始队伍：PartyInitialData/InitialPartyData_default.asset。
- 玩家库：PartyInitialData/CharacterDataBase/Character Data Base.asset。
- 敌人库：EnemyCharacterDatabase/Enemy Character Data Base.asset。
- 技能定义代码：SkillData/SkillData.cs。
- 当前灼烧技能：SkillScriptableObject/Enemy/Burn.asset。
- 圣光飞剑与瞬移背刺：SkillScriptableObject/HolySword.asset、SkillScriptableObject/BlinkBackstab.asset。

Character.Skills 是角色的技能来源。BaseController 还保留了 Prefab 上 skills 的兼容后备列表，所以只看 Prefab 或只看数据库都可能造成误判。探索 Skill 页读取的是角色数据中的 Skills，不依赖这个后备列表。

SkillData 描述技能类型、目标类型、MP、power、Debuff 持续时间、危险标记和敌方冷却。技能资源是配置，实际何时释放、伤害怎样计算，仍由代码决定。

Paul 新游戏就有 Holy Sword。Argo 从玩家库配置技能：他和 Paul 共用 Holy Sword 资源，也有 Blink Backstab；把这两招同时列在 Argo 的 `skills` 和 `copiedSkills` 中，前者决定会不会用，后者只决定是否显示 `Copy: `。`Character.GetSkillDisplayName` 统一供战斗技能列表、施法弹字及探索 Skill 页使用。别为前缀另外克隆一份资源，也别把前缀写进共享的 `skillName`。这不是已经实现了卡牌掉落、学习或存档系统；读档仍从模板找技能配置。

目前没有完成外部表格导入管线。以后可以让表格生成或更新 SO，但不需要为了接表就把所有运行代码改成直接读取 CSV。关键是保持 characterId、物品 ID 等稳定。

<!-- sources: PartyInitialData, CharacterDataBase, EnemyCharacterDataBase, SkillData, BaseController, FieldSkillService -->

## 04 遭遇、出生点和站位不是同一个东西

spawnId 表示探索地图上的某个敌人出生点；encounterId 表示这次战斗要采用哪套遭遇配置；characterId 表示角色身份。它们不能互相替代，也不应随便改成重复值。

EnemySpawnManager 根据 EnemySpawnPoint 和探索敌人配置生成 EnemyFieldController。探索敌人的游荡、追逐、丢失目标由自定义状态逻辑驱动，不是因为安装了 AI Navigation 包就自动使用 NavMesh。

EncounterTrigger 可以把附近满足距离、视线条件的敌人一起带入战斗。FieldBattleContext 可以记录多组 encounterId，所以一次接触并不一定只生成一个敌人。

BattleSpawner 查 EncounterDataBase，读取 EncounterData 中的敌人 ID 和数量，再去 EnemyCharacterDataBase 找模板并复制。旧的直接角色列表仍有兼容分支。

BattleFormation 负责槽位和锚点。敌人超过可用槽位时先入后备队列；槽位真正空出来以后，BattleSpawner 再补位。玩家生成数量还受队伍人数、initialPlayers 配置和上限限制，并不是往队伍列表里加人就一定自动生成全部成员。

角色专用 Prefab 由 `BattleScene` 中的 `BattleSpawner.playerPrefabOverrides` 按 `characterId` 匹配：`Argo_002` 用 `Argo_Lycaon`，`Paul_001` 用 `Paul_Battle`。不匹配的队员仍用默认玩家 Prefab；这不是给全体玩家换模型。

<!-- sources: EnemySpawnManager, EnemySpawnPoint, EnemyFieldController, EncounterTrigger, EncounterData, EncounterDataBase, BattleSpawner, BattleFormation -->

## 05 时间轴怎样决定轮到谁

这套战斗不是“玩家一轮、敌人一轮”的固定顺序。角色有 ActionValue，随时间按 Speed 下降；时间轴用 ActionValue / Speed 估算谁更早行动。速度越快，通常越早到达自己的行动时刻。

BattleManager.Update 只有在战斗就绪、未结束、没有其他行动占用等条件满足时才推进。角色到达行动条件后，进入名字保留原拼写的 PerformTrun 协程。

当前一个回合的大致顺序是：

1. 设定当前行动者，并锁住其他行动推进。
2. 调用 TickDebuffAtTurnStart，先结算此人的持续状态。
3. 如果因此死亡或战斗结束，就不再开放此人的指令。
4. 存活时执行玩家选择，或敌人 AI 决策与演出。
5. 行动后，存活者重设 ActionValue，再发布排序和清理行动标志。

OnTimeLineOrdered 是排序更新通知；TimeLineUI 负责显示，不负责决定谁获得行动。界面上的动画移动慢一点，不代表逻辑回合也应该跟着重新计算一次。

现在仍有多个镜头等待和动作协程。理解时先分开“逻辑上轮到谁”和“镜头、动作播放到哪里”，不要只凭画面推断战斗状态。

<!-- sources: BattleManager, TimeLineUI, TimelineIconView, BaseController -->

## 06 指令、选人和确认是三步

BattleCommandPanel 选择攻击、技能、道具等命令。SkillPanelController 或 ItemPanelController 继续选择具体资源。BattleTargetSelector 再决定这次作用于谁；BattleManager 最后确认并执行。

单体目标既有键盘路径，也有鼠标路径。敌人选择和队友选择各有分支；治疗、道具用存活队友，复活用倒下队友。鼠标可以经过模型或队伍 HUD 选取，倒下角色即使不显示模型，仍应通过 HUD 选择。

群体技能不需要让玩家在每一个人之间来回切换。BattleManager 根据 targetType 收集同阵营或对方的有效目标，再执行整组效果。Self 则直接指向施术者。

没有可复活队友时，Revive 不能让流程进入一个没有目标的等待状态。这既需要按钮可用性判断，也需要最终确认时再次验证；按钮变灰本身不是安全边界。

结算阶段不能重新弹出 Command Panel。现在 CanShowCommandPanel / TryShowCommandPanel 集中拦截战斗已结束、最后敌人正在死亡演出等情况。以后新增打开入口，应走这个统一入口，而不是直接 Show。

<!-- sources: BattleCommandPanel, SkillPanelController, ItemPanelController, BattleTargetSelector, BattleManager -->

## 07 伤害、治疗和群体技能的真实计算

BaseController 把“技能消耗”和“对某个目标生效”拆开。UseSkill 处理单体；UseSkillOnTargets 收集去重后的有效目标，再支付一次 MP，对每个人应用效果。

当前 Damage 技能的基础公式是 Attack + skill.power，不是乘以 power。EnemyController 在特定蓄力群攻上再应用倍率。修改数值时要读实际 CalculateSkillDamage，不要把过去讨论过的设计当成已经实现的公式。

Heal 按 power 恢复 HP，并限制在最大 HP 内；Revive 按 power 恢复倒下角色。ApplyDebuff 写入状态，不在这一分支直接制造一次普通攻击伤害。

TryBeginSkill 检查施术者状态、资源和 MP，再扣蓝并触发 MP 变化通知。群体技能如果把这个方法放进目标循环，就会错误地按人数重复扣蓝；现在它只在整次施法开始时执行。

展示和效果应分离。绿色星光、火球飞行、火柱只是反馈，真正的 HP 变化仍走 BaseController。需要在命中时结算的普通攻击，则由动作流程在约定时点调用一次伤害回调，不能在动画和管理器两处各算一次。

<!-- sources: BaseController, EnemyController, BattleManager, BattleAttackFeedback -->

## 08 Burn 现在在谁的什么时候扣血

当前规则：被灼烧角色到达自己的回合时，先扣灼烧伤害，再决定能否行动。不是玩家全体回合结束，也不是敌人施放 Burn 后立刻再扣一次。

目前 Burn 资源的配置是：ApplyDebuff、敌方单体、0 MP、每次 10 点、持续 2 次自身回合结算，敌方技能冷却配置为 2。

例如 Paul 被施加 Burn：Paul 下一次轮到行动时先扣 10，再选择命令；再下一次轮到 Paul 时扣最后 10，然后状态结束。若第一次扣血就死亡，则不会继续显示 Paul 的可操作指令。

DebuffState 保存效果、来源技能、强度和剩余次数。TryAdvanceTurn 会先取得本次要结算的值，再减少次数，所以最后一跳仍然生效。当前是单个活动 Debuff 槽，重新施加会刷新或替换，不是任意多个状态独立叠加。

OnDebuffChanged 用于 HUD 图标刷新；OnDebuffTicked 只在实际造成伤害时通知火花反馈。BattleDebuffHud 显示 HUD 下方图标，BattleBurnFeedback 播放小火花；旧时间轴文字不是现在的主要状态入口。

注意：FieldSkillService.Description 还有一条旧英文写成行动结束结算。这是尚未同步的说明文字，当前代码行为以本章为准，本次没有顺手修改它。

<!-- sources: BaseController, DebuffState, BattleManager, BattleDebuffHud, BattleBurnFeedback, FieldSkillService -->

## 09 Boss 二阶段、蓄力与危险提示

Boss 目前仍复用 EnemyController。配置保存在 Character 的 bossPhaseTwo 系列字段中，阶段和蓄力的运行状态则在 EnemyController 中。Character 是普通可序列化数据类，所以字段会出现在数据库 Inspector，这不表示它变成了专门的 Boss 组件。

当前 Boss 模板在 HP 到达 50% 或以下时进入二阶段；不会重新加出第二管血，也不会因为治疗超过阈值而退回一阶段。进入阶段不是额外赠送一个立刻行动的回合。这个 **50%** 是 AI 阶段阈值，和剧情演示的 **50 点 HP** 撤退阈值无关。

一阶段按技能权重选招，已经可以使用群攻。二阶段使用“单体 → Burn → 蓄力 → 蓄力群攻”的轮转思路，不是每次都连续 AOE。实际所用资源由 bossPhaseTwoSingleSkill、bossPhaseTwoDebuffSkill、bossPhaseTwoAoeSkill 指定。

蓄力动作本身占用一次行动。下一次释放指定群攻时，EnemyController.CalculateSkillDamage 对基础伤害乘 bossChargeDamageMultiplier；当前模板为 1.5。释放后清除蓄力状态，不能让倍率一直留着。

危险提示走技能危险标记与敌方意图，再由时间轴视图改变颜色。它是提前沟通危险的表现，不是靠颜色本身决定伤害。之后若拆出 Boss 专用策略类，应保留这些输入与展示接口；Demo 阶段暂时不必为此大重构。

<!-- sources: Character, EnemyController, BattleManager, SkillData, TimeLineUI, TimelineIconView -->

## 10 模型、瞬移、镜头和技能特效

**保罗的探索与战斗。** 探索 Prefab 是 [PlayerCube](../Assets/Prefabs/FiledPrefabs/PlayerCube.prefab)，名字没改，但方块渲染器已隐藏，保罗模型挂在它下面。根物体保留输入、Rigidbody 和触发器需要的玩家身份，使用 CapsuleCollider；`SimplePlayerMovement` 决定位移，`FieldLocomotionVisual` 按输入和实际水平位移驱动 `Moving` / `RunRate`。因此顶墙时不应只因为玩家按着方向键就一直播放跑步；动画不推动 Rigidbody。

战斗用 [Paul_Battle](../Assets/Prefabs/Paul_Battle.prefab)，模型在 `VisualRoot/AttackRoot/Paul_Model`，复用 `Paul_Field.fbx` 的身体和头部，不复用探索跑步逻辑。专用 `Paul_BattleIdle` 循环 2.4 秒，不使用根运动；`BattleGuard` 下的资产提供右手剑、跟随左前臂的盾，以及包括右手指在内的待机曲线。当前没有给保罗新增挥剑攻击动画，普通攻击仍走兼容位移反馈。要调剑盾待机，不要去改探索 Animator。

**Argo 的普通攻击与背刺。** BattleManager 编排出手，BattleAttackFeedback 提供通用反馈；Argo 的 BattleMeleeFeedback 则走近战动画。

现在 Argo 是“瞬移到目标附近 → 播放攻击 → 瞬移归位”，不是跑过去。BattleMeleeFeedback 依据碰撞体边界计算接近位置，在约定的动画归一化时刻结算一次命中。Run 动画仍保留，但战斗瞬移不使用它。

Blink Backstab（15 MP，`Attack + 30`）复用 Argo 的攻击动画，但瞬移到目标背后，命中时有独立斜斩反馈。Holy Sword（10 MP，`Attack + 20`）是单体技能：生成横向的尖锐光剑，短暂聚形后快速刺向目标，由命中回调触发技能结算。特效是否匹配看角色 Prefab 上的组件与 SkillData 绑定，不看显示名里有没有 `Copy: `。

移动的是用于表现的 motionRoot。角色的逻辑身份、站位和选人碰撞体不应随着演出被改成另一个角色。中断、死亡或组件关闭时也要恢复位置和可见状态。

BattleBlinkFeedback 对骨骼模型烘焙瞬间姿态，生成短暂的横线、残影和速度线。当前默认颜色是黑色，不是最初的蓝色；这是临时视觉，不增加碰撞体。

BattleCameraDirector 管理回合、命中、群体技能和近战镜头。玩家 AllyAll 直接进入友方群体镜头，不再先对施术者特写；敌方群攻、玩家攻击敌方全体仍有各自的镜头流程。这个分支以后可复用给群体 Buff 的镜头，但不表示 Buff 效果逻辑已经存在。

取消选目标后的镜头另看 `BattleManager.ReturnToBattlePreviewCamera`：它会恢复战斗预览镜头，并不保证回到进入战斗时的取景。图中看起来像“停在另一个角度”时，先核对调用的是预览还是交互镜头，再检查 Animator。

Fire/FireBall、治疗、灼烧、MagmaBurst 分别有独立反馈组件。MagmaBurst 是脚下橙色裂痕加笼罩目标的火柱；治疗的绿色小十字星只响应实际回血，不等于补蓝、复活也共用同一效果。

<!-- sources: FieldLocomotionVisual, SimplePlayerMovement, BattleAttackFeedback, BattleMeleeFeedback, BattleBlinkFeedback, BattleBackstabSlashFeedback, BattleHolySwordFeedback, BattleCameraDirector, BattleFireFeedback, BattleHealFeedback, BattleMagmaFeedback -->

## 11 死亡为什么要分“已死”和“消失”

逻辑死亡应立即发生：不能再行动、不能当成活人选取、不能继续占据时间轴中的活跃位置。视觉上则允许模型停留一小段时间，让玩家看清发生了什么。

BattleDeathFeedback 负责短暂停顿、模型透明度下降和粒子尾巴，不使用缩小模型的方式。当前约有 0.25 秒停顿、0.35 秒渐隐和粒子收尾；这些是表现参数，不是让敌人继续活着的时间。

BattleManager 用死亡流程跟踪正在淡出的敌人。槽位释放和后备补位要等对应的流程允许，再生成下一名敌人。最后一名敌人还在消散、或近战角色尚未归位时，也不能抢先进入胜利界面。

Unity 的 Destroy 不是普通 C# 引用赋 null。缓存中的 TimelineIconView 可能已经被 Unity 销毁，但字典或列表仍残留引用。TimeLineUI 更新时需要清理和检查失效视图，而不是把“模型物体还在不在”当成唯一死亡判据。

所以之前的问题不只是“动画拖慢造成偏移”。加入更长的演出后，原先过早更新、过早开面板或访问旧图标的路径更容易暴露。排查应先看状态与引用的生命周期，再调等待时间。

<!-- sources: BattleDeathFeedback, BattleManager, TimeLineUI, TimelineIconView, BattleSpawner -->

## 12 右上角头像与统一菜单

FieldPortraitHudController 显示领队头像周围的 HP、MP 弧形条。头像框名字和悬停数值已经去掉；旧左侧队伍 HUD 不是这套新入口的核心。

FieldSystemMenuController 是菜单外壳，负责 Status、Item、Skill、SaveLoad 页面切换和关闭。它管理一次完整的暂停会话，不能每换一页就恢复玩家移动，再由下一页重新暂停。

FieldCharacterStatsController 维护当前选中的队员，并生成 CharacterStatsSnapshot。Status 页展示这个快照，Skill 页也复用角色选择，不必各自维护互不一致的“当前角色”。

BasePanel.Awake 会尝试取得 CanvasGroup。Inspector 没手动拖引用，不代表运行时没有绑定。Show / Hide 控制透明度、交互和射线阻挡；具体派生页还可能有自己的开关、暂停和返回逻辑。

Prefab 是可复用资源，场景中的实例才参与实际 UI 层级。资源放在 Project 文件夹里并不等于运行时“放在 Canvas 外面”。目前多个探索场景分别接入 UI 实例，还不是全局常驻、跨所有场景自动出现的一套 UI。

不要为了装新菜单就随意更改已有 ScreenSpaceCanvas 的 CanvasScaler；那会连 Tutorial 等旧界面一起改变尺寸。共用画布还是独立画布，应检查缩放规则、排序和输入阻挡，而不是只看 Hierarchy 是否整齐。

<!-- sources: FieldPortraitHudController, FieldSystemMenuController, FieldCharacterStatsController, CharacterStatsSnapshot, FieldStatusPanelController, BasePanel -->

## 13 探索中使用技能和道具

FieldSkillPanelController 负责列表、说明、按钮状态和选人遮罩；FieldSkillService 负责判断和执行。探索技能不需要临时创建 BattleManager，也不需要把探索角色变成战斗 Prefab。

目前允许探索使用治疗、自疗、群疗和复活。攻击与 Debuff 可以在列表查看，但显示为仅战斗、不可使用。没有受伤队员、没有倒下队员、施术者倒下或 MP 不够时，都会返回不能使用的原因。

TryUse 在真正提交前再检查角色是否属于当前队伍、是否拥有技能、目标是否有效。群体治疗只扣一次 MP，先写完全部人的 HP，再发布通知，避免 UI 回调读到“一半更新”的队伍。

InventoryRuntimeState 保存背包槽位和数量；FieldInventoryPanelController 展示、选中和使用道具。生命药、MP 药、复活药依据 ItemType 走不同效果，目标选择要显示对应资源条。旧类名带 HpHud，并不代表现在所有条只能显示 HP。

无论是道具、技能还是升级，只改 Character.Mp 数字都不够。需要配套调用 NotifyMpChange；HP 同理。右上角头像、目标条、属性页依赖这些通知刷新，不应让每个 UI 自己偷偷修改数据。

<!-- sources: FieldSkillPanelController, FieldSkillService, InventoryRuntimeState, FieldInventoryPanelController, FieldInventoryPartyTargetPanelController, PartyRuntimeState, Character -->

## 14 五个存档槽，保存的是什么

SaveLoadPanelController 负责一条条存档 UI、保存/读取模式和确认；SaveSystem 才负责文件与校验。当前有 5 个槽，默认位于 `Application.persistentDataPath`，文件名为 `save_01.json` 至 `save_05.json`。旧 `save.json` 有兼容读取路径。编辑器测试可以用 `TestDirectory` 指向独立目录；`Directory.CreateDirectory(Root)` 只是确保目录存在，不会覆盖已有存档。

GameSaveData 汇总背包、队伍、探索状态、教程和自动事件。队伍保存等级、经验、HP/MP、最大值、攻击、速度及是否阵亡；探索记录包含场景、玩家位置和旋转、清除的出生点、开过的宝箱等。

写入先生成临时文件，完整落盘后再替换旧文件；已有有效旧档时保留备份。读档先解析和检查版本、数值和资源 ID，再修改运行状态，不能读到坏档就先把当前队伍清空。

存档不会保存整个场景、Animator、组件引用或运行中协程。资源通过稳定 ID 重新查找，场景通过重载恢复。截图缩略图目前也没有实现，不能因为参考图有截图就认为此项目已有。

SaveSystem 恢复状态，SaveLoadPanelController 再负责转入保存的探索场景。标题里的读取与探索菜单中的读取使用同一套槽位逻辑，但标题入口不提供正常的保存操作。

不要仅凭“JSON 文件生成了”判断存档可用。至少应验证升级属性、多人 HP/MP、背包变化、位置、宝箱和剧情标记读回后都一致。

<!-- sources: SaveSystem, SaveLoadPanelController, SaveSlotView, GameSaveData, PartyRuntimeState, FieldSaveContext, FieldBattleContext -->

## 15 升级属性为什么曾经会丢

配置模板只知道角色的初始属性。如果读档只恢复等级和 HP，却仍从模板复制 Attack、Speed，那么角色看起来是高等级，战斗数值却可能退回初始值。

现在 PartyMemberSaveData 包含 attack、speed 和 hasCombatStats。新档直接恢复这些数值；旧档没有完整战斗属性时，按已有等级成长规则补算，而不是再调用一次会回血、发事件的 LevelUp。

当前每升一级：MaxHp +5、MaxMp +5、Attack +10、Speed +0.5；本级所需经验为 Level × 100。正常 LevelUp 还会回满 HP、MP 并通知 UI；旧档补算必须避免这些额外副作用。

战斗中发生的成长要写回 PartyRuntimeState，之后保存的才是最新队伍。模板、战斗副本、存档之间少任何一次同步，都会造成“界面正常但下次又变了”的问题。

属性页的价值不只是展示。它让攻击、速度、经验和上限都可直接比对。建议回归时记录升级前后数值，再保存、回标题、读档，比较同一角色的全部属性；不只比较等级。

<!-- sources: Character, PartyMemberSaveData, PartyRuntimeState, CharacterStatsSnapshot, FieldStatusPanelController, ResultCharacterPanelController -->

## 16 Boss 的三个入口与剧情撤退

DialogueData 保存台词、说话人、立绘侧、背景等配置。DialoguePanelController 提供基础对话，VNDialoguePanelController 提供更接近 VN 的立绘、背景和逐字显示。地图上的对话、招募和自动事件决定何时打开它们。

FieldAutoDialogueEventController 可等待某个 spawnId 被标记清除，延迟后播放一次对话；完成记录放在 FieldAutoEventRuntimeState，能随存档恢复。onDialogueFinished 是 Inspector 配置的 UnityEvent，不一定能从普通方法调用搜索里看见。

| 入口 | 现有行为 |
| --- | --- |
| 地图接触真实 Boss | 普通战斗。胜利结算后清除 `boss_spawn_001`，回到地图触发 `boss_ending_001`，对白结束时由场景 UnityEvent 调用 `DemoEndController.ShowDemoEnd`。 |
| `Battle Demo` 调试按钮 | 用当前队伍和背包打同一只 Boss，走普通胜负、奖励和结算。不传真实出生点 ID，因此赢了也不会清掉地图 Boss 或触发它的自动结尾。 |
| `Story Demo` 调试按钮 | 进入同一场战斗但打开剧情模式；Boss 到 **50 点 HP** 时进入剧情撤退，越过阈值的那一击也会被限制到 50。不是 50%，也不是靠把玩家打到全灭来触发。 |

两个按钮经 `BossDemoDebugController` 进入战斗，需要两人展示时先用原来的 Argo 入队按钮。剧情模式由 `FieldBattleContext` 记录。`EnemyController.TakeDamage` 限制 Boss 的最低 HP，`BattleManager.TryStartBossStoryRetreat` 在动作收尾后（或回合开始的持续伤害结算后）接管流程，关闭战斗输入并同步队伍状态。仍需有存活队员才会进入剧情撤退。

`BossStoryRetreatFade` 负责淡到全黑、返回 Boss Field、等 VN 就绪后再淡入。不弹撤退字样，不走胜利奖励，也不清除地图 Boss 或写入自动剧情完成标记；消耗掉的 HP、MP 和道具不会重置。手动逃跑和团灭仍走原结算，团灭重试保留剧情模式。结尾 VN 仍由 [对白资源](../Assets/Scripts/Data/DialogueData/DialogueData_BossEnding_Placeholder.asset)提供内容；已接入的是 `vocanovnBG.png`，背景按比例铺满，不拉伸。

这三个入口是现有 Demo 流程，不等于正式两个周目已经串通。剧情演示目前复用结尾 VN，没有实现新的战斗内过场。详情见 [Boss 双演示入口](BOSS_DEMO_ENTRIES.md)。

<!-- sources: BossDemoDebugController, FieldBattleContext, EnemyController, BattleManager, BossStoryRetreatFade, DialogueData, VNDialoguePanelController, FieldAutoDialogueEventController, FieldAutoEventRuntimeState, DemoEndController, BattleEndPanelController, ResultCharacterPanelController -->

## 17 洞穴和摄像机穿透解决的是两件事

想要的目标是“整个迷宫本身就是洞穴”，而不是空地上竖几堵墙。连续的侧壁、顶面、转弯遮挡和空间尺度，决定了是否像洞穴；光变暗并不能替代空间结构。

FieldCameraController 负责探索跟随和旋转，默认值放在 FieldCameraSettings。CaveCameraConstraint 约束相机位置；VolcanoCaveVisibility 则处理挡住视线的渲染物。CaveSpawnRecovery 负责场景中的落点与安全位置修正。

相机避障、遮挡淡化和玩家碰撞不是同一个功能。把 MeshRenderer 关闭只影响看不看得见，保留 Collider 仍然可以挡玩家；让墙淡出也不等于玩家可以穿过去。

洞顶会增加视线遮挡，所以仍需检查摄像机仰角、可见性脚本的筛选范围以及玩家是否被顶面挡住。不能因为已有“穿透处理”，就假设任何洞顶都能无条件正常显示。

目前洞穴初版保留既有路线，但你已明确觉得偏窄，拓宽和进一步美术调整暂时搁置。不要把这个暂定尺度写成后续设计必须遵守的标准。Boss 场地和探索洞穴也不是同一个场景的同一套灯光。

<!-- sources: FieldCameraController, FieldCameraSettings, CaveCameraConstraint, VolcanoCaveVisibility, CaveSpawnRecovery, SimplePlayerMovement -->

## 18 常见需求应该先改哪里

- 新游戏 Paul 的数值或技能：先查 PartyInitialData；再确认数据库、已有运行队伍和读档是否覆盖。
- 保罗探索跑步、体积和碰撞：PlayerCube、SimplePlayerMovement、FieldLocomotionVisual；剑盾待机则看 Paul_Battle 和 BattleGuard。
- Argo 专用模型：BattleSpawner.playerPrefabOverrides 和 Argo_Lycaon，不要改所有玩家共用的默认模型。
- 技能名字带不带 Copy：角色模板里的 copiedSkills 和 Character.GetSkillDisplayName，不改共享 SkillData 的名字。
- 敌人有哪些招、概率多少：EnemyCharacterDataBase 中的 Character.Skills / enemySkillWeights；Boss 二阶段还要查专用技能字段和轮转代码。
- 技能伤害、治疗、复活：SkillData 配置加 BaseController；探索使用规则另看 FieldSkillService。
- 时间轴危险颜色：TimeLineUI / TimelineIconView；技能是否危险看 SkillData 与敌方意图。
- 回血星光、灼烧火花、裂痕火柱：对应 BattleHealFeedback、BattleBurnFeedback、BattleMagmaFeedback。
- 头像条、状态页、技能页：FieldPortraitHudController / FieldSystemMenuController 及各页控制器。
- 存档内容缺字段：Save DTO、SaveSystem 和各 RuntimeState 的转换两端都要检查。
- 战斗返回后位置不对：FieldBattleContext、FieldSaveContext、FieldCreator。
- Boss 半血变招查 EnemyController 和敌人库；剧情演示 50 HP 后切黑查 FieldBattleContext、BattleManager 和 BossStoryRetreatFade。

不要只按“哪个文件名字像”修改。先判断需求属于配置、状态、执行还是展示，再沿关系图找到负责的类。新增一个属性，通常也意味着升级、复制、存档、UI 四条路径要一起检查。

<!-- sources: BattleSpawner, BaseController, FieldSkillService, SaveSystem, FieldCreator -->

## 19 遇到 Bug 时怎样缩小范围

按钮不亮：先查是否有有效目标、MP、施术者状态，再查是否被行动锁或结算状态挡住。治疗满血目标和没有倒下队友，往往是规则不满足，不是输入坏了。

按键和鼠标都没反应：先看 BattleManager.CanTargetSelect / CanConfirmAction 的状态条件，再看 BattleTargetSelector 输入路径。不要只修 Tab 分支，因为共同的上游条件可能把所有输入都拦住。

数值变化但条不动：检查操作的是当前运行对象，是否调用 HP/MP 通知，UI 是否订阅了正确角色；换场景、切队员后是否解绑旧引用。

只在最后一个敌人死亡时出错：重点检查死亡尾巴、近战归位、时间轴失效引用和结算入口。随意增加 WaitForSeconds 可能暂时掩盖问题，但不会修复错误状态。

最小回归清单：

1. 单体/群体治疗和 MP 药，多人目标切换。
2. 无人阵亡时复活不可用；有人阵亡时可以选到 HUD。
3. Burn 在自身回合开始扣血，最后一跳不漏，致死不弹命令。
4. 最后一敌死亡、后备补位、Argo 归位和胜利流程。
5. 升级后保存读档，属性、道具、位置与事件记录一致。
6. 对比 Battle Demo 的正常胜利与 Story Demo 的 50 HP、黑幕、VN、Demo End；再走一次地图实战，确认自动剧情只在真实 Boss 清除后触发。
7. 保罗探索顶墙时不原地持续跑步；战斗待机剑盾跟随，普攻后归位。Argo 的两招在战斗列表、施法弹字和探索列表中显示 Copy 前缀，Paul 的飞剑不显示。

这份清单是后续验证建议，不表示本次文档整理又完成了整轮 Unity Play 测试。

<!-- sources: BattleManager, BattleTargetSelector, TimeLineUI, Character, SaveSystem -->

## 20 当前边界与下一步

已经有的骨架：探索遇敌、多人回合、技能与道具、Boss 阶段、伤害与恢复反馈、死亡演出、统一探索菜单、属性与技能页、多槽存档。Paul 已有探索跑步和战斗剑盾待机；Boss 演示现在能分别展示正常胜负结算和 50 HP 淡黑转 VN 的剧情出口。

仍需分清“可以运行”和“可交给别人完整体验”。当前玩家与 Boss 资源并未全部最终化，音效和战斗 UI 仍需打磨，洞穴尺度也有待后续调整。装备系统和完整 Buff 系统尚未实现；当前单 Debuff 槽不是通用状态框架。

技术债包括 BattleManager 职责偏多、Boss 配置仍在通用 Character、旧兼容技能列表以及少量旧说明。最明确的文字偏差是 FieldSkillService 的 Debuff 说明仍写行动结束；本文已标注，未擅自修改。

近期优先级建议：从新游戏完整跑一遍到 Demo 结束，同时分别试玩两个调试入口，核对流程、两人队伍的战斗节奏和剧情衔接。调试入口已经能用，但不替代正式路线验收。装备、全量表驱动、大规模重构和洞穴拓宽不必一起变成 Demo 的前置条件。

外部表驱动的下一步应是稳定 ID、明确每个字段的唯一来源、增加导入校验。不是先把已经能运行的 SO 全部删除。模型、音效或美术资源能否随 Demo 分发，也需要按各自授权核对，仓库私有不等于自动获得分发许可。

<!-- sources: BattleManager, Character, FieldSkillService, DebuffState -->

## 术语速查

- 模板：配置资源里的初始数据，不应承载本次战斗的临时状态。
- RuntimeState：本次游戏跨场景保留的内存状态，关闭进程后仍需要存档才能恢复。
- Controller：协调输入或对象行为的组件。并不意味着所有名为 Controller 的类都同样重要。
- Snapshot：某一时刻供展示或结算使用的数据快照。
- DTO：存档传输用的普通字段集合，避免直接保存 Unity 场景对象。
- Event：发布者发出“发生了什么”，订阅者自行响应。图中事件箭头由发布者指向订阅者。
- Coroutine：可以跨多帧等待的流程；等待不是状态校验的替代品。
- SO：ScriptableObject 配置资源。共享引用很方便，但临时状态不应随意写回共享资源。
- Buff / Debuff：增益 / 负面状态；DOT 是持续伤害的一种效果，不是所有 Debuff 都会扣血。

查文件和声明位置从[脚本索引](PROJECT_SCRIPT_INDEX_ZH.md)开始。源码改动后行号可能移动，类名与方法名是更稳定的搜索入口。
