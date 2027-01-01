using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ConstrainedExecution;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UI;
using static UnityEngine.GraphicsBuffer;


public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance{ get; private set; }
    //c#event 广播，当行动者改变时触发
    public event Action<BaseController, BaseController> OnActionChanged;
    public event Action<List<BaseController>> OnTimeLineOrdered;
    //目标锁定TargetCircle 用event
    public event Action<BaseController> OnTargetChanged;
    public event Action<bool> OnInputStateChanged;
    //当前actor //高光//镜头
    public event Action<BaseController>OnCurrentActorChanged;
    //向外广播战斗是否结束
    public event Action<BattleResultPayload> OnBattleEnded;
    //道具数量改变
    public Action<ItemData, int> OnItemCountChanged;

    // public List<Character> characters = new List<BaseController>();
    public List<BaseController> controllers = new List<BaseController>();
    private readonly HashSet<BaseController> _dyingEnemies = new HashSet<BaseController>();
    private bool _meleeRecoveryPending;
    
    public bool isActing = false;
    public bool battleEnded = false;
    public bool isBattle = true;
    public bool isBattleReady = false;

    public PlayerController player;
    public EnemyController enemy;
    //时间轴相关
    public GameObject timeLineIconPrefab;
    public RectTransform actionBarPanel;

    

   // public List<RectTransform> slots;

    private Dictionary<BaseController, TimeLineIcon> timeLineIcons = new Dictionary<BaseController, TimeLineIcon>();
    
    public IReadOnlyDictionary<BaseController,TimeLineIcon>TimeLineIcons=>timeLineIcons;

    [SerializeField] private float actionValueDecreasePerSecond = 10f / 0.75f; // 连续推进行动值，数值等价于旧版每 0.1 秒扣 Speed / 0.75。

    private bool _reorderRequested;
    private readonly List<BaseController> _lastPublishedOrdered = new();
    //当前行动者
    private BaseController _currentActor;
    //当前目标
    private  BaseController  _currentTarget;
    //当前浏览目标
    private BaseController _previewTarget;
    //当前目标类型
    private SkillTargetType _currentTargetType;

    
    private bool actionChosen = false;
    //时间轴相关
    [SerializeField] private RectTransform actionbarPanel;// 原来的layout root
    [SerializeField] private RectTransform iconVisualRoot;//新增：icon显示层
    [SerializeField] private GameObject slotPrefab;//新增：slot预制体
   

    [SerializeField] private VerticalLayoutGroup actionBarLayout;
    [SerializeField] private float timelineMoveTime= 0.25f;

    private readonly List<RectTransform>_slots=new List<RectTransform>();

    [SerializeField] private BattleFormation formation;
    //点击检测相关   
    [SerializeField] private BattleTargetSelector targetSelector;
    //生成相关
    [SerializeField] private BattleSpawner spawner;
    //选中模块相关
    [SerializeField] private TargetCircle targetCirclePrefab;
    [SerializeField] private Canvas worldSpaceCanvs;
    //战斗指令模块相关
    [SerializeField] private BattleCommandPanel commandPanel;
    [SerializeField] private SkillPanelController skillPanel;
    //弹出技能名字相关
    [SerializeField] private SkillNamePopController skillNamePopUp;
    //道具相关
    [SerializeField] private ItemPanelController itemPanel;
    [SerializeField] private List<ItemData> startingItems=new List<ItemData>();
    [SerializeField] private List<int> startItemCounts = new List<int>();


    //经验相关
    [SerializeField] private LevelUpPopController levelUpPopup;
    private List<LevelUpResult> _lastLevelUpResults= new List<LevelUpResult>();

    public IReadOnlyList<LevelUpResult>LastLevelUpResults=> _lastLevelUpResults;

    //战斗镜头相关
    [SerializeField] private BattleCameraDirector cameraDirector;
    [Header("Battle Presentation Timing")]
    [SerializeField] private float attackCameraLeadTime = 0.25f;
    [SerializeField] private float attackImpactHoldTime = 0.15f;

    [SerializeField] private float skillCameraLeadTime = 0.2f;
    [SerializeField] private float skilllimpactHoldTime = 0.15f;

    private Dictionary<ItemData, int> _itemCounts = new Dictionary<ItemData, int>();
    private readonly Dictionary<BaseController, Dictionary<SkillData, int>> _enemySkillCooldowns = new();

    private CommandType _currentCommand=CommandType.None;

    private TargetCircle _targetCircle;

    private bool _timelineDirty = false;//需要刷新时间轴UI

    private bool _battleStartSequencePlayed=false;

    private bool _timelineInitialized = false;

    

    private SkillData _selectedSkill;
    private ItemData _selectedItem;

    public BaseController CurrentActor => _currentActor;
    public BaseController CurrentTarget => _currentTarget;
    public BaseController PreviewTarget => _previewTarget;
    public CommandType CurrentCommand=> _currentCommand;

    // A lethal hit clears CurrentTarget before the attacker returns to formation.
    public bool IsFocusingSingleEnemy => isActing && !battleEnded && (_currentTarget != null || actionChosen)
        && _currentTargetType == SkillTargetType.EnemySingle && CanTargetSelect()
        && (_currentCommand == CommandType.Attack || (_currentCommand == CommandType.Skill && !skillPanel.IsOpen));
    public bool HasConfirmedAction => actionChosen;
   
    void Awake()
    {
        Instance = this;
        

        if (targetCirclePrefab != null&&worldSpaceCanvs!=null)
        {
            _targetCircle=Instantiate(targetCirclePrefab,worldSpaceCanvs.transform);
            _targetCircle.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (commandPanel != null)
            commandPanel.OnCommandSelected += HandleCommandSelected;
        skillPanel.OnSkillSelected += HandleSkillSelected;
        skillPanel.OnCancel += HandleSkillCancel;
        itemPanel.OnItemSelected += HandleItemSelected;
    }
    private void OnDisable()
    {
        if (commandPanel != null)
            commandPanel.OnCommandSelected -= HandleCommandSelected;
        skillPanel.OnSkillSelected -= HandleSkillSelected;
        skillPanel.OnCancel -= HandleSkillCancel;
        itemPanel.OnItemSelected -= HandleItemSelected;
    }
   
    private void Start()
    {
        
    }

    void Update()
    {
        if (battleEnded) return;//如果战斗结束，跳过本次更新
        if (isActing) return;//正在行动中，跳过本次更新
        if (!isBattleReady) return;//战斗未准备好，跳过本次更新
        if (IsWaitingForLastEnemyDeath())
            return;
        if (TryStartBossStoryRetreat())
            return;

        updateActionValues(Time.deltaTime);

    }
    private void LateUpdate()
    {
        if (!_reorderRequested) return;
        _reorderRequested = false;

        //统一计算本帧最终顺序//UI的发布顺序
        var ordered = controllers
            .Where(c => c != null && !c.isDead && c.data != null && !c.data.isDead)
            .OrderBy(GetTurnOrderValue)
            .ToList();

        //顺序完全没变：不发布，不做重排/动画（解决每个回合卡一下）
        if (isSameOrder(ordered, _lastPublishedOrdered))
            return;

        _lastPublishedOrdered.Clear();
        _lastPublishedOrdered.AddRange(ordered);

        PublishOrdered(ordered);
    }
    private void EnsureSlotCount(int requiredCount)
    {
        if (actionbarPanel == null || slotPrefab == null) return;
        //不够就补slot，够了就显示/隐藏
        while (_slots.Count < requiredCount)
        {
            var go = Instantiate(slotPrefab, actionbarPanel);
            var rt = go.GetComponent<RectTransform>();
            if(rt!=null)
                _slots.Add(rt);
        }
        for (int i = 0; i < _slots.Count; i++)
        {
            bool shouldShow = i < requiredCount;
            if (_slots[i] != null && _slots[i].gameObject.activeSelf!=shouldShow)
                _slots[i].gameObject.SetActive(shouldShow);
        }
        //强制刷新布局
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(actionbarPanel);
    }
    public void RegisterCharacter(BaseController character)
    {

        //没上场的不注册
        if (character == null || character.data == null) return;
        //重复调用guard 去重guard
        if (controllers.Contains(character))
        {          
            return;
        }
        if (timeLineIcons.ContainsKey(character))
        {
            return;
        }
        if (!character.data.isOnField) return;
        Debug.Log($"[RegisterCharacter] {character?.data?.Name} go={character?.name}");
        controllers.Add(character);
        Debug.Log($"[BattleManager] Register Charcter:{character.data.Name}");


        /* if (!isBattleReady&&controllers.Count >= 2)
         {
             InitializeBattle();
         }*/
        if (ShouldShowInTimeline(character))
        {
            // Dead characters stay in controllers for revive targeting, but should not appear on the timeline.
            var iconobj = Instantiate(timeLineIconPrefab, iconVisualRoot);
            var icon = iconobj.GetComponent<TimeLineIcon>();
            icon.Bind(character);
            timeLineIcons.Add(character, icon);
        }
        if (isBattleReady)
        {
            TryPlaceIntoFormation(character);
        }else if (controllers.Count >= 2)
        {
            InitializeBattle();
        }


        //character.data.ActionValue = character.data.MaxActionValue; //初始行动值设为最大值
        FindObjectOfType<TimeLineUI>()?.BuildCache();

        character.OnRevied -= HandleCharacterRevived;
        character.OnRevied += HandleCharacterRevived;
        _timelineDirty= true;//注册角色后需要刷新时间轴
        //RequestReorder();//最后一帧搞一下
    }

    private bool ShouldShowInTimeline(BaseController controller)
    {
        if (controller == null || controller.data == null)
            return false;

        // Dead characters can be revive targets, but they should not take timeline slots.
        return controller.data.isOnField && !controller.isDead && !controller.data.isDead && controller.data.Hp > 0;
    }

    void InitializeBattle()
    {
        if (isBattleReady) return;
        foreach (var character in controllers)
        {
            character.data.ActionValue = character.data.MaxActionValue; //初始行动值设为最大值
        }

        PlaceAllExistingControllersIntoFormation();

        isBattleReady = true;
        //开局就刷新一次 UI 排列
        RequestReorder();
       // InitItemInventory();
        _lastLevelUpResults.Clear();

        Debug.Log("[BattleManager] Battle Ready!");    
        if(!_battleStartSequencePlayed)
        {
            
            StartCoroutine(BattleStartSequenceRountine());
        }
    }
    private IEnumerator BattleStartSequenceRountine()
    {
       
        //等一帧，等所有都准备好
        yield return null;
        BaseController firstPlayer= controllers.FirstOrDefault(c => c != null && c.data != null && c.data.Team == Team.Player);

        BaseController firstEnemy = controllers.FirstOrDefault(c => c != null && c.data != null && c.data.Team == Team.Enemy);

        if (cameraDirector != null && firstPlayer != null && firstEnemy != null)
        {
            BattleIntroCameraType introCameraType = spawner != null ? spawner.GetIntroCameraType() : BattleIntroCameraType.Normal;
            BaseController normalFocusActor = GetNextActionFriendlyActor();
            BaseController normalFocusTarget = GetFirstAliveTargetByTeam(Team.Enemy);
            yield return StartCoroutine(cameraDirector.PlayBattleStartSequence(firstPlayer, firstEnemy, introCameraType, normalFocusActor, normalFocusTarget));
        }
        TryShowGroupEncounterPopup();
        _battleStartSequencePlayed = true;
    }
    private BaseController GetNextActionFriendlyActor()
    {
        return controllers
            .Where(c => c != null && c.data != null && c.data.Team == Team.Player && !c.isDead && !c.data.isDead && c.data.isOnField)
            .OrderBy(GetTurnOrderValue)
            .FirstOrDefault();
    }
    //每次算出ordered，都统一走一个函数
    private void PublishOrdered(List<BaseController> ordered)
    {
        UpdateTimeLineUI(ordered);
        OnTimeLineOrdered?.Invoke(ordered);
    }
    private float GetTurnOrderValue(BaseController controller)
    {
        if(controller==null||controller.data==null)
            return float.MaxValue;
        if(controller.isDead||controller.data.isDead||!controller.data.isOnField)
            return float.MaxValue;
        if(controller.data.ActionValue<=0f)
            return controller.data.ActionValue;
        if(controller.data.Speed<=0f)
            return float.MaxValue;

        return controller.data.ActionValue / controller.data.Speed;
    }
    void updateActionValues(float deltaTime)
    {
        controllers.RemoveAll(c => c == null); //移除已销毁的角色//清掉Destroy后留下的空位，防止空引用
        if (isActing) return;
        // 每帧按真实经过时间推进行动值，避免固定刷新间隔造成角色突然插队。
        foreach (var c in controllers)
        {
            if (c == null || c.data == null) continue;
            if (c.isDead) continue; //死亡角色不行动
            if (!c.data.isOnField) continue;
            // 速度越快，行动值减少越快。
            c.data.ActionValue -= c.data.Speed * actionValueDecreasePerSecond * deltaTime;
        }
        //找出行动值最小的角色(谁最接近0)
        var ordered = controllers
            .Where(c => c != null && !c.isDead&&c.data!=null&&c.data.isOnField)
            .OrderBy(GetTurnOrderValue)
            .ToList();
       // Debug.Log("Ordered:" + string.Join(",", ordered.Select(x => x.data.Name)));
       
        //更新ui
        var nextActor= ordered.FirstOrDefault();
        if(nextActor != null && nextActor.data.ActionValue <= 0 && !isActing)
        {
            //先确定当前行动者（让ui有事实源）
            SetCurrentActor(nextActor);

            //用当前ordered 推一次nextActor 之后的顺序，通知ui刷新
            //统一发布一次（位置和next都更新）
              RequestReorder();//只请求刷新一次

            StartCoroutine(PerformTrun(nextActor));
        }
        else
        {
            //更新ui//普通 排序更新//平时也统一发布
           RequestReorder();
        }
    }
    IEnumerator PerformTrun(BaseController actor)
    {
        //SetCurrentActor(actor);

        //战斗结束终止行动
        if (battleEnded)
            yield break;

        isActing = true;
        actor.data.isActing = true;
        Debug.Log($"{actor.data.Name}开始行动！");
        //轮到角色时，先处理持续伤害
        if (!battleEnded && actor != null && actor.data != null && !actor.isDead)
        {
            int previousHp = actor.data.Hp;
            actor.TickDebuffAtTurnStart();
            if (actor.data.Hp < previousHp)
            {
                CheckBattleEnd(actor, actor);
                yield return new WaitForSeconds(0.3f);
                TryStartBossStoryRetreat();
            }
        }
        //被灼烧击倒或者战斗结束，直接跳过行动
        if (battleEnded||actor==null||actor.data==null||actor.isDead||actor.data.isDead||actor.data.Hp<=0)

        {
            isActing = false;

            if(actor!=null&&actor.data!=null)
                actor.data.isActing = false;

            yield break;
        }


        //模拟执行动作
        yield return new WaitForSeconds(1.5f); //等待1秒，模拟行动时间
        while (!battleEnded && IsWaitingForLastEnemyDeath())
        {
            yield return null;
        }
        if (battleEnded||actor == null || actor.data == null || actor.data.isDead)
        {
            isActing = false;
            if (actor != null && actor.data != null)
                actor.data.isActing = false;
            yield break;
        }
        //
        if (actor.data.Team==Team.Player)
        {
            //等待玩家输入
            Debug.Log("等待玩家输入指令...");
            yield return StartCoroutine(WaitForPlayerAction(actor));
            if (actor == null || actor.data == null || actor.data.isDead)
            {
                isActing = false;
                if(actor != null && actor.data != null)
                    actor.data.isActing = false;
                yield break;
            }
        }
        else
        {
            //敌人自动行动            
            yield return StartCoroutine(WaitForEnemyAction(actor));
            if (actor == null || actor.data == null || actor.data.isDead)
            {
                isActing = false;
                if (actor != null && actor.data != null)
                    actor.data.isActing = false;
                yield break;
            }
        }
        
        if (actor == null || actor.data == null)
        {
            isActing = false;
            yield break;
        }
        //行动完成后恢复行动值      
        if (!battleEnded && !actor.isDead && actor.data.Hp > 0)
        {
            actor.data.ActionValue = actor.data.MaxActionValue;
            _timelineDirty = true;
        }

        if (_timelineDirty)
        {
            _timelineDirty = false;
            RequestReorder();
        }
        actor.data.isActing = false;
        isActing = false;
        
        Debug.Log($"{actor.data.Name}结束行动！");
    }
    IEnumerator WaitForPlayerAction(BaseController actor)
    {
        actionChosen = false;

        _currentCommand = CommandType.None;
        //回合开始先自动选一个目标（如果当前目标无效的话）
        //进入玩家决策状态时，刷新到默认对峙镜头
        targetSelector.AutoPickTargetIfNeeded(actor);
        if(_currentTarget!=null&&_battleStartSequencePlayed==true)
            cameraDirector?.FocusBattlePreviewShot(actor, _currentTarget);

        if (commandPanel != null)
        {
            TryShowCommandPanel();
        }
        while (!actionChosen)
        {

            //debug 经验系统用
            if (Input.GetKeyDown(KeyCode.T))
            {
                actor.data.GainExp(120);
            }

            if (battleEnded) {
                actionChosen=true;
                yield break;
            }
                
            //skillPanel 返回commandPanel
            HandleSkillCancel();
            //itemPanel 返回commandPanel
            HandleItemCancel();
            //选中返回
            HandleCancelInput();

            if (_currentCommand == CommandType.Run)
            {
                HandleRun(actor);
                actionChosen = true;
            }
            else if (ReadActionConfirmation(actor))
            {
                var target = _currentTarget;
                if (_currentCommand == CommandType.Attack)
                {
                    ConfirmTargetSelection();
                    yield return StartCoroutine(PlayAttackSequence(actor, target));
                }
                else if (_currentCommand == CommandType.Skill)
                {
                    yield return StartCoroutine(ConfirmSelectedSkill(actor));
                }
                else if (_currentCommand == CommandType.Item && UseItem(actor, _selectedItem, target))
                {
                    CheckBattleEnd(actor, target);
                    ConfirmTargetSelection();
                }
            }
            yield return null;
        }
        if (commandPanel != null)
            commandPanel.Hide();
    }
    IEnumerator WaitForEnemyAction(BaseController actor)
    {
        // 保留敌方回合开始前的短暂停顿。
        yield return new WaitForSeconds(0.5f);

        if (actor == null || actor.data == null || actor.isDead || actor.data.Hp <= 0 || battleEnded)
            yield break;

        SkillData skill = null;
        EnemyController boss = actor as EnemyController;
        if (boss != null && boss.HasBossPhaseTwoPattern)
        {
            if (boss.TryEnterBossPhaseTwo())
            {
                ShowBattleEventPopup("Phase 2");
                yield return new WaitForSeconds(1.2f);
            }

            if (boss.IsBossPhaseTwo)
            {
                SkillData aoe = actor.data.bossPhaseTwoAoeSkill;
                if (boss.IsBossCharging)
                {
                    if (actor.data.Mp >= aoe.mpCost && GetAliveOpponentTargets(actor).Count > 0)
                    {
                        // This fixed two-action pattern replaces the random AI cooldown for this skill.
                        try
                        {
                            yield return StartCoroutine(PlayGroupSkillSequence(actor, aoe));
                        }
                        finally
                        {
                            if (boss != null) boss.ClearBossCharge();
                        }
                        AdvanceEnemySkillCooldowns(actor);
                        yield return new WaitForSeconds(1f);
                        yield break;
                    }
                    boss.ClearBossCharge();
                }
                else if (boss.TryTakeBossPhaseTwoOpeningSkill(out SkillData openingSkill))
                {
                    if (IsEnemySkillReady(actor, openingSkill))
                        skill = openingSkill;
                }
                else if (boss.TryBeginBossCharge())
                {
                    cameraDirector?.FocusActorTurnShot(actor);
                    ShowBattleEventPopup("Charging: " + aoe.skillName);
                    AdvanceEnemySkillCooldowns(actor);
                    yield return new WaitForSeconds(1.2f);
                    yield break;
                }
            }
        }

        if (skill == null)
            skill = ChooseEnemySkill(actor);

        if (skill == null)
        {
            Debug.LogWarning(
                $"[EnemyAI] {actor?.data?.Name} has no usable skill.");

            AdvanceEnemySkillCooldowns(actor);
            yield break;
        }

        // 群体技能不需要选择单个 target，
        // 由群体行动协程统一取得全部存活对手。
        if (IsGroupTarget(skill.targetType))
        {
            yield return StartCoroutine(
                PlayGroupSkillSequence(actor, skill));
        }
        else
        {
            BaseController target =
                ChooseEnemyTarget(actor, skill);

            if (target == null)
            {
                Debug.LogWarning(
                    $"[EnemyAI] {actor?.data?.Name} could not find " +
                    $"a valid target for {skill.skillName}.");
                yield break;
            }

            yield return StartCoroutine(
                PlayEnemyActionSequence(actor, target, skill));
        }

        // Existing cooldowns advance once after this enemy finishes its own turn.
        AdvanceEnemySkillCooldowns(actor);
        RegisterEnemySkillCooldown(actor, skill);

        yield return new WaitForSeconds(1f);
    }
    private IEnumerator PlayAttackSequence(BaseController actor,BaseController target)
    {
        return PlayMeleeSequence(actor, target, null, null);
    }

    private IEnumerator PlayMeleeSequence(BaseController actor, BaseController target, SkillData skill, BattleMeleeFeedback backstab)
    {
        if (!CanResolveAttack(actor, target) || (skill != null && actor.data.Mp < skill.mpCost))
            yield break;

        var feedback = actor.GetComponent<BattleAttackFeedback>();
        bool animatedMelee = skill != null ? backstab != null && backstab.IsReady
            : feedback != null && feedback.UsesMeleeAnimation;
        if (animatedMelee) _meleeRecoveryPending = true;
        cameraDirector?.LockCamera();
        try
        {
            if (animatedMelee)
            {
                Vector3? arrival = backstab != null ? backstab.GetContactPosition(target.transform, fromBehind: true) : (Vector3?)null;
                cameraDirector?.FocusMeleeAttackShot(actor, target, attackCameraLeadTime, arrival);
            }
            else
                cameraDirector?.FocusPlayerSideInteractionShot(actor, target, attackCameraLeadTime);
            yield return new WaitForSeconds(attackCameraLeadTime);
            if (cameraDirector != null)
                yield return new WaitUntil(() => cameraDirector == null || !cameraDirector.IsMoving);
            if (!CanResolveAttack(actor, target) || (skill != null && actor.data.Mp < skill.mpCost)) yield break;

            if (skill == null) ShowSkillName("Attack");
            Action impact = () =>
            {
                if (!CanResolveAttack(actor, target)) return;
                if (skill == null) target.TakeDamage(actor.data.Attack);
                else actor.UseSkill(skill, target);
                CheckBattleEnd(actor, target);
            };
            Action focusContact = () => { if (cameraDirector != null) cameraDirector.FocusMeleeContactShot(actor, target); };
            Action focusReturn = () => { if (cameraDirector != null) cameraDirector.RestoreMeleeTravelShot(); };
            if (skill != null && animatedMelee && backstab != null)
                yield return backstab.Play(target.transform, impact, focusContact, focusReturn, fromBehind: true);
            else if (skill == null && feedback != null && feedback.isActiveAndEnabled)
                yield return feedback.Play(target.transform, impact, focusContact, focusReturn);
            else
                impact();

            yield return new WaitForSeconds(attackImpactHoldTime);
        }
        finally
        {
            if (animatedMelee) _meleeRecoveryPending = false;
            cameraDirector?.UnlockCamera();
            if (animatedMelee && this != null && gameObject.activeInHierarchy && gameObject.scene.isLoaded)
                CheckBattleEnd(null, null);
        }
    }

    private bool CanResolveAttack(BaseController actor, BaseController target)
    {
        return !battleEnded && actor != null && actor.data != null
            && !actor.isDead && actor.data.Hp > 0 && target != null && target.data != null
            && !target.isDead && target.data.Hp > 0 && actor.data.Team != target.data.Team;
    }
    private IEnumerator PlaySkillSequence(BaseController actor,BaseController target,SkillData skill,SkillTargetType targetType)
    {
        if(actor==null||target==null||skill==null)
            yield break;
        var melee = actor.GetComponent<BattleMeleeFeedback>();
        if (melee != null && melee.MatchesBackstab(skill))
        {
            yield return PlayMeleeSequence(actor, target, skill, melee);
            yield break;
        }
        var fireFeedback = actor.GetComponent<BattleFireFeedback>();
        bool playFire = fireFeedback != null && fireFeedback.isActiveAndEnabled && fireFeedback.MatchesSkill(skill);
        var swordFeedback = actor.GetComponent<BattleHolySwordFeedback>();
        bool playSword = swordFeedback != null && swordFeedback.isActiveAndEnabled && swordFeedback.MatchesSkill(skill);

        cameraDirector?.LockCamera();
        try
        {
            if (playFire || playSword)
                cameraDirector?.FocusPlayerSideInteractionShot(actor, target);
            else
                PlaySkillCamera(actor, target, skill, targetType);

            yield return new WaitForSeconds(skillCameraLeadTime);
            if (actor == null || target == null) yield break;

            if (playFire)
            {
                if (cameraDirector != null)
                    yield return new WaitUntil(() => cameraDirector == null || !cameraDirector.IsMoving);
                if (!CanResolveAttack(actor, target) || actor.data.Mp < skill.mpCost || fireFeedback == null)
                    yield break;
                yield return fireFeedback.Play(target, () =>
                {
                    if (!CanResolveAttack(actor, target) || actor.data.Mp < skill.mpCost) return;
                    actor.UseSkill(skill, target);
                    CheckBattleEnd(actor, target);
                });
            }
            else if (playSword)
            {
                if (cameraDirector != null)
                    yield return new WaitUntil(() => cameraDirector == null || !cameraDirector.IsMoving);
                if (!CanResolveAttack(actor, target) || actor.data.Mp < skill.mpCost || swordFeedback == null)
                    yield break;
                yield return swordFeedback.Play(target, () =>
                {
                    if (!CanResolveAttack(actor, target) || actor.data.Mp < skill.mpCost) return;
                    actor.UseSkill(skill, target);
                    CheckBattleEnd(actor, target);
                });
            }
            else
            {
                actor.UseSkill(skill, target);
                CheckBattleEnd(actor, target);
            }
            yield return new WaitForSeconds(skilllimpactHoldTime);
        }
        finally
        {
            cameraDirector?.UnlockCamera();
        }
    }
    private IEnumerator PlayEnemyActionSequence(BaseController actor, BaseController target,SkillData skill)
    {
        if (actor == null || actor.data == null || skill == null)
            yield break;
        if (target == null || target.data == null || target.data.isDead)
            yield break;

        bool isSelfSkill=skill.targetType == SkillTargetType.Self || target == actor;
        bool isEnemyToEnemySkill=actor.data.Team == Team.Enemy && target.data.Team==Team.Enemy;
        var attackFeedback = actor.GetComponent<BattleAttackFeedback>();

        cameraDirector?.LockCamera();
        try
        {
            if (isEnemyToEnemySkill)
            {
                cameraDirector?.FocusEnemyGroup();
            }
            //自身技能看自己
            else if (isSelfSkill)
            {
                cameraDirector?.FocusActorTurnShot(actor);
            }
            else if (attackFeedback != null && attackFeedback.UsesBounce && attackFeedback.MatchesSkill(skill))
            {
                cameraDirector?.FocusBounceAttackShot(actor, target, skillCameraLeadTime);
            }
            else
            {
                cameraDirector?.FocusPlayerSideInteractionShot(actor, target);
            }

            //给镜头一点时间
            yield return new WaitForSeconds(skillCameraLeadTime);
            if (actor == null || target == null) yield break;

            var fireFeedback = actor.GetComponent<BattleFireFeedback>();
            if (attackFeedback != null && attackFeedback.isActiveAndEnabled && attackFeedback.MatchesSkill(skill))
            {
                yield return attackFeedback.Play(target.transform, () =>
                {
                    if (!CanResolveAttack(actor, target)) return;
                    actor.UseSkill(skill, target);
                    CheckBattleEnd(actor, target);
                });
            }
            else if (fireFeedback != null && fireFeedback.isActiveAndEnabled && fireFeedback.MatchesSkill(skill))
            {
                if (cameraDirector != null)
                    yield return new WaitUntil(() => cameraDirector == null || !cameraDirector.IsMoving);
                if (!CanResolveAttack(actor, target) || actor.data.Mp < skill.mpCost) yield break;
                yield return fireFeedback.Play(target, () =>
                {
                    if (!CanResolveAttack(actor, target) || actor.data.Mp < skill.mpCost) return;
                    actor.UseSkill(skill, target);
                    CheckBattleEnd(actor, target);
                });
            }
            else
            {
                yield return new WaitForSeconds(0.5f);
                actor.UseSkill(skill, target);
                CheckBattleEnd(actor, target);
            }

            //给镜头一点时间看结果
            yield return new WaitForSeconds(skilllimpactHoldTime);
        }
        finally
        {
            cameraDirector?.UnlockCamera();
        }
    }
    /// <summary>
    /// 敌方对全部存活对手使用群体技能的行动流程。
    /// </summary>
    /// <param name="actor"></param>
    /// <param name="skill"></param>
    /// <returns></returns>
    private IEnumerator PlayGroupSkillSequence(BaseController actor, SkillData skill)
    {
        if (actor == null || actor.data == null || skill == null)
            yield break;
        //在执行技能前，获取所有目标
        List<BaseController> targets = GetGroupSkillTargets(actor, skill);

        if (targets.Count == 0)
            yield break;

        var magmaFeedback = actor.GetComponent<BattleMagmaFeedback>();
        bool playMagma = magmaFeedback != null && magmaFeedback.isActiveAndEnabled && magmaFeedback.MatchesSkill(skill);
        bool playerAllyGroup = actor.data.Team == Team.Player && skill.targetType == SkillTargetType.AllyAll;
        cameraDirector?.LockCamera();
        try
        {
            if (cameraDirector != null)
            {
                if (!playerAllyGroup)
                {
                    cameraDirector.FocusActorTurnShot(actor);
                    yield return new WaitUntil(() => cameraDirector == null || !cameraDirector.IsMoving);

                    yield return new WaitForSeconds(0.25f);
                }
                //群体技能镜头聚焦玩家组
                if (playMagma)
                    cameraDirector.FocusGroupEffectShot(magmaFeedback.GetPresentationBounds(targets));
                else
                    FocusSkillGroup(actor, skill);
                yield return new WaitUntil(()=> cameraDirector == null || !cameraDirector.IsMoving);
            }
            // 镜头到达玩家全队后稍微停顿，再结算伤害。
            yield return new WaitForSeconds(skillCameraLeadTime);

            if (battleEnded || actor == null || actor.data == null || actor.isDead
                || actor.data.Hp <= 0 || actor.data.Mp < skill.mpCost) yield break;
            targets = GetGroupSkillTargets(actor, skill);
            if (targets.Count == 0) yield break;
            System.Action<IReadOnlyList<BaseController>> resolve = impacted =>
            {
                if (battleEnded || actor == null || actor.data == null || actor.isDead
                    || actor.data.Hp <= 0 || actor.data.Mp < skill.mpCost) return;
                actor.UseSkillOnTargets(skill, impacted);
                foreach (BaseController target in impacted)
                {
                    if (battleEnded) break;
                    CheckBattleEnd(actor, target);
                }
            };
            if (playMagma && magmaFeedback != null && magmaFeedback.isActiveAndEnabled)
                yield return magmaFeedback.Play(targets, resolve);
            else
                resolve(targets);

            // 保留伤害结果的展示时间。
            yield return new WaitForSeconds(skilllimpactHoldTime);
        }
        finally
        {
            cameraDirector?.UnlockCamera();
        }
    }

    private void PlaySkillCamera(BaseController actor,BaseController target,SkillData skill,SkillTargetType targetType)
    {
        if (actor == null || skill == null)
            return;

        switch (targetType)
        {
            case SkillTargetType.Self:
                cameraDirector?.FocusPlayerGroup();
                break;

            case SkillTargetType.EnemySingle:
                //单体敌方技能，沿用浏览/交战镜头规则
                if (target != null)
                    cameraDirector?.FocusPlayerSideTargetPreviewShot(actor, target);
                break;

            case SkillTargetType.AllySingle:
                
                cameraDirector?.FocusPlayerGroup();
                break;

            case SkillTargetType.AllyDeadSingle:
                
                cameraDirector?.FocusPlayerGroup();
                break;

            default:
                cameraDirector?.FocusBattlePreviewShot(actor,target);
                break;
        }
    }
    private SkillData ChooseEnemySkill(BaseController actor)
    {
        var skills = actor.Skills;
        bool canUseGenericHeal=actor.data.enemyAiType!=EnemyAiType.Boss;

        if (canUseGenericHeal&&actor.data.Hp < actor.data.MaxHp * 0.5f&&actor.healUsedCount<2)
        {
            var heal = FindSkillByType(actor.Skills, SkillType.Heal);
       
            if (heal != null && IsEnemySkillReady(actor, heal) && GetBestHealTarget(actor) != null)
            {
                return heal;
            }
        }
        var damageSkills = FindSkillsByType(actor.Skills, SkillType.Damage);
        damageSkills.AddRange(FindSkillsByType(actor.Skills, SkillType.ApplyDebuff));
        damageSkills.RemoveAll(skill => !IsEnemySkillReady(actor, skill));

        // Configured phase-two AOE must never bypass its charging turn through random selection.
        if (actor is EnemyController boss && boss.HasBossPhaseTwoPattern&&boss.IsBossPhaseTwo)
            damageSkills.RemoveAll(skill => skill == actor.data.bossPhaseTwoAoeSkill);
       
        if (damageSkills.Count == 0)
            return null;
        
        return ChooseWeightedEnemySkill(actor, damageSkills);
    }
    //单个
    /// <summary>
    /// Returns whether this enemy can currently select the skill.
    /// </summary>
    private bool IsEnemySkillReady(BaseController actor, SkillData skill)
    {
        if (actor == null || actor.data == null || skill == null || actor.data.Mp < skill.mpCost)
            return false;
        if (skill.skillType == SkillType.ApplyDebuff && !skill.HasValidDebuff)
            return false;

        return !_enemySkillCooldowns.TryGetValue(actor, out Dictionary<SkillData, int> cooldowns)
            || !cooldowns.TryGetValue(skill, out int remainingTurns)
            || remainingTurns <= 0;
    }

    /// <summary>
    /// Advances cooldowns only when the owning enemy completes one of its own turns.
    /// </summary>
    private void AdvanceEnemySkillCooldowns(BaseController actor)
    {
        if (actor == null
            || !_enemySkillCooldowns.TryGetValue(actor, out Dictionary<SkillData, int> cooldowns))
        {
            return;
        }

        List<SkillData> skills = new List<SkillData>(cooldowns.Keys);

        foreach (SkillData skill in skills)
        {
            int nextRemainingTurns = cooldowns[skill] - 1;

            if (nextRemainingTurns <= 0)
                cooldowns.Remove(skill);
            else
                cooldowns[skill] = nextRemainingTurns;
        }

        if (cooldowns.Count == 0)
            _enemySkillCooldowns.Remove(actor);
    }

    /// <summary>
    /// Starts the configured cooldown after the enemy has used the skill.
    /// </summary>
    private void RegisterEnemySkillCooldown(BaseController actor, SkillData skill)
    {
        if (actor == null || skill == null || skill.enemyCooldownTurns <= 0)
            return;

        if (!_enemySkillCooldowns.TryGetValue(actor, out Dictionary<SkillData, int> cooldowns))
        {
            cooldowns = new Dictionary<SkillData, int>();
            _enemySkillCooldowns.Add(actor, cooldowns);
        }

        cooldowns[skill] = skill.enemyCooldownTurns;

        Debug.Log(
            $"[EnemyAI] Skill cooldown started. " +
            $"actor={actor.data?.Name}, " +
            $"skill={skill.skillName}, " +
            $"turns={skill.enemyCooldownTurns}");
    }
    private SkillData FindSkillByType(IReadOnlyList<SkillData> skills,SkillType type)
    {
        if (skills == null) return null;
         
        for(int i = 0; i < skills.Count; i++)
        {
            var skill = skills[i];
            if (skill != null && skill.skillType == type)
                return skill;
        }
        return null;
    }
    /// <summary>
    /// 根据当前角色配置的技能权重，从候选技能中抽取一个。
    /// 没有配置权重的技能默认使用权重 1。
    /// </summary>
    private SkillData ChooseWeightedEnemySkill(BaseController actor,IReadOnlyList<SkillData> candidateSkills)
    {
        if (actor == null || actor.data == null)
            return null;
        if (candidateSkills == null || candidateSkills.Count == 0)
            return null;
        int totalWeight = 0;

        //计算总权重
        foreach(SkillData skill in candidateSkills)
        {
            if(skill==null)
                continue;

            int weight= actor.data.GetEnemySkillWeight(skill);
            totalWeight += Mathf.Max(0,weight);
        }
        if (totalWeight <= 0)
        {
            // Invalid weights should not make the enemy skip its turn.
            Debug.LogWarning(
                $"[EnemyAI] All candidate skill weights are zero. " +
                $"Falling back to random selection. actor={actor.data.Name}");

            int randomIndex = UnityEngine.Random.Range(0, candidateSkills.Count);
            return candidateSkills[randomIndex];
        }
        //random.range 的 int版本不包含上限，所以这里用 totalWeight 作为上限
        int roll=UnityEngine.Random.Range(0,totalWeight);
        int accumulatedWeight= 0;

        foreach(SkillData skill in candidateSkills)
        {
            if (skill == null)
                continue;
            int weight = Mathf.Max(
                0,
                actor.data.GetEnemySkillWeight(skill));

            if (weight == 0)
                continue;

            int rangeStart = accumulatedWeight;
            accumulatedWeight += weight;

            if (roll < accumulatedWeight)
            {
                Debug.Log(
                     $"[EnemyAI] Weighted skill selected. " +
                     $"actor={actor.data.Name}, " +
                     $"skill={skill.skillName}, " +
                     $"roll={roll}, " +
                     $"range=[{rangeStart}, {accumulatedWeight}), " +
                     $"totalWeight={totalWeight}");

                return skill;
            }
        }
        return null;
    }
    private List<SkillData> FindSkillsByType(IReadOnlyList<SkillData> skills,SkillType type)
    {
        List<SkillData> result = new List<SkillData>();

        if (skills == null) return result;

        for(int i = 0; i < skills.Count; i++)
        {
            var skill = skills[i];
            if (skill != null && skill.skillType == type)
            {
                result.Add(skill);
            }
        }
        return result;
    }
    private BaseController ChooseEnemyTarget(BaseController actor, SkillData skill)
    {
        if (actor == null || skill == null)
            return null;
        switch (skill.targetType)
        {
            case SkillTargetType.EnemySingle:
                //敌人的敌人=玩家 这里使用的函数其实是通用函数
                return GetRandomEnemyTarget(actor);
            case SkillTargetType.AllySingle:
                if (skill.skillType == SkillType.Heal)
                    return GetBestHealTarget(actor);

                return GetRandomAllyTarget(actor);
            case SkillTargetType.Self:
                return actor;
            default:
                Debug.LogWarning($"[EnemyAI] Unsupported target type: {skill.targetType}");

                return null;
        }
    }
    private BaseController GetBestHealTarget(BaseController actor)
    {
        if (actor == null || actor.data == null)
            return null;

        BaseController best = null;
        float lowestHpRatio=float.MaxValue;//先设置一个极大的数，当作当前最低血量比例

        foreach(var unit in controllers)
        {
            if (unit == null || unit.data == null) continue;
            if (unit.data.Team != actor.data.Team) continue;
            if (unit.isDead || unit.data.isDead) continue;
            if (!unit.data.isOnField) continue;
            if (unit.data.Hp >= unit.data.MaxHp) continue;

            //当前这个单位的血量百分比
            float hpRatio=(float)unit.data.Hp/unit.data.MaxHp;

            if (hpRatio < lowestHpRatio)
            {
                //对比
                lowestHpRatio = hpRatio;
                best = unit;
            }
        }
        return best;
    }
    /*private List<BaseController> GetAliveAllies(BaseController actor)
    {
        List<BaseController> result = new List<BaseController>();
        if (actor == null || actor.data == null)
            return result;
        foreach (var unit in )
    }*/
    //检测战斗是否结束（任何一方全灭）
    void CheckBattleEnd(BaseController attacker, BaseController target)
    {
        if (battleEnded) return;
        if (target != null && (target.data == null || target.data.Hp > 0)) return;
        _lastLevelUpResults.Clear();
        //不要立刻battle Ended=true
        //判断是否还有任何存在的单位
        bool enemyAlive = controllers.Any(c=>c!=null&&c.data!=null&&!c.data.isDead&&!c.isDead&&c.data.Team==Team.Enemy);
        bool allyAlive = controllers.Any(c=>c!=null&&c.data!=null&&!c.data.isDead&&!c.isDead&&c.data.Team==Team.Player);

        // A dying enemy still owns its slot until the visual finishes and reserves can fill it.
        if (!enemyAlive && allyAlive && (_dyingEnemies.Count > 0 || _meleeRecoveryPending)) return;

        if (!enemyAlive||!allyAlive)
        {
            var result = !enemyAlive ? BattleResult.Win : BattleResult.Lose;    
           HandleBattleEnd(result);          
        }
    }
    //战斗结束后的处理
    private bool TryStartBossStoryRetreat()
    {
        if (battleEnded || !FieldBattleContext.IsBossStoryBattle)
            return false;

        bool bossAtRetreatHp = controllers.Any(unit => unit != null && !unit.isDead
            && FieldBattleContext.IsBossStoryRetreatTarget(unit.data)
            && unit.data.Hp > 0 && unit.data.Hp <= FieldBattleContext.BossStoryRetreatHp);
        if (!bossAtRetreatHp || !controllers.Any(unit => unit != null && unit.data != null
            && unit.data.Team == Team.Player && !unit.isDead && unit.data.Hp > 0))
            return false;

        battleEnded = true;
        actionChosen = true;
        commandPanel?.Hide();
        skillPanel?.Hide();
        itemPanel?.Hide();
        SetCurrentTarget(null);
        ClearBattleStatuses();
        OnInputStateChanged?.Invoke(false);
        PartyRuntimeState.UpdateFromBattleController(controllers);
        BossStoryRetreatFade.Begin(FieldBattleContext.LastFieldSceneName);
        return true;
    }

    private void HandleBattleEnd(BattleResult result)
    {
        if (battleEnded) return;

         battleEnded = true;
        commandPanel?.Hide();
        skillPanel?.Hide();
        itemPanel?.Hide();

        
        ClearBattleStatuses();
        //强制关闭输入
        OnInputStateChanged?.Invoke(false);
        //清空上一次升级结果
        _lastLevelUpResults.Clear();
        // Win rewards are handled by EncounterRewardService now.
        // BattleManager still stores level-up results so the existing result UI can keep reading LastLevelUpResults.
       EncounterRewardResult rewardResult= null;

        if (result == BattleResult.Win)
        {
            FieldBattleContext.MarkTriggerdEnemyCleared();
            const int fallbackRewardExp = 120;
             rewardResult = EncounterRewardService.GrantRewards(
                spawner != null ? spawner.CurrentEncounterDatas : null,
                controllers,
                fallbackRewardExp);
            _lastLevelUpResults.AddRange(rewardResult.levelUpResults);

            //胜利后: 经验，等级，hp/mp回写状态
            PartyRuntimeState.UpdateFromBattleController(controllers);
        }
       
        //Lose 不回写
        //retry 是继续使用进入战斗前的partyruntimestate

        //结算快照
        var snapshots = BuildPartySnapShots();
        var payload = new BattleResultPayload(result, snapshots,rewardResult);
        Debug.Log($"[BattleManager] snapshots count={snapshots?.Count ?? -1}");
        if (snapshots != null && snapshots.Count > 0)
            Debug.Log($"[BattleManager] first={snapshots[0].Name} hp={snapshots[0].hp}/{snapshots[0].maxhp}");
        //广播战斗结束
        OnBattleEnded?.Invoke(payload);
    }
    private bool UseItem(BaseController actor,ItemData item,BaseController target)
    {
        if(actor==null||item==null||target==null) return false;

        if (!CanUseItem(item))
        {
            Debug.Log($"[Item]{item.itemName}is out of stock");
            return false;
        }

        // Check the effect before consuming the item, so full HP/MP or placeholder Buff items do not waste inventory.
        if (!CanApplyBattleItemEffect(item, target))
        {
            Debug.Log($"[Item] {item.itemName} cannot be used on {target.data?.Name}");
            return false;
        }

        if (!ConsumeItem(item))
        {
            Debug.Log($"[Item] failed to consume {item.itemName}");
            return false;
        }

        ShowSkillName(item.itemName);
        ApplyBattleItemEffect(item, target);
        return true;
    }
    private bool CanApplyBattleItemEffect(ItemData item, BaseController target)
    {
        if (item == null || target == null || target.data == null)
            return false;

        switch (item.itemtype)
        {
            case ItemType.Heal:
                return !target.data.isDead && target.data.Hp > 0 && target.data.Hp < target.data.MaxHp;
            case ItemType.RestoreMp:
                return !target.data.isDead && target.data.Hp > 0 && target.data.Mp < target.data.MaxMp;
            case ItemType.Revive:
                return target.data.isDead || target.data.Hp <= 0;
            case ItemType.Buff:
                Debug.Log("[Item] Buff item type is only a placeholder for now.");
                return false;
            default:
                return false;
        }
    }
    private void ApplyBattleItemEffect(ItemData item, BaseController target)
    {
        switch (item.itemtype)
        {
            case ItemType.Heal:
                target.Heal(item.power);
                Debug.Log($"[ItemHeal]{_currentActor.name} used item {_currentTarget.name} has healed {item.power}HP {_currentTarget.name} current HP={_currentTarget.data.Hp} ");
                break;
            case ItemType.RestoreMp:
                target.RestoreMp(item.power);
                Debug.Log($"[ItemMP]{_currentActor.name} used item {_currentTarget.name} restored {item.power}MP {_currentTarget.name} current MP={_currentTarget.data.Mp} ");
                break;
            case ItemType.Revive:
                target.Revive(item.power);
                Debug.Log($"[ItemRevive]{_currentActor.name} used item {_currentTarget.name} revived with {item.power}HP.");
                break;
        }
    }
    private List<CharacterResultSnapshot> BuildPartySnapShots()
    {
        var list= new List<CharacterResultSnapshot>();

        /*Debug.Log($"[Snapshots] controllers count={controllers.Count}");
        foreach (var c in controllers)
        {
            if (c == null) { Debug.Log("[Snapshots] null controller"); continue; }
            if (c.data == null) { Debug.Log($"[Snapshots] {c.name} data=NULL"); continue; }
            Debug.Log($"[Snapshots] {c.name} team={c.data.Team} name={c.data.Name}");
        }*/
        foreach (var c in GetPlayerControllersInPartyOrder())
        {
            if (c == null || c.data == null) continue;

            list.Add(new CharacterResultSnapshot
            {
                //portrait=c.portrait,//只有这个是走basecontroller 拿数据。下面的都是从character拿的数据
                portrait= c.data.Portrait,//因为现在角色数据里也有头像了，所以直接从数据里拿
                Name = c.data.Name,
                hp = c.data.Hp,
                maxhp = c.data.MaxHp,
                mp= c.data.Mp,
                maxmp= c.data.MaxMp,
                level= c.data.Level,
                exp= c.data.Exp,
                expToNextLevel= c.data.GetExpToNextLevel()
            });          
        }

        return list;
    }
    /*1. 从 controllers 里拿出所有玩家 controller
      2. 遍历 PartyRuntimeState.PartyMembers
      3. 每个队伍成员都去 battle controllers 里找对应 controller
      4. 找到了就按 PartyRuntimeState 的顺序加入 ordered
      5. 没匹配上的 controller 追加到最后*/
    private List<BaseController> GetPlayerControllersInPartyOrder()
    {
        var playerControllers = controllers
            .Where(c => c != null && c.data != null && c.data.Team == Team.Player)
            .ToList();

        var ordered = new List<BaseController>();

        // PartyRuntimeState is the stable source of party order; controllers can move when a dead player is revived.
        foreach (var partyMember in PartyRuntimeState.PartyMembers)
        {
            BaseController matched = FindMatchingController(playerControllers, partyMember);
            if (matched == null)
                continue;

            ordered.Add(matched);
            playerControllers.Remove(matched);
        }

        // Keep any unexpected/new player controllers instead of silently dropping them.
        ordered.AddRange(playerControllers);

        return ordered;
    }

    private BaseController FindMatchingController(List<BaseController> playerControllers, Character partyMember)
    {
        if (playerControllers == null || partyMember == null)
            return null;

        if (!string.IsNullOrWhiteSpace(partyMember.characterId))
        {
            BaseController byId = playerControllers.FirstOrDefault(c =>
                c != null &&
                c.data != null &&
                !string.IsNullOrWhiteSpace(c.data.characterId) &&
                c.data.characterId == partyMember.characterId);

            if (byId != null)
                return byId;
        }

        return playerControllers.FirstOrDefault(c =>
            c != null &&
            c.data != null &&
            c.data.Name == partyMember.Name);
    }

    void UpdateTimeLineUI(List<BaseController> ordered)
    {
        if (ordered == null || ordered.Count == 0) return;
        Debug.Log($"[UpdateTimeLineUI] updateTimeLineUI called");

        EnsureSlotCount(ordered.Count);

        
        if (!_timelineInitialized)
        {
            for (int i = 0; i < ordered.Count; i++)
            {
                var c = ordered[i];
                if (!timeLineIcons.TryGetValue(c, out var icon) || icon == null) continue;
               if(i>=_slots.Count||_slots[i]==null) continue;
                //直接把icon 变成slot 的子物体，让layoutGroup 帮忙排好位置

               var rt=icon.GetComponent<RectTransform>();
                if (rt == null) continue;
                if (rt.parent != iconVisualRoot)
                    rt.SetParent(iconVisualRoot, false);

                rt.anchoredPosition = _slots[i].anchoredPosition;
              
            }
            
            _timelineInitialized = true;
            return;
        }
        for(int i = 0; i < ordered.Count; i++)
        {
            var c=ordered[i];
            if (!timeLineIcons.TryGetValue(c, out var icon) || icon == null) continue;
            if (i > _slots.Count || _slots[i] == null) continue;

            var rt= icon.GetComponent<RectTransform>();
            if (rt == null) continue;

            if(rt.parent!=iconVisualRoot)
                rt.SetParent(iconVisualRoot, false);

            Vector2 targetPos = _slots[i].anchoredPosition;

            icon.MoveToSlot(targetPos, timelineMoveTime);
        }
    }
   /* void UpdateTimeLineUI(List<BaseController> ordered)
    {
        if (ordered == null || ordered.Count == 0) return;
        Debug.Log($"[UpdateTimeLineUI] updateTimeLineUI called");


        //0)第一个，只让layout 把位置摆正，防止初次乱飞
        if(!_timelineInitialized)
        {
            for (int i = 0; i < ordered.Count; i++)
            {
                var c = ordered[i];
                if (!timeLineIcons.TryGetValue(c, out var icon) || icon == null) continue;
                //icon.transform.SetParent(actionBarPanel, false);
                icon.transform.SetSiblingIndex(i);
            }
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(actionBarPanel);
            _timelineInitialized = true;
            return;
        }
        //如果上一次还在移动，先杀掉（避免重入）
        _moveTween?.Kill();
        _moveTween = null;

        //1）记录旧位置(排序前)
        var oldPositions = new Dictionary<RectTransform, Vector2>(timeLineIcons.Count);

        foreach (var kv in timeLineIcons)
        {
            if (kv.Value == null) continue;

            var rt=kv.Value.GetComponent<RectTransform>();
            if (rt != null)
                oldPositions[rt] = rt.anchoredPosition;
        }
        //2)重新排序（layout 重新计算位置）
        for (int i = 0; i < ordered.Count; i++)
        {
            var c = ordered[i];
            if (!timeLineIcons.TryGetValue(c, out var icon)||icon==null) continue;

            //直接把prefab 变成actionbarpanel 的子物体
            icon.transform.SetParent(actionBarPanel, false);

            //改兄弟顺序。让layoutGroup 自动重排
            icon.transform.SetSiblingIndex(i);  
        }
        //3)强制刷新布局-此时每个icon的anchoredPosition 已经变成“目标”位置了
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(actionBarPanel);

        //4）缓存目标位置，（排序后，被拉回就位置以前）
        var targetPos = new Dictionary<RectTransform, Vector2>(oldPositions.Count);
        foreach(var kv in oldPositions)
        {
            var rt= kv.Key;
            if (rt == null) continue;
            targetPos[rt] = rt.anchoredPosition;
        }

        //5)Added! 关掉layoutGroup，避免tween动画时 layoutGroup干扰位置
        if(actionBarLayout !=null)actionBarLayout.enabled = false;

        //6)把icon位置拉回旧位置（排序后，先都拉回原来位置）
        foreach (var kv in oldPositions)
        { 
            if(kv.Key!=null)
                kv.Key.anchoredPosition = kv.Value;
        }

        //7)tween 到新位置(用一个sequence管理)
        var seq=DOTween.Sequence();
        foreach (var kv in targetPos)
        {
            var rt=kv.Key;
            var pos = kv.Value;
            if (rt == null) continue;

            //避免同一个rt重复挂多个移动tween
            rt.DOKill(false);//只杀掉rt的位移tween

            seq.Join(rt.DOAnchorPos(pos, timelineMoveTime).SetEase(Ease.OutCubic));
        }
        //8） 动画结束后，重新打开layoutGroup（如果有的话），让布局恢复正常
        seq.OnComplete(() =>
        {
            if (actionBarLayout != null) actionBarLayout.enabled = true;
           //重新让layout对其一次
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(actionBarPanel);
        });

        _moveTween = seq;
    }*/
    public void NotifyDeath(BaseController dead)
    {
        if (dead == null || dead.data == null) return;
        if (dead.data.Team == Team.Enemy && !_dyingEnemies.Add(dead)) return;
        if(_currentTarget==dead)
            SetCurrentTarget(null);
        StartCoroutine(HandleDeathCoroutine(dead));
    }
    private IEnumerator HandleDeathCoroutine(BaseController dead)
    {
        if (dead == null||dead.data==null) yield break;

        if (_currentTarget == dead)
            SetCurrentTarget(null);

        //先标记为死亡&禁用，避免参与其他逻辑
        dead.data.isDead = true;
        dead.data.Hp = 0;
        dead.enabled = false;

        //如果当前行动者是死亡角色，清除当前行动者
        if (CurrentActor == dead)
            SetCurrentActor(null);
  
        //从所有逻辑入口中移除（最关键）//时间轴
        if (dead.data.Team == Team.Enemy)
            controllers.Remove(dead);

        //ui和列表移除，避免后续tick/行动中被访问到
        //ui层.移除时间轴图标
        if (timeLineIcons.TryGetValue(dead, out var icon) && icon != null)
        {
            timeLineIcons.Remove(dead);
            Destroy(icon.gameObject);          
        }
        else
        {
            timeLineIcons.Remove(dead);
        }
        //站位层，只有敌人需要释放站位
        if (dead.data.Team == Team.Enemy)
        {
            dead.data.isOnField = false;
            foreach (var collider in dead.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
        }
            //刷新时间轴(避免ui 还显示旧顺序)
            // _timelineDirty = true;//需要时间轴更新
            RequestReorder();


        //表现层，隐藏并摧毁角色本体//敌人的情况下
        if (dead.data.Team == Team.Enemy)
        {
            try
            {
                var feedback = dead.GetComponent<BattleDeathFeedback>();
                if (feedback != null && feedback.isActiveAndEnabled)
                    yield return feedback.Play();
            }
            finally
            {
                _dyingEnemies.Remove(dead);
            }

            if (dead != null)
            {
                dead.gameObject.SetActive(false);
                formation.Release(dead, out _);
                Destroy(dead.gameObject);
            }
            spawner?.TryFillOneEnemy();
            CheckBattleEnd(null, null);
        }
        else
        {
            //Player 不销毁
            //TODO:进入倒地状态，（濒死）状态机
            Debug.Log($"[Player Down Message] {dead.data.Name} is Down!");
            yield break;
        }   
    }
    //设置当前行动者，并触发事件 也是唯一改变_currentActor的地方
    private void SetCurrentActor(BaseController next)
    {
        if (_currentActor == next) return;
        var prev = _currentActor;
        _currentActor = next;
        _currentCommand = CommandType.None;
        NotifyInputState();

        Debug.Log($"[Battle] Invoke OnActionChanged: {(prev ? prev.name : "null")} -> {(next ? next.name : "null")}");
        
        /*var del = OnActionChanged;
        Debug.Log($"[Battle] OnActionChanged subs={(del == null ? 0 : del.GetInvocationList().Length) }");*/
        Debug.Log($"[Battle] OnActionChanged subs={(OnActionChanged == null ? 0 : OnActionChanged.GetInvocationList().Length)} prev={prev?.data?.Name} cur={_currentActor?.data?.Name}");
        OnActionChanged?.Invoke(prev, _currentActor);

        OnCurrentActorChanged?.Invoke(_currentActor);

        bool playerTurn = (_currentActor != null && _currentActor.data != null && _currentActor.data.Team == Team.Player&&_currentCommand==CommandType.Attack||_currentCommand==CommandType.Skill);
        OnInputStateChanged?.Invoke(playerTurn);
       // UpdataTargetIndicatorVisibility();
    }
    //设置当前目标，并触发事件 也是唯一改变_currentTarget的地方
    public void SetCurrentTarget(BaseController target)
    {
        if (_currentTarget != null && _currentTarget != target)
            _currentTarget.SetTargeted(false);

        _currentTarget = target;

        if(_currentTarget !=null)
            _currentTarget.SetTargeted(true);

      /*  if (_currentTarget == target) return;
        //TODO: 这里重新选当前的敌人会取消选中。然后如果进行攻击的话。伤害不会判定。要么进行防呆处理：必须选中敌人才能攻击要么进行别的处理
        if (_currentTarget != null) _currentTarget.SetTargeted(false);
        _currentTarget = target;
        if (_currentTarget != null) _currentTarget.SetTargeted(true);
        Debug.Log($"[SetCurrentTarget] now = {_currentTarget?.data.Name}");*/
        OnTargetChanged?.Invoke(_currentTarget);

        //判断圈圈是否在player回合 并且发送广播
       // bool playerTurn = (_currentActor != null && _currentActor.data != null && _currentActor.data.Team == Team.Player && _currentCommand == CommandType.Attack || _currentCommand == CommandType.Skill);
        //OnInputStateChanged?.Invoke(playerTurn);

    }
    public void SetPreviewTarget(BaseController target)
    {
        _previewTarget = target;
        if (_currentActor != null && _previewTarget != null && _currentActor.data != null && _currentActor.data.Team == Team.Player)
        {
            if (_currentCommand == CommandType.Attack)
            {
                cameraDirector?.FocusPlayerSideTargetPreviewShot(_currentActor, _previewTarget);
            }else if (_currentCommand == CommandType.Skill && _selectedSkill != null)
            {
                if (_currentTargetType == SkillTargetType.EnemySingle)
                {
                    cameraDirector?.FocusPlayerSideTargetPreviewShot(_currentActor, _previewTarget);
                }
                if (_currentTargetType == SkillTargetType.AllySingle)
                {
                    cameraDirector?.FocusPlayerGroup();
                }
                if (_currentTargetType == SkillTargetType.Self)
                {
                    cameraDirector?.FocusPlayerGroup();
                }
                if (_currentTargetType == SkillTargetType.AllyDeadSingle)
                {
                    cameraDirector?.FocusPlayerGroup();
                }
            }
            else if (_currentCommand == CommandType.Item && _selectedItem != null)
            {
                if (_currentTargetType == SkillTargetType.EnemySingle)
                {
                    cameraDirector?.FocusPlayerSideTargetPreviewShot(_currentActor, _previewTarget);
                }
                if (_currentTargetType == SkillTargetType.AllySingle || _currentTargetType == SkillTargetType.AllyDeadSingle)
                {
                    cameraDirector?.FocusPlayerGroup();
                }
            }
        }
    }
    private bool CanTargetSelect()
    {
        if (_currentActor == null || _currentActor.data == null)
            return false;
        if (_currentActor.data.Team != Team.Player)
            return false;
        if (_currentCommand == CommandType.Attack)
            return true;
        if (_currentCommand == CommandType.Skill)
        {
            if (_selectedSkill == null) return false;
            if (IsGroupTarget(_selectedSkill.targetType)) return false;
            // return _selectedSkill.targetType != SkillTargetType.Self;
            return true;
        }
        if (_currentCommand == CommandType.Item)
        {
            if (_selectedItem == null) return false;
            return true;
        }
        return false;
    }
    private bool ReadActionConfirmation(BaseController actor)
    {
        // Group skills have no single target, but still need Space to confirm.
        bool group = _currentCommand == CommandType.Skill && _selectedSkill != null
            && IsGroupTarget(_selectedSkill.targetType);
        if (!group && !CanTargetSelect()) return false;

        if (TutorialPanelController.IsTutorialActive || Time.timeScale <= 0f
            || (skillPanel != null && skillPanel.IsOpen) || (itemPanel != null && itemPanel.IsOpen))
        {
            targetSelector.ResetClicks();
            commandPanel?.SetConfirmHint(false);
            return false;
        }

        if (!group)
            targetSelector.HandleTargetSelectionInput(actor, _currentTargetType);

        bool valid = group || targetSelector.IsValidTarget(actor, _currentTarget, _currentTargetType);
        if (_currentCommand == CommandType.Item)
            valid = valid && CanApplyBattleItemEffect(_selectedItem, _currentTarget);

        bool ready = valid && CanConfirmAction();
        bool confirm = ready && (Input.GetKeyDown(KeyCode.Space) || (!group && targetSelector.HasDoubleClick));
        commandPanel?.SetConfirmHint(ready && !confirm, !group);
        if (confirm || !valid) targetSelector.ResetClicks();
        return confirm;
    }

    private void ConfirmTargetSelection()
    {
        actionChosen = true;
        OnInputStateChanged?.Invoke(false);
    }

    private bool CanConfirmAction()
    {
        return cameraDirector == null || !cameraDirector.IsMoving || cameraDirector.IsPreviewPan;
    }
    private void NotifyInputState()
    {
        targetSelector?.ResetClicks();
        commandPanel?.SetConfirmHint(false);
        OnInputStateChanged?.Invoke(CanTargetSelect());
    }
    private void RequestReorder()
    {
        _reorderRequested = true;
    }
   
   public void RegisterController(BaseController ctrl)
    {
        if (ctrl == null) return;

        if (controllers.Contains(ctrl)) return;//防止重复注册
        //if (ctrl == null || ctrl.data == null) return;
        //已上场=已占位 不要调整formation
        if (!ctrl.data.isOnField)
        {
            TryPlaceIntoFormation(ctrl);//仅用于“场景手动摆放但未占位的”旧流程
            if (!ctrl.data.isOnField) return;//不上场就不注册
        }
        
        Debug.Log($"[Register]{ctrl.data.Name} OnFiled={ctrl.data.isOnField} stack={Environment.StackTrace}");

        RegisterCharacter(ctrl);
    }
    private static bool isSameOrder(List<BaseController> a, List<BaseController> b)
    {
        if (a == null || b == null) return false;
        if(a.Count!=b.Count) return false;
        for(int i = 0; i < a.Count; i++)
        {
            if (!ReferenceEquals(a[i], b[i]))
                return false;
        }
        return true;
    }
    public void UnregisterContoller(BaseController ctrl)
    {
       if(ctrl == null) return;

       controllers.Remove(ctrl);

        if (timeLineIcons.TryGetValue(ctrl, out var icon) && icon != null)
            Destroy(icon.gameObject);

        timeLineIcons.Remove(ctrl);
        
        _timelineDirty = true;//注销角色后需要刷新时间轴

      //  RequestReorder();
    }
    //最小占槽并且对齐
    public bool TryPlaceIntoFormation(BaseController ctrl)
    {
        if (ctrl == null || ctrl.data == null || formation == null) return false;

        if (ctrl.data.isOnField) return true;//已上场就不重复调整formation

        var team = ctrl.data.Team;//根据队伍找对应槽位
        int slotIndex = formation.FindFirstEmpty(team);
        if (slotIndex < 0) return false;

        if (!formation.TryOccupy(team, slotIndex, ctrl)) return false;

        ctrl.data.isOnField = true;

        var anchor = formation.GetAnchor(team, slotIndex);
        ctrl.transform.position = anchor.position; //直接放到目标位置，后续可以加个动画
        return true;
    }
    public void PlaceAllExistingControllersIntoFormation()
    {
        if(formation==null) return;

        foreach(var c in controllers)
        {
            if (c == null || c.data == null) continue;
            if (c.data.isDead || c.isDead) continue;

            //if (c.data.isOnField) continue;
            //直接尝试占槽（不成功就算了，先占了再说，后续可以加个提示或者自动分配）又或者是contains判断
            TryPlaceIntoFormation(c);
        }
    } 
    private BaseController GetRandomEnemyTarget(BaseController attacker)
    {
        if (attacker == null) return null;

        var candidates = controllers
            .Where(c => c != null && c.data != null && !c.isDead && c.data.Team != attacker.data.Team)
            .ToList();
        if (candidates.Count == 0)
            return null;

        int index = UnityEngine.Random.Range(0, candidates.Count);
        return candidates[index];
    }
    /// <summary>
    /// 取得施法者敌对阵容当中，所有存活的目标单位
    /// 群体攻击会使用这个函数来获取所有敌方目标
    /// </summary>
    /// <param name="actor"></param>
    /// <returns></returns>
    private List<BaseController> GetAliveOpponentTargets(BaseController actor)
    {
        List<BaseController>targets=new List<BaseController>();

        if (actor == null || actor.data == null)
            return targets;
        foreach(BaseController unit in controllers)
        {
            if (unit == null || unit.data == null)
                continue;
            //跳过相同阵营的单位
            if (unit.data.Team == actor.data.Team)
                continue;
            //群体攻击只作用于当前场中存在的单位
            if (!unit.data.isOnField)
                continue;
            if (unit.isDead || unit.data.isDead || unit.data.Hp <= 0)
                continue;
            targets.Add(unit);
        }
        return targets;
    }

    private static bool IsGroupTarget(SkillTargetType type)
    {
        return type == SkillTargetType.AllyAll || type == SkillTargetType.EnemyAll;
    }

    private List<BaseController> GetGroupSkillTargets(BaseController actor, SkillData skill)
    {
        var targets = new List<BaseController>();
        if (actor == null || actor.data == null || skill == null || !IsGroupTarget(skill.targetType))
            return targets;

        bool allies = skill.targetType == SkillTargetType.AllyAll;
        foreach (BaseController unit in controllers)
        {
            if (unit == null || unit.data == null || unit.isDead || unit.data.isDead
                || unit.data.Hp <= 0 || !unit.data.isOnField)
                continue;
            if ((unit.data.Team == actor.data.Team) == allies && !targets.Contains(unit))
                targets.Add(unit);
        }
        return targets;
    }

    private void FocusSkillGroup(BaseController actor, SkillData skill)
    {
        bool playerGroup = skill.targetType == SkillTargetType.AllyAll
            ? actor.data.Team == Team.Player
            : actor.data.Team != Team.Player;
        if (playerGroup)
            cameraDirector?.FocusPlayerGroup();
        else
            cameraDirector?.FocusEnemyGroup();
    }

    private IEnumerator ConfirmSelectedSkill(BaseController actor)
    {
        SkillData skill = _selectedSkill;
        if (!CanConfirmAction() || !CanSelectSkill(actor, skill))
            yield break;

        if (IsGroupTarget(skill.targetType))
        {
            if (GetGroupSkillTargets(actor, skill).Count == 0)
                yield break;
            actionChosen = true;
            yield return StartCoroutine(PlayGroupSkillSequence(actor, skill));
            yield break;
        }

        BaseController target = skill.targetType == SkillTargetType.Self ? actor : _currentTarget;
        if (!targetSelector.IsValidTarget(actor, target, skill.targetType))
            yield break;
        ConfirmTargetSelection();
        yield return StartCoroutine(PlaySkillSequence(actor, target, skill, skill.targetType));
    }

    private void ClearBattleStatuses()
    {
        foreach (BaseController unit in controllers.ToArray())
        {
            if (unit == null) continue;
            unit.ClearDebuff();
            if (unit is EnemyController enemy) enemy.ClearBossCharge();
        }
    }
    private BaseController GetRandomAllyTarget(BaseController actor)
    {
        var list=controllers
            .Where(c=>c!=null&&c.data!=null&&!c.isDead&&c.data.Team==actor.data.Team)
            .ToList();

        if (list.Count == 0)
            return null;
        return list[UnityEngine.Random.Range(0, list.Count)];
    }
    private BaseController GetFirstAliveTargetByTeam(Team team)
    {
        return controllers.FirstOrDefault(c =>
        c != null &&
        c.data != null &&
        !c.isDead && 
        c.data.Team == team);
    }
  
   //战斗指令菜单相关
    private void HandleCommandSelected(CommandType cmd)
    {
        _currentCommand = cmd;
       
        switch (cmd)
        {
            case CommandType.Attack:
                Debug.Log("[Command] Attack selected");
                _currentTargetType = SkillTargetType.EnemySingle;
                targetSelector.AutoPickTargetIfNeeded(_currentActor);
                if(_currentActor!=null&&_currentTarget!=null)
                    cameraDirector?.FocusPlayerSideTargetPreviewShot(_currentActor, _currentTarget);

                NotifyInputState();
                commandPanel.Hide();
                break;
            case CommandType.Skill:
                Debug.Log("[Command] Skill selected");
                commandPanel.Hide();
                skillPanel.Show(_currentActor);
                Debug.Log($"[SkillCommand]{_currentActor.name}");
                //TODO：改成打开skill面板
                return;//等待玩家选择技能

            case CommandType.Item:
                Debug.Log("[Command] Item selected");
                commandPanel.Hide();
                //TODO 
                itemPanel.Show();
                break;

            case CommandType.Run:
                Debug.Log("[Command] Run selected");
                commandPanel.Hide();
                //TODO
                break;
        }
    }
    private void HandleSkillSelected(SkillData skill)
    {
        if (!CanSelectSkill(_currentActor, skill)) return;

        _selectedSkill = skill;
        skillPanel.Hide();

        _currentCommand = CommandType.Skill;
        _currentTargetType = skill.targetType;

        if (IsGroupTarget(skill.targetType))
        {
            SetCurrentTarget(null);
            SetPreviewTarget(null);
            FocusSkillGroup(_currentActor, skill);
            NotifyInputState();
            return;
        }

     
        if (skill.targetType == SkillTargetType.EnemySingle)
        {
            targetSelector.AutoPickTargetIfNeeded( _currentTarget);
            OnTargetChanged?.Invoke(_currentTarget);
            if(_currentActor!=null&&_currentTarget!=null)
                cameraDirector?.FocusPlayerSideTargetPreviewShot(_currentActor, _currentTarget);

            NotifyInputState();
            return;
        }        
        if (skill.targetType == SkillTargetType.AllySingle)
        {
            targetSelector.AutoPickAllyTargetIfNeeded(_currentActor);
            if (_currentTarget != null)
            {
                SetPreviewTarget(_currentTarget);
                OnTargetChanged?.Invoke(_currentTarget);
            }
            
            NotifyInputState();           
            return;
        }
        if (skill.targetType == SkillTargetType.AllyDeadSingle)
        {
            targetSelector.AutoPickDeadAllyTargetIfNeeded(_currentActor);
            if (_currentTarget != null)
            {
                SetPreviewTarget(_currentTarget);
                OnTargetChanged?.Invoke(_currentTarget);
            }
            NotifyInputState();
            return;
        }
        if (skill.targetType == SkillTargetType.Self)
        {
            targetSelector.AutoPickAllyTargetIfNeeded( _currentActor);
            if (_currentTarget != null)
            {
                 SetPreviewTarget(_currentTarget);
                OnTargetChanged?.Invoke(_currentTarget);
            }           
            NotifyInputState();
            return;
        }
        _currentCommand = CommandType.Skill;
        NotifyInputState();
    }
    
    private void HandleSkillCancel()
    {
        if(skillPanel==null||commandPanel==null) return;

       

        //只在skillpanel 打开的时候处理
        if (!skillPanel.IsOpen) return;
        //右键或者esc键
        if (!Input.GetMouseButtonDown(1) && !Input.GetKeyDown(KeyCode.Escape))
            return;

        CancelSkillSelection();
    }
    private void HandleItemCancel()
    {
        if (itemPanel == null || commandPanel == null) return;
        //只在itempanel 打开的时候处理
        if (!itemPanel.IsOpen) return;
        //右键或esc键
        if (!Input.GetMouseButtonDown(1) && !Input.GetKeyDown(KeyCode.Escape))
            return;
        CancelItemSelection();
    }
    public void HandleItemSelected(ItemData item)
    {
        if (item == null) return;
        if (!CanUseItem(item)) return;

        _selectedItem= item;
        _currentCommand = CommandType.Item;
        switch (item.itemtype)
        {
            case ItemType.Heal:
            case ItemType.RestoreMp:
                _currentTargetType = SkillTargetType.AllySingle;
                targetSelector.AutoPickAllyTargetIfNeeded(_currentActor);
                if (_currentTarget != null)
                {
                    SetPreviewTarget(_currentTarget);
                    OnTargetChanged?.Invoke(_currentTarget);
                }
                break;
            case ItemType.Revive:
                _currentTargetType = SkillTargetType.AllyDeadSingle;
                targetSelector.AutoPickDeadAllyTargetIfNeeded(_currentActor);
                if (_currentTarget != null)
                {
                    SetPreviewTarget(_currentTarget);
                    OnTargetChanged?.Invoke(_currentTarget);
                }
                break;
            case ItemType.Buff:
                Debug.Log("[Item] Buff item type is only a placeholder for now.");
                _selectedItem = null;
                _currentCommand = CommandType.None;
                itemPanel.Show();
                NotifyInputState();
                return;
            default:
                _selectedItem = null;
                _currentCommand = CommandType.None;
                NotifyInputState();
                return;
        }
        NotifyInputState();
    }
    private void HandleCancelInput()
    {
        if (!Input.GetMouseButtonDown(1) && !Input.GetKeyDown(KeyCode.Escape))
            return;
        //skill 目标选择中->回到skillpanel
        if (_currentCommand == CommandType.Skill && _selectedSkill != null)
        {
            //浏览镜头返回
            _previewTarget = null;
            if (_currentActor != null)
                ReturnToBattlePreviewCamera();

            _selectedSkill = null;
            _currentCommand = CommandType.None;
            NotifyInputState();

            skillPanel.Show(_currentActor);
            return;
        }
        //attack  目标选择中->返回commanPanel
        if (_currentCommand == CommandType.Attack)
        {
            //浏览镜头返回
            _previewTarget = null;
            if (_currentActor != null)
                ReturnToBattlePreviewCamera();

            _currentCommand = CommandType.None;
            NotifyInputState();

            TryShowCommandPanel();
            return;
        }
        if (_currentCommand == CommandType.Item)
        {
            //浏览镜头返回
            _previewTarget = null;
            if (_currentActor != null)
                ReturnToBattlePreviewCamera();

            _currentCommand = CommandType.None;
            NotifyInputState();

            itemPanel.Show();
            return;
        }
    }
    private void ReturnToBattlePreviewCamera()
    {
        if (_currentActor == null || _currentActor.data == null)
            return;
        BaseController previewTarget = _currentTarget;

        //如果当前目标为空，或当前目标是我方，改成一个敌人当作对峙目标
        if (previewTarget == null ||
            previewTarget.data == null ||
            previewTarget.data.Team == _currentActor.data.Team)
        {
            previewTarget = GetFirstAliveTargetByTeam(Team.Enemy);
        }
        if (previewTarget == null)
            return;
        cameraDirector?.FocusBattlePreviewShot(_currentActor, previewTarget);
    }
    private void HandleCharacterRevived(BaseController ctrl) 
    {
        if (ctrl == null || ctrl.data == null) return;
        if (ctrl.data.isDead || ctrl.data.Hp <= 0) return;

        ctrl.enabled = true;

        if (!controllers.Contains(ctrl))
        {
            // Older death flow removed dead players from controllers, so keep this fallback compatible.
            RegisterController(ctrl);
        }
        else if (!timeLineIcons.ContainsKey(ctrl))
        {
            RebuildTimelineIcon(ctrl);
        }

        _timelineDirty = true;//角色复活后需要刷新时间轴
        RequestReorder();
    }
    private void RebuildTimelineIcon(BaseController ctrl)
    {
        if (ctrl == null || timeLineIconPrefab == null || iconVisualRoot == null)
            return;
        if (timeLineIcons.ContainsKey(ctrl))
            return;

        GameObject iconObj = Instantiate(timeLineIconPrefab, iconVisualRoot);
        TimeLineIcon icon = iconObj.GetComponent<TimeLineIcon>();
        if (icon == null)
        {
            Destroy(iconObj);
            return;
        }

        icon.Bind(ctrl);
        timeLineIcons.Add(ctrl, icon);
        FindObjectOfType<TimeLineUI>()?.BuildCache();
    }
    public void ShowSkillName(string skillName)
    {
        ShowBattlePopup(skillName);
    }
    public void ShowBattleEventPopup(string message)
    {
        ShowBattlePopup(message);
    }
    private void ShowBattlePopup(string message)
    {
        if (skillNamePopUp != null)
            skillNamePopUp.Play(message);
    }
    private void TryShowGroupEncounterPopup()
    {
        int groupCount = Mathf.Max(
            FieldBattleContext.TriggeredSpawnIds.Count,
            FieldBattleContext.CurrentEncounterIds.Count);

        if (groupCount <= 1)
            return;

        ShowBattleEventPopup($"Group Encounter x{groupCount}");
    }
    private bool IsWaitingForLastEnemyDeath()
    {
        if (_dyingEnemies.Count == 0)
            return false;

        return !controllers.Any(c=>
        c!=null
        &&c.data!=null
        &&c.data.Team==Team.Enemy
        &&!c.isDead
        &&!c.data.isDead
        &&c.data.Hp>0);
    }
    private bool CanShowCommandPanel()
    {
        if (battleEnded || IsWaitingForLastEnemyDeath()||!isActing || actionChosen)
            return false;
        var actor= _currentActor;

        return actor != null
            && actor.data != null
            && actor.data.Team == Team.Player
            && !actor.isDead
            && actor.data.Hp > 0;
    }
    private void TryShowCommandPanel()
    {
        if(!CanShowCommandPanel())
            return;

        commandPanel?.Show();
    }
    public void CancelSkillSelection()
    {
        //浏览镜头返回
        _previewTarget = null;
        if (_currentActor != null)
            ReturnToBattlePreviewCamera();

        skillPanel.Hide();
       TryShowCommandPanel();

        _currentCommand = CommandType.None;
        NotifyInputState();
    }
    public void CancelItemSelection()
    {
        //浏览镜头返回
        _previewTarget = null;
        if (_currentActor != null)
            ReturnToBattlePreviewCamera();

        itemPanel.Hide();
        TryShowCommandPanel();

        _currentCommand = CommandType.None;
        NotifyInputState();
    }
    private void HandleRun(BaseController actor)
    {
        battleEnded = true;
        ClearBattleStatuses();

        _currentCommand = CommandType.None;
        _selectedSkill = null;
        _selectedItem = null;
        SetCurrentTarget(null);

        if (commandPanel != null)
            commandPanel.Hide();
        if (skillPanel != null)
            skillPanel.Hide();
        if(itemPanel!=null)
            itemPanel.Hide();

        NotifyInputState();

        //Escape 不发经验，不标记敌人已击败
        //但是回写当前玩家状态，例如Hp/Mp
        PartyRuntimeState.UpdateFromBattleController(controllers);


        ShowSkillName("Run");

        var snapshots = BuildPartySnapShots();
        var payload = new BattleResultPayload(BattleResult.Escape, snapshots);

        OnBattleEnded?.Invoke(payload);
    }
    //道具使用相关
    public List<ItemData> GetAvailableItems()
    {
        List<ItemData> result = new List<ItemData>();
/*
        for (int i = 0; i < startingItems.Count; i++)
        {
            var item = startingItems[i];
            if (item == null) continue;
            if (result.Contains(item)) continue;

            result.Add(item);
        }
        return result;*/
        return InventoryRuntimeState.GetAvailableItems();
    }
    private void InitItemInventory()
    {
       /* _itemCounts.Clear();

        int count = Mathf.Min(startingItems.Count, startItemCounts.Count);
        for(int i=0;i<count; i++)
        {
            var item= startingItems[i];
            int itemCount = startItemCounts[i];

            if (item == null) continue;

            _itemCounts[item] = Mathf.Max(0, itemCount);
        }*/
       
    }
    //读取道具数量
    public int GetItemCount(ItemData item)
    {
       /* if (item == null) return 0;
        return _itemCounts.TryGetValue(item, out int count) ? count : 0;*/
       return InventoryRuntimeState.GetItemCount(item);
    }
    //是否可以使用
    public bool CanUseItem(ItemData item)
    {
        /*return GetItemCount(item) > 0;*/
        return IsBattleUsableItem(item) && InventoryRuntimeState.CanUseItem(item) &&
            (item.itemtype != ItemType.Revive || HasDeadAllyTarget(_currentActor));
    }
    public bool CanSelectSkill(BaseController actor, SkillData skill)
    {
        if (actor == null || actor.data == null || skill == null)
            return false;
        if (actor.data.Mp < skill.mpCost)
            return false;
        if (actor.isDead || actor.data.isDead || actor.data.Hp <= 0)
            return false;
        if (skill.skillType == SkillType.ApplyDebuff && !skill.HasValidDebuff)
            return false;
        if (IsGroupTarget(skill.targetType))
            return GetGroupSkillTargets(actor, skill).Count > 0;

        return skill.targetType != SkillTargetType.AllyDeadSingle || HasDeadAllyTarget(actor);
    }
    private bool HasDeadAllyTarget(BaseController actor)
    {
        if (actor == null || actor.data == null || formation == null)
            return false;

        return formation.GetDeadPlayersInSlotOrder().Any(target =>
            target.data.Team == actor.data.Team);
    }
    private bool IsBattleUsableItem(ItemData item)
    {
        if (item == null)
            return false;

        return item.itemtype == ItemType.Heal ||
            item.itemtype == ItemType.RestoreMp ||
            item.itemtype == ItemType.Revive;
    }
    //使用消耗道具
    private bool ConsumeItem(ItemData item)
    {
 
        bool consumed = InventoryRuntimeState.ConsumeItem(item);

        if (consumed)
        {
            int newCount = InventoryRuntimeState.GetItemCount(item);
            OnItemCountChanged?.Invoke(item, newCount);
        }
       return consumed;
    }
}








