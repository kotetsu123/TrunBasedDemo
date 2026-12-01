using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SpawnRequest
{
    public Team team;
    public GameObject prefabs;
    public Character characterData;//Serializable 数据
}


public class BattleSpawner : MonoBehaviour
{
    [Serializable]
    private sealed class CharacterPrefabOverride
    {
        public string characterId = string.Empty;
        public GameObject prefab = null;
    }

    [SerializeField] private BattleFormation formation;
    [SerializeField] private BattleManager battle;
    [SerializeField] private List<SpawnRequest> initialEnemies = new();
    [SerializeField] private List<SpawnRequest> initialPlayers = new();
    [SerializeField] private List<CharacterPrefabOverride> playerPrefabOverrides = new();
    [SerializeField] private bool spawnOnStart = true;
    [SerializeField] private Canvas worldUICanvas;


    [SerializeField] private EncounterDataBase encounterDatabase;
    [SerializeField] private EnemyCharacterDataBase enemyCharacterDatabase;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private List<CharacterPrefabOverride> enemyPrefabOverrides = new();
    [SerializeField] private bool allowLegacyEnemyCharactersFallback = true;

    private bool _spawnInitialDone = false;

    private readonly System.Collections.Generic.Queue<SpawnRequest> _enemyReserve = new();

    public EncounterData CurrentEncounterData { get; private set; }
    public IReadOnlyList<EncounterData> CurrentEncounterDatas => currentEncounterDatas;

    private readonly List<EncounterData> currentEncounterDatas = new List<EncounterData>();

    public BattleIntroCameraType GetIntroCameraType()
    {
        foreach (EncounterData encounterData in currentEncounterDatas)
        {
            if (encounterData == null)
                continue;

            if (encounterData.IntroCameraType == BattleIntroCameraType.Boss)
            {
                Debug.Log($"[BattleIntro] Resolved introType=Boss, source={encounterData.name}, encounterId={encounterData.EncounterId}, encounterCount={currentEncounterDatas.Count}");
                return BattleIntroCameraType.Boss;
            }
        }

        if (CurrentEncounterData != null)
        {
            Debug.Log($"[BattleIntro] Resolved introType={CurrentEncounterData.IntroCameraType}, source={CurrentEncounterData.name}, encounterId={CurrentEncounterData.EncounterId}, encounterCount={currentEncounterDatas.Count}");
            return CurrentEncounterData.IntroCameraType;
        }

        Debug.LogWarning("[BattleIntro] No current EncounterData. Use Normal intro fallback.");
        return BattleIntroCameraType.Normal;
    }

