# 当前项目脚本索引

> 2026-11-29 · 玩法基线 `ff331965` · 145 个 C# 文件、183 个类型声明

项目怎样运行，先看[中文项目手册](PROJECT_GUIDE_ZH.md)。这份索引用于查文件和声明位置，只扫描 `Assets/Scripts`（包括项目的调试按钮脚本），不包含 `Assets/Editor`、第三方插件或 `Library` 中的临时验证脚本。

## 常用入口

| 想找什么 | 先看这里 |
| --- | --- |
| 探索移动、撞墙与跑步 | [SimplePlayerMovement.cs](../Assets/Scripts/Filed/SimplePlayerMovement.cs)、[FieldLocomotionVisual.cs](../Assets/Scripts/Filed/FieldLocomotionVisual.cs) |
| 探索遇敌、战斗生成与回场信息 | [EncounterTrigger.cs](../Assets/Scripts/Filed/Encounter/EncounterTrigger.cs)、[BattleSpawner.cs](../Assets/Scripts/Battle/BattleSpawner.cs)、[FieldBattleContext.cs](../Assets/Scripts/Filed/FieldBattleContext.cs) |
| 回合、选目标与镜头 | [BattleManager.cs](../Assets/Scripts/Battle/BattleManager.cs)、[BattleTargetSelector.cs](../Assets/Scripts/Battle/BattleTargetSelector.cs)、[BattleCameraDirector.cs](../Assets/Scripts/Battle/BattleCameraDirector.cs) |
| 技能结算、灼烧与 Boss 二阶段 | [BaseController.cs](../Assets/Scripts/Character/Controller/BaseController.cs)、[DebuffState.cs](../Assets/Scripts/Character/DebuffState.cs)、[EnemyController.cs](../Assets/Scripts/Character/Controller/EnemyController.cs) |
| Copy 技能名、圣光飞剑与背刺 | [Character.cs](../Assets/Scripts/Data/CharacterData/Character.cs)、[BattleHolySwordFeedback.cs](../Assets/Scripts/Character/BattleHolySwordFeedback.cs)、[BattleMeleeFeedback.cs](../Assets/Scripts/Character/BattleMeleeFeedback.cs)、[BattleBackstabSlashFeedback.cs](../Assets/Scripts/Character/BattleBackstabSlashFeedback.cs) |
| Boss 演示、黑幕和结尾 VN | [BossDemoDebugController.cs](../Assets/Scripts/DebugTools/BossDemoDebugController.cs)、[BossStoryRetreatFade.cs](../Assets/Scripts/Battle/BossStoryRetreatFade.cs)、[VNDialoguePanelController.cs](../Assets/Scripts/UI/VNDialoguePanelController.cs) |
| 探索菜单、属性和技能页 | [FieldSystemMenuController.cs](../Assets/Scripts/Filed/FieldSystemMenuController.cs)、[FieldCharacterStatsController.cs](../Assets/Scripts/Filed/FieldCharacterStatsController.cs)、[FieldSkillPanelController.cs](../Assets/Scripts/Filed/FieldSkillPanelController.cs)、[FieldSkillService.cs](../Assets/Scripts/Filed/FieldSkillService.cs) |
| 存档槽、JSON 与队伍恢复 | [SaveLoadPanelController.cs](../Assets/Scripts/UI/SaveLoadPanelController.cs)、[SaveSystem.cs](../Assets/Scripts/Manager/SaveSystem.cs)、[GameSaveData.cs](../Assets/Scripts/Data/SaveData/GameSaveData.cs)、[PartyRuntimeState.cs](../Assets/Scripts/Data/RunTime/PartyRuntimeState.cs) |

保罗的待机不是一个独立脚本。要调姿势，看 [Paul_Battle.prefab](../Assets/Prefabs/Paul_Battle.prefab) 及 [BattleGuard 资源](../Assets/Art/Characters/Paul/BattleGuard)；要找是谁在战斗里生成这个 Prefab，看上表的 BattleSpawner。

## 完整索引

下表按 25 个实际目录分组。`类型名:行号` 指源码中类型名所在的行，包含嵌套类型、枚举和结构体。改动源码后行号可能移动；文件链接与类型名仍可用于定位。

