using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class FieldSpawnPointEntry
{
    [SerializeField] private string spawnId;
    [SerializeField] private string encounterId;
    [SerializeField] private GameObject fieldPrefab;
    [SerializeField] private Vector3 position;
    [SerializeField] private Vector3 rotationEuler;
    [SerializeField] private float wanderRadius = 3f;
    [SerializeField] private bool isStationary;
    [SerializeField] private string enemyId;
    [SerializeField] private EnemySpawnRespawnType respawnType = EnemySpawnRespawnType.Permanent;
    [SerializeField] private float respawnSeconds = 60f;

    public string SpawnId => spawnId;
    public string EncounterId => encounterId;
    public GameObject FieldPrefab => fieldPrefab;
    public Vector3 Position => position;
    public Quaternion Rotation => Quaternion.Euler(rotationEuler);
    public float WanderRadius => wanderRadius;
    public bool IsStationary => isStationary;
    public string EnemyId => enemyId;
    public EnemySpawnRespawnType RespawnType => respawnType;
    public float RespawnSeconds => respawnSeconds;
}

[System.Serializable]
public class FieldObjectEntry
{
    [SerializeField] private string objectId;
    [SerializeField] private GameObject prefab;
    [SerializeField] private ChestRewardData chestRewardData;
    [SerializeField] private Vector3 position;
    [SerializeField] private Vector3 rotationEuler;
    [SerializeField] private Vector3 scale = Vector3.one;
    

    public string ObjectId => objectId;
    public GameObject Prefab => prefab;
    public ChestRewardData ChestRewardData => chestRewardData;
    public Vector3 Position => position;
    public Quaternion Rotation => Quaternion.Euler(rotationEuler);
    public Vector3 Scale => scale;
}

[System.Serializable]
public class FieldRecruitPointEntry
{
    [SerializeField] private string recruitId;
    [SerializeField] private string characterId;
    [SerializeField] private GameObject pointPrefab;
    [SerializeField] private GameObject visualPrefab;
    [SerializeField] private Vector3 position;
    [SerializeField] private Vector3 rotationEuler;
    [SerializeField] private Vector3 scale = Vector3.one;
    [SerializeField] private string interactPrompt = "Recruit";
    [SerializeField] private DialogueData preRecruitDialogue;
    [SerializeField] private bool disableAfterRecruit = true;

    public string RecruitId => recruitId;
    public string CharacterId => characterId;
    public GameObject PointPrefab => pointPrefab;
    public GameObject VisualPrefab => visualPrefab;
    public Vector3 Position => position;
    public Quaternion Rotation => Quaternion.Euler(rotationEuler);
    public Vector3 Scale => scale;
    public string InteractPrompt => interactPrompt;
    public DialogueData PreRecruitDialogue => preRecruitDialogue;
    public bool DisableAfterRecruit => disableAfterRecruit;
}

[CreateAssetMenu(fileName = "FieldData_", menuName = "Game Data/Field Data")]
public class FieldData : ScriptableObject
{
    [SerializeField] private string fieldId;
    [SerializeField, Min(0)] private int battleBackdropId; // 0 keeps the battle scene's default backdrop.
    [SerializeField] private List<FieldSpawnPointEntry> spawnPoints = new List<FieldSpawnPointEntry>();
    [SerializeField] private List<FieldObjectEntry> fieldObjects = new List<FieldObjectEntry>();
    [SerializeField] private List<FieldRecruitPointEntry> recruitPoints = new List<FieldRecruitPointEntry>();

    public string FieldId => fieldId;
    public int BattleBackdropId => battleBackdropId;
    public IReadOnlyList<FieldSpawnPointEntry> SpawnPoints => spawnPoints;
    public IReadOnlyList<FieldObjectEntry> FieldObjects => fieldObjects;
    public IReadOnlyList<FieldRecruitPointEntry> RecruitPoints => recruitPoints;
}