    private void Awake()
    {
        Debug.Log($"[BattleSpawner] Awake instanceID={GetInstanceID()} active={gameObject.activeInHierarchy}");
        //槽位释放后补位：死一个补一个
        formation.OnSlotChanged += HandleSlotChanged;
    }
    private void Start()
    {
        if (spawnOnStart)
        {
            SpawnInitial();
        }
    }
    private void OnDestroy()
    {
        formation.OnSlotChanged -= HandleSlotChanged;
    }
    private void HandleSlotChanged(Team team, int slotIndex2, BaseController prev, BaseController cur) {
        //只有Enemy slot 变空时补位
        if (team == Team.Enemy && prev != null && cur == null)
        {
            TryFillOneEnemy();
        }
    }
    private void EnqueueOrSpawn(SpawnRequest req)
    {
        //Debug.Log($"[Reserve ENQ] spawnerId={GetInstanceID()} {req.characterData.Name} queue={_enemyReserve.Count + 1}");
        if (req.team != Team.Enemy && req.team != Team.Player) return;

        var slotIndex = formation.FindFirstEmpty(req.team);
        if (slotIndex < 0)//他小于0 其实是跟formation.FindFirstEmpty 的返回约定有关 因为在没有空位的情况下返回值是-1
        {
            if (req.team == Team.Enemy)
            {
                Debug.Log($"[Reserve ENQ] {req.characterData.Name} (no slot) queue={_enemyReserve.Count + 1}");
                _enemyReserve.Enqueue(req);
            }
            else
            {
                Debug.LogWarning($"[Player Spawn] No slot for {req.characterData.Name}");
            }
            return;
        }
         bool ok = SpawnInToSlot(req, slotIndex);
        if (!ok && req.team == Team.Enemy)
        {
            Debug.Log($"[Reserve ENQ] {req.characterData.Name} (spawn failed) queue={_enemyReserve.Count + 1}");
            _enemyReserve.Enqueue(req);
        } 
    }
    public void TryFillOneEnemy()
    {
        if (_enemyReserve.Count == 0) return;

        int empty = formation.FindFirstEmpty(Team.Enemy);
        if (empty < 0) return;

        var req=_enemyReserve.Dequeue();
        SpawnInToSlot(req, empty);
    }
    private bool SpawnInToSlot(SpawnRequest req, int slotIndex)
    {
        var go = Instantiate(req.prefabs);
        var ctrl = go.GetComponent<BaseController>();
        ctrl.Init(req.characterData);

        //先注入ui依赖（只对需要worldui的控制器做）
        if(go.TryGetComponent<EnemyController>(out var enemyCtrl))
        {
            enemyCtrl.InjectWorldUICanvas(worldUICanvas);
        }
        //占位
        bool ok = formation.TryOccupy(req.team, slotIndex, ctrl);
        if (!ok)
        {
            Destroy(go);
            //下面是敌人逻辑，为了改成通用逻辑进行注释，并且固定在EnqueueOrSpawn方法当中
            /*//槽位被抢了；极端情况，敌人回队列 
            if (req.team == Team.Enemy) _enemyReserve.Enqueue(req);
            return;*/
            return false;
        }
        //站位
        var anchor = formation.GetAnchor(req.team, slotIndex);
        ctrl.transform.position = anchor.position;
        //站位完成后进行初始化血条
        if (enemyCtrl != null)
        {
            enemyCtrl.EnsureHpBarInitialized();
        }
 
        //注册进战斗/时间轴
        battle.RegisterController(ctrl);

        return true;
    }
    public void SpawnInitial()
    {
        if (_spawnInitialDone) return;
        _spawnInitialDone = true;

        _enemyReserve.Clear();
        CurrentEncounterData = null;
        currentEncounterDatas.Clear();

        Debug.Log($"[SpawnInitial] called frame={Time.frameCount} queue={_enemyReserve.Count}");
        //Player: 按顺序塞（0-3）//原先的测试配置
        SpawnPlayers();
       
        /* //Enemy:
         foreach(var req in initialEnemies)
         {
             EnqueueOrSpawn(req);
         }*/
        //Enemy:优先使用EncounterData
        if (!TrySpawnEnemiesFromEncounter())
        {
            foreach(var req in initialEnemies)
            {
                if (req == null)
                    continue;
                SpawnRequest copiedRq = new SpawnRequest
                {
                    team = req.team,
                    prefabs = ResolveCharacterPrefab(req.characterData, req.prefabs, enemyPrefabOverrides),
                    characterData = req.characterData!= null ? req.characterData.Copy() : null
                };
                EnqueueOrSpawn(copiedRq);
            }
        }
    }
    private void SpawnPlayers()
    {
        List<Character> initialPartyChracters = new List<Character>();

        foreach (var req in initialPlayers)
        {
            if (req == null || req.characterData == null)
                continue;
            initialPartyChracters.Add(req.characterData);
        }
       // PartyRuntimeState.InitializeIfEmpty(initialPartyChracters);

        int count = Mathf.Min(
     Mathf.Min(PartyRuntimeState.PartyMembers.Count, initialPlayers.Count),
     4);

        for (int i = 0; i < count; i++)
        {
            Character sourceCharacter = PartyRuntimeState.PartyMembers[i];

            Debug.Log(
    $"[SpawnPlayers] name={sourceCharacter.Name}, hp={sourceCharacter.Hp}/{sourceCharacter.MaxHp}, portrait={(sourceCharacter.Portrait == null ? "NULL" : sourceCharacter.Portrait.name)}"
);

            if (sourceCharacter == null)
                continue;

            Character battleCharacter = sourceCharacter.Copy();

            SpawnRequest req = new SpawnRequest
            {
                team = Team.Player,
                prefabs = ResolvePlayerPrefab(sourceCharacter, initialPlayers[i].prefabs),
                characterData = battleCharacter
            };

            SpawnInToSlot(req, i);
        }

    }
    public GameObject ResolvePlayerPrefab(Character character, GameObject fallback)
    {
        return ResolveCharacterPrefab(character, fallback, playerPrefabOverrides);
    }