### Assets/Scripts/Battle

| 脚本 | 类型声明 |
| --- | --- |
| [BattleCameraAnchor.cs](../Assets/Scripts/Battle/BattleCameraAnchor.cs) | `BattleCameraAnchor:5` |
| [BattleCameraDirector.cs](../Assets/Scripts/Battle/BattleCameraDirector.cs) | `BattleCameraDirector:5` |
| [BattleFormation.cs](../Assets/Scripts/Battle/BattleFormation.cs) | `FormationSlot:7`、`BattleFormation:16` |
| [BattleManager.cs](../Assets/Scripts/Battle/BattleManager.cs) | `BattleManager:14` |
| [BattleSpawner.cs](../Assets/Scripts/Battle/BattleSpawner.cs) | `SpawnRequest:7`、`BattleSpawner:15`、`PlayerPrefabOverride:18` |
| [BattleTargetSelector.cs](../Assets/Scripts/Battle/BattleTargetSelector.cs) | `BattleTargetSelector:7` |
| [BattleTutorialController.cs](../Assets/Scripts/Battle/BattleTutorialController.cs) | `BattleTutorialController:3` |
| [BossStoryRetreatFade.cs](../Assets/Scripts/Battle/BossStoryRetreatFade.cs) | `BossStoryRetreatFade:6` |

### Assets/Scripts/Character

| 脚本 | 类型声明 |
| --- | --- |
| [BattleAttackFeedback.cs](../Assets/Scripts/Character/BattleAttackFeedback.cs) | `BattleAttackFeedback:7` |
| [BattleBackstabSlashFeedback.cs](../Assets/Scripts/Character/BattleBackstabSlashFeedback.cs) | `BattleBackstabSlashFeedback:5` |
| [BattleBlinkFeedback.cs](../Assets/Scripts/Character/BattleBlinkFeedback.cs) | `BattleBlinkFeedback:6`、`Part:27`、`Burst:35` |
| [BattleBurnFeedback.cs](../Assets/Scripts/Character/BattleBurnFeedback.cs) | `BattleBurnFeedback:6` |
| [BattleDeathFeedback.cs](../Assets/Scripts/Character/BattleDeathFeedback.cs) | `BattleDeathFeedback:7`、`FadeTarget:24` |
| [BattleFireFeedback.cs](../Assets/Scripts/Character/BattleFireFeedback.cs) | `BattleFireFeedback:7` |
| [BattleHealFeedback.cs](../Assets/Scripts/Character/BattleHealFeedback.cs) | `BattleHealFeedback:6` |
| [BattleHitFeedback.cs](../Assets/Scripts/Character/BattleHitFeedback.cs) | `BattleHitFeedback:5` |
| [BattleHolySwordFeedback.cs](../Assets/Scripts/Character/BattleHolySwordFeedback.cs) | `BattleHolySwordFeedback:8` |
| [BattleMagmaFeedback.cs](../Assets/Scripts/Character/BattleMagmaFeedback.cs) | `BattleMagmaFeedback:8`、`Plume:18` |
| [BattleMeleeFeedback.cs](../Assets/Scripts/Character/BattleMeleeFeedback.cs) | `BattleMeleeFeedback:6`、`MeleePhase:8` |
| [DebuffState.cs](../Assets/Scripts/Character/DebuffState.cs) | `DebuffState:1` |
| [Targetable.cs](../Assets/Scripts/Character/Targetable.cs) | `Targetable:5` |

### Assets/Scripts/Character/Controller

| 脚本 | 类型声明 |
| --- | --- |
| [BaseController.cs](../Assets/Scripts/Character/Controller/BaseController.cs) | `BaseController:6` |
| [EnemyController.cs](../Assets/Scripts/Character/Controller/EnemyController.cs) | `EnemyController:6` |
| [PlayerController.cs](../Assets/Scripts/Character/Controller/PlayerController.cs) | `PlayerController:6` |

### Assets/Scripts/Data/CharacterData

| 脚本 | 类型声明 |
| --- | --- |
| [Character.cs](../Assets/Scripts/Data/CharacterData/Character.cs) | `EnemySkillWeightEntry:10`、`Character:31` |
| [CharacterDataBase.cs](../Assets/Scripts/Data/CharacterData/CharacterDataBase.cs) | `CharacterDataBase:5` |
| [CharacterResultSnapshot.cs](../Assets/Scripts/Data/CharacterData/CharacterResultSnapshot.cs) | `CharacterResultSnapshot:7`、`BattleResultPayload:21` |
| [CharacterStatsSnapshot.cs](../Assets/Scripts/Data/CharacterData/CharacterStatsSnapshot.cs) | `CharacterStatsSnapshot:4` |
| [EnemyCharacterDataBase.cs](../Assets/Scripts/Data/CharacterData/EnemyCharacterDataBase.cs) | `EnemyCharacterDataBase:5` |
| [LevelUpResult.cs](../Assets/Scripts/Data/CharacterData/LevelUpResult.cs) | `LevelUpResult:6` |

### Assets/Scripts/Data/ChestData

| 脚本 | 类型声明 |
| --- | --- |
| [ChestRewardData.cs](../Assets/Scripts/Data/ChestData/ChestRewardData.cs) | `ChestRewardData:6` |

### Assets/Scripts/Data/DialogueData

| 脚本 | 类型声明 |
| --- | --- |
| [DialogueData.cs](../Assets/Scripts/Data/DialogueData/DialogueData.cs) | `DialoguePortraitSide:4`、`DialogueLine:11`、`DialogueData:28` |

### Assets/Scripts/Data/EnemyFieldData

| 脚本 | 类型声明 |
| --- | --- |
| [EnemyDataBase.cs](../Assets/Scripts/Data/EnemyFieldData/EnemyDataBase.cs) | `EnemyDataBase:6` |
| [EnemyFieldData.cs](../Assets/Scripts/Data/EnemyFieldData/EnemyFieldData.cs) | `EnemyFieldData:6` |

### Assets/Scripts/Data/ItemData

| 脚本 | 类型声明 |
| --- | --- |
| [ItemData.cs](../Assets/Scripts/Data/ItemData/ItemData.cs) | `ItemData:7` |
| [ItemDataBase.cs](../Assets/Scripts/Data/ItemData/ItemDataBase.cs) | `ItemDataBase:5` |

### Assets/Scripts/Data/PartyInitialData/Script

| 脚本 | 类型声明 |
| --- | --- |
| [PartyInitialData.cs](../Assets/Scripts/Data/PartyInitialData/Script/PartyInitialData.cs) | `PartyInitialData:6` |

### Assets/Scripts/Data/RunTime

| 脚本 | 类型声明 |
| --- | --- |
| [PartyRuntimeState.cs](../Assets/Scripts/Data/RunTime/PartyRuntimeState.cs) | `PartyRuntimeState:5` |
| [TutorialRuntimeState.cs](../Assets/Scripts/Data/RunTime/TutorialRuntimeState.cs) | `TutorialRuntimeState:4` |

### Assets/Scripts/Data/SaveData

| 脚本 | 类型声明 |
| --- | --- |
| [FieldSaveData.cs](../Assets/Scripts/Data/SaveData/FieldSaveData.cs) | `FieldClearedSpawnSaveData:6`、`FieldSaveData:12` |
| [GameSaveData.cs](../Assets/Scripts/Data/SaveData/GameSaveData.cs) | `GameSaveData:2` |
| [InventorySaveData.cs](../Assets/Scripts/Data/SaveData/InventorySaveData.cs) | `InventorySlotSaveData:4`、`InventorySaveData:12` |
| [PartyMemberSaveData.cs](../Assets/Scripts/Data/SaveData/PartyMemberSaveData.cs) | `PartyMemberSaveData:6`、`PartySaveData:29` |
| [TutorialSaveData.cs](../Assets/Scripts/Data/SaveData/TutorialSaveData.cs) | `TutorialSaveData:4` |

### Assets/Scripts/Data/SkillData

| 脚本 | 类型声明 |
| --- | --- |
| [SkillData.cs](../Assets/Scripts/Data/SkillData/SkillData.cs) | `SkillData:7`、`SkillType:32`、`DebuffEffectType:40` |