    private static GameObject ResolveCharacterPrefab(Character character, GameObject fallback,
        List<CharacterPrefabOverride> overrides)
    {
        if (character == null || string.IsNullOrEmpty(character.characterId)) return fallback;
        foreach (var entry in overrides)
        {
            if (entry != null && entry.prefab != null
                && string.Equals(entry.characterId, character.characterId, StringComparison.OrdinalIgnoreCase))
                return entry.prefab;
        }
        return fallback;
    }
    /* public void SpawnPlayerInitial(List<SpawnRequest> playerTeam)
     {
         for(int i = 0; i < playerTeam.Count; i++)
         {
             SpawnInToSlot(playerTeam[i], i);
         }
     }*/
    private bool TrySpawnEnemiesFromEncounter()
    {
        Debug.Log($"[BattleSpawner] TrySpawnEnemiesFromEncounter encounterId={FieldBattleContext.CurrentEncounterId}, encounterCount={FieldBattleContext.CurrentEncounterIds.Count}");
        if (encounterDatabase == null)
        {
            Debug.LogWarning($"[BattleSpawner] EncounterDataBase is null.use InitialEnemies fallback");
            return false;
        }

        List<string> encounterIds = new List<string>();
        if (FieldBattleContext.CurrentEncounterIds != null && FieldBattleContext.CurrentEncounterIds.Count > 0)
        {
            foreach (string encounterId in FieldBattleContext.CurrentEncounterIds)
            {
                if (string.IsNullOrWhiteSpace(encounterId))
                    continue;

                encounterIds.Add(encounterId);
            }
        }

        if (encounterIds.Count == 0 && !string.IsNullOrWhiteSpace(FieldBattleContext.CurrentEncounterId))
            encounterIds.Add(FieldBattleContext.CurrentEncounterId);

        if (encounterIds.Count == 0)
        {
            Debug.Log("[BattleSpawner no CurrentEncoutnerId. use InitialEnemies fallback]");
            return false;
        }

        if (enemyPrefab == null)
        {
            Debug.LogWarning("[BattleSpawner] enemyPrefab is null. Use initialEnemies fallback.");
            return false;
        }

        int spawnedEnemyCount = 0;

        foreach (string encounterId in encounterIds)
        {
            EncounterData encounterData = encounterDatabase.FindeById(encounterId);

            if (encounterData == null)
            {
                Debug.LogWarning($"[BattleSpawner] EncounterData not found: {encounterId}. Skip this encounter.");
                continue;
            }

            if (!encounterData.ValidateConfig())
            {
                Debug.LogWarning($"[BattleSpawner] EncounterData is invalid: {encounterId}. Skip this encounter.");
                continue;
            }

            if (CurrentEncounterData == null)
                CurrentEncounterData = encounterData;

            currentEncounterDatas.Add(encounterData);

            int spawnedCountForEncounter = 0;

            if (encounterData.HasEnemyEntries)
            {
                Debug.Log($"[BattleSpawner] Use enemyEntries table. encounterId={encounterId}, entryCount={encounterData.EnemyEntries.Count}");
                spawnedCountForEncounter = SpawnEnemyEntries(encounterData);
            }

            if (spawnedCountForEncounter <= 0 && allowLegacyEnemyCharactersFallback)
            {
                Debug.LogWarning($"[BattleSpawner] Enemy entries produced 0 enemies. Use legacy enemy characters fallback. encounterId={encounterId}");
                spawnedCountForEncounter = SpawnLegacyEnemyCharacters(encounterData);
            }
            else if (spawnedCountForEncounter <= 0)
            {
                Debug.LogWarning($"[BattleSpawner] Enemy entries produced 0 enemies and legacy fallback is disabled. encounterId={encounterId}");
            }

            spawnedEnemyCount += spawnedCountForEncounter;
        }

        if (spawnedEnemyCount <= 0)
        {
            CurrentEncounterData = null;
            currentEncounterDatas.Clear();
            Debug.LogWarning("[BattleSpawner] EncounterData list has no spawnable enemies. Use initialEnemies fallback.");
            return false;
        }

        Debug.Log($"[BattleSpawner] Spawned encounter enemies: encounterCount={currentEncounterDatas.Count}, enemyCount={spawnedEnemyCount}");

        return true;
    }
    private int SpawnEnemyEntries(EncounterData encounterData)
    {
        if (encounterData == null || encounterData.EnemyEntries == null)
            return 0;

        if (enemyCharacterDatabase == null)
        {
            Debug.LogWarning($"[BattleSpawner] EnemyCharacterDataBase is null. encounterId={encounterData.EncounterId}");
            return 0;
        }

        int spawnedEnemyCount = 0;

        foreach (EncounterEnemyEntry enemyEntry in encounterData.EnemyEntries)
        {
            if (enemyEntry == null || !enemyEntry.IsValid)
                continue;

            Character enemyTemplate = enemyCharacterDatabase.FindByEnemyId(enemyEntry.EnemyId);
            if (enemyTemplate == null)
                continue;

            Debug.Log($"[BattleSpawner] Enemy entry resolved. encounterId={encounterData.EncounterId}, enemyId={enemyEntry.EnemyId}, enemyName={enemyTemplate.Name}, count={enemyEntry.Count}");

            for (int i = 0; i < enemyEntry.Count; i++)
            {
                SpawnEnemyCharacter(enemyTemplate);
                spawnedEnemyCount++;
            }
        }

        return spawnedEnemyCount;
    }

    private int SpawnLegacyEnemyCharacters(EncounterData encounterData)
    {
        if (encounterData == null || encounterData.LegacyEnemyCharacters == null)
            return 0;

        int spawnedEnemyCount = 0;

        foreach (var enemyCharacter in encounterData.LegacyEnemyCharacters)
        {
            if (enemyCharacter == null)
                continue;

            Debug.Log($"[BattleSpawner] Legacy enemy resolved. encounterId={encounterData.EncounterId}, enemyName={enemyCharacter.Name}");
            SpawnEnemyCharacter(enemyCharacter);
            spawnedEnemyCount++;
        }

        return spawnedEnemyCount;
    }

    private void SpawnEnemyCharacter(Character enemyCharacter)
    {
        Character battleEnemy = enemyCharacter.Copy();
        battleEnemy.Team = Team.Enemy;
        battleEnemy.isPlayer = false;
        battleEnemy.isOnField = true;

        SpawnRequest req = new SpawnRequest()
        {
            team = Team.Enemy,
            prefabs = ResolveCharacterPrefab(battleEnemy, enemyPrefab, enemyPrefabOverrides),
            characterData = battleEnemy
        };

        EnqueueOrSpawn(req);
    }
}