### Assets/Scripts/Data/TutorialData

| 脚本 | 类型声明 |
| --- | --- |
| [TutorialData.cs](../Assets/Scripts/Data/TutorialData/TutorialData.cs) | `TutorialStep:5`、`TutorialData:16` |

### Assets/Scripts/DebugTools

| 脚本 | 类型声明 |
| --- | --- |
| [ActiveStateWatcher.cs](../Assets/Scripts/DebugTools/ActiveStateWatcher.cs) | `ActiveStateWatcher:5` |
| [BossDemoDebugController.cs](../Assets/Scripts/DebugTools/BossDemoDebugController.cs) | `BossDemoDebugController:5` |
| [DebugReviveButton.cs](../Assets/Scripts/DebugTools/DebugReviveButton.cs) | `DebugReviveButton:6` |
| [InventorySaveLoadDebugTester.cs](../Assets/Scripts/DebugTools/InventorySaveLoadDebugTester.cs) | `InventorySaveLoadDebugTester:5` |
| [PartyRecruitDebugTester.cs](../Assets/Scripts/DebugTools/PartyRecruitDebugTester.cs) | `PartyRecruitDebugTester:5` |
| [SaveSystemDebugTester.cs](../Assets/Scripts/DebugTools/SaveSystemDebugTester.cs) | `SaveSystemDebugTester:5` |

### Assets/Scripts/Enums

| 脚本 | 类型声明 |
| --- | --- |
| [ActionIntent.cs](../Assets/Scripts/Enums/ActionIntent.cs) | `ActionIntent:5` |
| [BattleResult.cs](../Assets/Scripts/Enums/BattleResult.cs) | `BattleResult:5` |
| [CommandType.cs](../Assets/Scripts/Enums/CommandType.cs) | `CommandType:5` |
| [EnemyAiType.cs](../Assets/Scripts/Enums/EnemyAiType.cs) | `EnemyAiType:5` |
| [ItemType.cs](../Assets/Scripts/Enums/ItemType.cs) | `ItemType:5` |
| [SkillTargetType.cs](../Assets/Scripts/Enums/SkillTargetType.cs) | `SkillTargetType:5` |
| [Team.cs](../Assets/Scripts/Enums/Team.cs) | `Team:5` |

### Assets/Scripts/Environment

| 脚本 | 类型声明 |
| --- | --- |
| [CaveCameraConstraint.cs](../Assets/Scripts/Environment/CaveCameraConstraint.cs) | `CaveCameraConstraint:5` |
| [CaveSpawnRecovery.cs](../Assets/Scripts/Environment/CaveSpawnRecovery.cs) | `CaveSpawnRecovery:5` |
| [VolcanoCaveVisibility.cs](../Assets/Scripts/Environment/VolcanoCaveVisibility.cs) | `VolcanoCaveVisibility:5` |

### Assets/Scripts/Filed

| 脚本 | 类型声明 |
| --- | --- |
| [FieldAutoEventRuntimeState.cs](../Assets/Scripts/Filed/FieldAutoEventRuntimeState.cs) | `FieldAutoEventRuntimeState:4`、`FieldAutoEventSaveData:65` |
| [FieldBattleContext.cs](../Assets/Scripts/Filed/FieldBattleContext.cs) | `FieldBattleContext:6` |
| [FieldCameraController.cs](../Assets/Scripts/Filed/FieldCameraController.cs) | `FieldCameraController:5` |
| [FieldCameraSettings.cs](../Assets/Scripts/Filed/FieldCameraSettings.cs) | `FieldCameraSettings:5` |
| [FieldCharacterStatsController.cs](../Assets/Scripts/Filed/FieldCharacterStatsController.cs) | `FieldCharacterStatsController:5` |
| [FieldCreator.cs](../Assets/Scripts/Filed/FieldCreator.cs) | `FieldCreator:5` |
| [FieldData.cs](../Assets/Scripts/Filed/FieldData.cs) | `FieldSpawnPointEntry:5`、`FieldObjectEntry:31`、`FieldRecruitPointEntry:50`、`FieldData:76` |
| [FieldEscMenuInputController.cs](../Assets/Scripts/Filed/FieldEscMenuInputController.cs) | `FieldEscMenuInputController:3` |
| [FieldEscMenuPanelController.cs](../Assets/Scripts/Filed/FieldEscMenuPanelController.cs) | `FieldEscMenuPanelController:6` |
| [FieldLocomotionVisual.cs](../Assets/Scripts/Filed/FieldLocomotionVisual.cs) | `FieldLocomotionVisual:6` |
| [FieldPortraitHudController.cs](../Assets/Scripts/Filed/FieldPortraitHudController.cs) | `FieldPortraitHudController:4` |
| [FieldSaveContext.cs](../Assets/Scripts/Filed/FieldSaveContext.cs) | `FieldSaveContext:4`、`FieldPlayerTransformUtility:55` |
| [FieldSceneTransitionContext.cs](../Assets/Scripts/Filed/FieldSceneTransitionContext.cs) | `FieldSceneTransitionContext:1` |
| [FieldSkillItemView.cs](../Assets/Scripts/Filed/FieldSkillItemView.cs) | `FieldSkillItemView:6` |
| [FieldSkillPanelController.cs](../Assets/Scripts/Filed/FieldSkillPanelController.cs) | `FieldSkillPanelController:7` |
| [FieldSkillService.cs](../Assets/Scripts/Filed/FieldSkillService.cs) | `FieldSkillService:4` |
| [FieldStatusMemberView.cs](../Assets/Scripts/Filed/FieldStatusMemberView.cs) | `FieldStatusMemberView:6` |
| [FieldStatusPanelController.cs](../Assets/Scripts/Filed/FieldStatusPanelController.cs) | `FieldStatusPanelController:9` |
| [FieldSystemMenuController.cs](../Assets/Scripts/Filed/FieldSystemMenuController.cs) | `FieldSystemMenuController:6`、`Page:8` |
| [FieldTutorialController.cs](../Assets/Scripts/Filed/FieldTutorialController.cs) | `FieldTutorialController:3` |
| [SceneTransitionController.cs](../Assets/Scripts/Filed/SceneTransitionController.cs) | `SceneTransitionController:6` |
| [SimplePlayerMovement.cs](../Assets/Scripts/Filed/SimplePlayerMovement.cs) | `SimplePlayerMovement:3` |
| [SmoothCameraFollow.cs](../Assets/Scripts/Filed/SmoothCameraFollow.cs) | `SmoothCameraFollow:5` |

### Assets/Scripts/Filed/Encounter

| 脚本 | 类型声明 |
| --- | --- |
| [EncounterData.cs](../Assets/Scripts/Filed/Encounter/EncounterData.cs) | `BattleIntroCameraType:5`、`EncounterItemDrop:12`、`EncounterEnemyEntry:58`、`EncounterData:71`、`EncounterRewardResult:157`、`EncounterRewardService:165` |
| [EncounterDataBase.cs](../Assets/Scripts/Filed/Encounter/EncounterDataBase.cs) | `EncounterDataBase:6` |
| [EncounterTrigger.cs](../Assets/Scripts/Filed/Encounter/EncounterTrigger.cs) | `EncounterTrigger:6` |

### Assets/Scripts/Filed/EnemySpawn

| 脚本 | 类型声明 |
| --- | --- |
| [EnemyFieldController.cs](../Assets/Scripts/Filed/EnemySpawn/EnemyFieldController.cs) | `EnemyFieldState:3`、`EnemyFieldController:9` |
| [EnemySpawnManager.cs](../Assets/Scripts/Filed/EnemySpawn/EnemySpawnManager.cs) | `EnemySpawnManager:5` |
| [EnemySpawnPoint.cs](../Assets/Scripts/Filed/EnemySpawn/EnemySpawnPoint.cs) | `EnemySpawnRespawnType:5`、`EnemySpawnPoint:11` |

### Assets/Scripts/Filed/FieldObjects

| 脚本 | 类型声明 |
| --- | --- |
| [DemoRouteMarker.cs](../Assets/Scripts/Filed/FieldObjects/DemoRouteMarker.cs) | `DemoRouteMarkerType:7`、`DemoRouteMarker:21` |
| [FieldAutoDialogueEventController.cs](../Assets/Scripts/Filed/FieldObjects/FieldAutoDialogueEventController.cs) | `FieldAutoDialogueEventController:5` |
| [FieldChestController.cs](../Assets/Scripts/Filed/FieldObjects/FieldChestController.cs) | `FieldChestController:6` |
| [FieldDialogueController.cs](../Assets/Scripts/Filed/FieldObjects/FieldDialogueController.cs) | `FieldDialogueController:3` |
| [FieldEndingController.cs](../Assets/Scripts/Filed/FieldObjects/FieldEndingController.cs) | `FieldEndingController:3` |
| [FieldInteractionPromptController.cs](../Assets/Scripts/Filed/FieldObjects/FieldInteractionPromptController.cs) | `FieldInteractionPromptController:5` |
| [FieldRecruitController.cs](../Assets/Scripts/Filed/FieldObjects/FieldRecruitController.cs) | `FieldRecruitController:3` |
| [FieldSceneSpawnPoint.cs](../Assets/Scripts/Filed/FieldObjects/FieldSceneSpawnPoint.cs) | `FieldSceneSpawnPoint:3` |
| [FieldSceneTransitionTrigger.cs](../Assets/Scripts/Filed/FieldObjects/FieldSceneTransitionTrigger.cs) | `FieldSceneTransitionTrigger:3` |
| [FieldToastController.cs](../Assets/Scripts/Filed/FieldObjects/FieldToastController.cs) | `FieldToastController:5` |

### Assets/Scripts/Filed/FieldPartyHp

| 脚本 | 类型声明 |
| --- | --- |
| [FieldPartyHudController.cs](../Assets/Scripts/Filed/FieldPartyHp/FieldPartyHudController.cs) | `FieldPartyHudController:6` |
| [FiledPartyHudItem.cs](../Assets/Scripts/Filed/FieldPartyHp/FiledPartyHudItem.cs) | `FiledPartyHudItem:8` |

### Assets/Scripts/Filed/Inventory

| 脚本 | 类型声明 |
| --- | --- |
| [DraggableItem.cs](../Assets/Scripts/Filed/Inventory/DraggableItem.cs) | `DraggableItem:7` |
| [FieldInventoryInputController.cs](../Assets/Scripts/Filed/Inventory/FieldInventoryInputController.cs) | `FieldInventoryInputController:5` |
| [FieldInventoryItemView.cs](../Assets/Scripts/Filed/Inventory/FieldInventoryItemView.cs) | `FieldInventoryItemView:9` |
| [FieldInventoryPanelController.cs](../Assets/Scripts/Filed/Inventory/FieldInventoryPanelController.cs) | `FieldInventoryPanelController:8` |
| [FieldInventoryPartyTargetPanelController.cs](../Assets/Scripts/Filed/Inventory/FieldInventoryPartyTargetPanelController.cs) | `FieldInventoryPartyTargetPanelController:4` |
| [FieldPauseState.cs](../Assets/Scripts/Filed/Inventory/FieldPauseState.cs) | `FieldPauseState:5` |
| [InventoryRuntimeState.cs](../Assets/Scripts/Filed/Inventory/InventoryRuntimeState.cs) | `InitialItemStack:6`、`InventorySlotState:13`、`InventoryRuntimeState:34` |
| [InventorySlot.cs](../Assets/Scripts/Filed/Inventory/InventorySlot.cs) | `InventorySlot:6` |

### Assets/Scripts/Manager

| 脚本 | 类型声明 |
| --- | --- |
| [ResultCharacterPanelController.cs](../Assets/Scripts/Manager/ResultCharacterPanelController.cs) | `ResultCharacterPanelController:9` |
| [SaveSystem.cs](../Assets/Scripts/Manager/SaveSystem.cs) | `SaveSlotInfo:7`、`SaveSystem:19` |

### Assets/Scripts/UI

| 脚本 | 类型声明 |
| --- | --- |
| [ActorHighLight.cs](../Assets/Scripts/UI/ActorHighLight.cs) | `ActorHighLight:7` |
| [ActorHighLightController.cs](../Assets/Scripts/UI/ActorHighLightController.cs) | `ActorHighLightController:5` |
| [BasePanel.cs](../Assets/Scripts/UI/BasePanel.cs) | `BasePanel:6` |
| [BattleCommandPanel.cs](../Assets/Scripts/UI/BattleCommandPanel.cs) | `BattleCommandPanel:6` |
| [BattleDebuffHud.cs](../Assets/Scripts/UI/BattleDebuffHud.cs) | `BattleDebuffHud:6` |
| [BattleEndPanelController.cs](../Assets/Scripts/UI/BattleEndPanelController.cs) | `BattleEndPanelController:10`、`PanelState:12` |
| [CharacterResultItemView.cs](../Assets/Scripts/UI/CharacterResultItemView.cs) | `CharacterResultItemView:8` |
| [DemoEndController.cs](../Assets/Scripts/UI/DemoEndController.cs) | `DemoEndController:5` |
| [DialoguePanelController.cs](../Assets/Scripts/UI/DialoguePanelController.cs) | `DialoguePanelController:6` |
| [FloatingText.cs](../Assets/Scripts/UI/FloatingText.cs) | `FloatingText:6` |
| [HpBar.cs](../Assets/Scripts/UI/HpBar.cs) | `HpBar:7` |
| [ItemPanelController.cs](../Assets/Scripts/UI/ItemPanelController.cs) | `ItemPanelController:7` |
| [LevelUpPopController.cs](../Assets/Scripts/UI/LevelUpPopController.cs) | `LevelUpPopController:6` |
| [RewardPopController.cs](../Assets/Scripts/UI/RewardPopController.cs) | `RewardPopController:6` |
| [SaveLoadPanelController.cs](../Assets/Scripts/UI/SaveLoadPanelController.cs) | `SaveLoadPanelController:7`、`Mode:9` |
| [SaveSlotView.cs](../Assets/Scripts/UI/SaveSlotView.cs) | `SaveSlotView:6` |
| [SkillNamePopController.cs](../Assets/Scripts/UI/SkillNamePopController.cs) | `SkillNamePopController:9` |
| [SkillPanelController.cs](../Assets/Scripts/UI/SkillPanelController.cs) | `SkillPanelController:6` |
| [TargetCircle.cs](../Assets/Scripts/UI/TargetCircle.cs) | `TargetCircle:6` |
| [TargetCircleController.cs](../Assets/Scripts/UI/TargetCircleController.cs) | `TargetCircleController:5` |
| [TimeLineIcon.cs](../Assets/Scripts/UI/TimeLineIcon.cs) | `TimeLineIcon:10` |
| [TimelineIconView.cs](../Assets/Scripts/UI/TimelineIconView.cs) | `TimelineIconView:6`、`TimeLineState:38` |
| [TimeLineUI.cs](../Assets/Scripts/UI/TimeLineUI.cs) | `TimeLineUI:8` |
| [TitleMenuController.cs](../Assets/Scripts/UI/TitleMenuController.cs) | `TitleMenuController:7` |
| [TutorialPanelController.cs](../Assets/Scripts/UI/TutorialPanelController.cs) | `TutorialPanelController:8` |
| [UIManager.cs](../Assets/Scripts/UI/UIManager.cs) | `UIManager:6` |
| [VNDialoguePanelController.cs](../Assets/Scripts/UI/VNDialoguePanelController.cs) | `VNDialoguePanelController:8` |

### Assets/Scripts/UI/Player

| 脚本 | 类型声明 |
| --- | --- |
| [ItemItemView.cs](../Assets/Scripts/UI/Player/ItemItemView.cs) | `ItemItemView:8` |
| [PlayerHpHud.cs](../Assets/Scripts/UI/Player/PlayerHpHud.cs) | `PlayerHpHud:6` |
| [PlayerHpHudUI.cs](../Assets/Scripts/UI/Player/PlayerHpHudUI.cs) | `PlayerHpHudUI:5` |
| [PlayerHudItem.cs](../Assets/Scripts/UI/Player/PlayerHudItem.cs) | `PlayerHudItem:10` |
| [SkillItemView.cs](../Assets/Scripts/UI/Player/SkillItemView.cs) | `SkillItemView:9` |
