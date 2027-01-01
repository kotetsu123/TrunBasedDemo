using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BattleCameraDirector : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField] private BattleManager battle;

    [Header("Global Shots")]
    [SerializeField] private Transform defaultBattleShot;
    [SerializeField] private Transform playerGroupShot;
    [SerializeField] private Transform enemyGroupShot;
    [SerializeField] private Transform enemyLineCenter;

    [Header("Move Settings")]
    [SerializeField]private float moveDuration = 0.35f;
    [SerializeField]private AnimationCurve moveCurve=AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField]private float normalStartSequenceDelay = 0.35f;
    [SerializeField]private float startSequenceFirstDelay = 1.5f;
    [SerializeField]private float startSequenceSecondDelay = 1.0f;

    //特殊镜头点
    [SerializeField] private Transform interactionShotPoint;

    private BaseController _laseActor;
    private BaseController _lastTarget;

    private Coroutine _cameraMoveRoutine;
    private BaseController _previewActor;
    private float _previewYaw;
    private bool _isLocked;
    private Vector3 _meleeTravelPosition;
    private Quaternion _meleeTravelRotation;
    private bool _hasMeleeTravelShot;
    private BattleMeleeFeedback _advancingMelee;
    private Vector3 _travelAim;
    private Vector3 _contactAim;

    public bool IsLocked => _isLocked;
    public bool IsMoving => _cameraMoveRoutine != null;
    public bool IsPreviewPan { get; private set; }

    private void OnEnable()
    {
        if(battle!=null)
            battle.OnCurrentActorChanged += HandleCurrentActorChanged;
        else
        {
            Debug.LogWarning("[Camera] battleManager is null in OnEnable");
        }
    }
    private void OnDisable()
    {
        if(battle!=null)
            battle.OnCurrentActorChanged -= HandleCurrentActorChanged;
    }
    private void Start()
    {
        //SnapToShot(defaultBattleShot);
    }
    public void LockCamera()
    {
        _isLocked = true;
    }
    public void UnlockCamera()
    {
        _isLocked = false;
    }
    private void HandleCurrentActorChanged(BaseController actor)
    {
        Debug.Log($"[Camera] HandleCurrentActorChanged -> {actor?.data?.Name}");
        if (_isLocked)
            return;

        if (actor == null || actor.data == null) return;
        if (actor.data.Team == Team.Player)
        {
            FocusBattlePreviewShot(_laseActor, _lastTarget);           
        }
    }
    public void FocusActorTurnShot(BaseController actor)
    {
       if(actor==null) return;

        var anchor = actor.GetComponent<BattleCameraAnchor>();
        if(anchor!=null&&anchor.TrunCameraPoint!=null)
        {
            MoveToShot(anchor.TrunCameraPoint);
        }
    }
    public IEnumerator PlayBattleStartSequence(BaseController player,BaseController target, BattleIntroCameraType introCameraType, BaseController normalFocusActor = null, BaseController normalFocusTarget = null)
    {
        if (introCameraType == BattleIntroCameraType.Boss)
        {
            Debug.Log($"[BattleIntro] Play Boss intro. player={player?.data?.Name}, target={target?.data?.Name}");
            yield return StartCoroutine(PlayBossBattleStartSequence(player, target));

            // The first command panel can open before the intro finishes.
            if (battle == null || battle.CurrentActor == null)
                FocusBattlePreviewShot(normalFocusActor, normalFocusTarget);
            else if (battle.CurrentActor.data.Team == Team.Player && !battle.HasConfirmedAction
                     && battle.CurrentCommand == CommandType.None)
                FocusBattlePreviewShot(battle.CurrentActor, battle.CurrentTarget ?? target);
            yield break;
        }

        Debug.Log($"[BattleIntro] Play Normal intro. actor={normalFocusActor?.data?.Name}, target={normalFocusTarget?.data?.Name}");
        yield return StartCoroutine(PlayNormalBattleStartSequence(normalFocusActor, normalFocusTarget));
    }

    private IEnumerator PlayNormalBattleStartSequence(BaseController normalFocusActor, BaseController normalFocusTarget)
    {
        LockCamera();

        if (normalFocusActor != null && normalFocusTarget != null && targetCamera != null && interactionShotPoint != null)
        {
            FramePlayerPreview(normalFocusActor, normalFocusTarget);
        }
        else
        {
            Debug.LogWarning($"[BattleIntro] Normal intro missing actor or target. fallback=DefaultShot, actor={normalFocusActor?.data?.Name}, target={normalFocusTarget?.data?.Name}");
            FocusDefault();
        }

        yield return new WaitForSeconds(normalStartSequenceDelay);
        UnlockCamera();
    }
    private IEnumerator PlayBossBattleStartSequence(BaseController player,BaseController target)
    {
         LockCamera();

        FocusEnemyGroup();
        yield return new WaitForSeconds(startSequenceFirstDelay);
        
        FocusInteractionShot(player, target, 2.0f);
        yield return new WaitForSeconds(startSequenceSecondDelay);
         
       UnlockCamera();
    }
    public  void FocusTargetHitShot(BaseController target)
    {
        if (target == null) return;
        
        var anchor=target.GetComponent<BattleCameraAnchor>();
        if(anchor!=null&&anchor.HitCameraPoint!=null)
        {
            MoveToShot(anchor.HitCameraPoint);
        }
    }
    //双方镜头//在这个版本当中，会存在，如果是玩家攻击敌人，则镜头偏向玩家；如果是敌人攻击玩家，则镜头偏向敌人
    //所以需要需要规定一个 规则： 镜头偏向玩家
    //所以我们需要在外面封装一个新的方法，因此此方法为其底层函数
    public void FocusInteractionShot(BaseController attacker,BaseController target,float?durationOverride=null)
    {
        if(attacker==null||target==null||targetCamera==null) return;
        
        Vector3 attackerPos=attacker.transform.position;
        Vector3 targetPos=target.transform.position;

     
        //攻击方向
        Vector3 dir = (targetPos - attackerPos).normalized;
        //偏方向
        Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
        //相机离actor 身后多远
        float backDistance = 3.0f;
        //相机离actor 侧面多远
        float sideOffset = 1.0f;
        //相机离actor 多高
        float height = 1.0f;
        
        //计算摄像机位置
        Vector3 camPos=
            attackerPos
            -dir* backDistance 
            -side * sideOffset
            + Vector3.up * height;
        

        Vector3 lookAt = targetPos;//
     
        interactionShotPoint.transform.position= camPos;
        interactionShotPoint.transform.rotation= Quaternion.LookRotation(lookAt - camPos);

        MoveToShot(interactionShotPoint.transform,durationOverride);      
    }
    //双方镜头，封装规则：镜头偏向玩家
    public void FocusPlayerSideInteractionShot(BaseController actor, BaseController target,float?durationOverride=null)
    {
        if (actor == null || target == null)
            return;
        if (actor.data == null || target.data == null)
            return;
        //规则：
        //只要玩家在这组交互里，镜头就偏向玩家
        if (actor.data.Team == Team.Player)
        {
            //玩家出手：正常顺序
            FocusPlayerSideTargetPreviewShot(actor, target, durationOverride);
            return;
        }
        if (target.data.Team == Team.Player)
        {
            //敌人出手，镜头偏向玩家，所以颠倒顺序
            FocusPlayerSideTargetPreviewShot(target, actor, durationOverride);
             return;
        }
        //都不是玩家，则默认规则
        FocusInteractionShot(actor, target,durationOverride);
    }
    public void FocusPlayerSideTargetPreviewShot(BaseController actor,BaseController target, float? durationOverride = null)
    {
        if (actor == null || target == null || targetCamera == null || interactionShotPoint == null)
            return;
        if(actor.data==null||target.data==null) 
            return;

        // Skills lock automatic camera changes, but use the same framing as selection.
        if (actor.data.Team == Team.Player && target.data.Team == Team.Enemy)
        {
            FramePlayerPreview(actor, target, durationOverride);
            return;
        }

        BaseController previewActor = actor;
        BaseController previewTarget = target;

        //规则：统一偏向玩家
        if(actor.data.Team==Team.Enemy&&target.data.Team==Team.Player)
        {
            previewActor = target;
            previewTarget = actor;
        }
        Vector3 actorPos= previewActor.transform.position;
        Vector3 targetPos= previewTarget.transform.position;

        //攻击方向
        Vector3 dir=(targetPos-actorPos).normalized;
        //偏方向
        Vector3 side=Vector3.Cross(Vector3.up,dir).normalized;

        //浏览参数
        float backDistance=3.0f;
        float sideOffset=2.5f;
        float height=2f;

        Vector3 camPos=
            actorPos
            -dir* backDistance
            +side*sideOffset
            + Vector3.up*height;

        Vector3 lookAt=targetPos;
        interactionShotPoint.position= camPos;
        interactionShotPoint.rotation= Quaternion.LookRotation(lookAt-camPos);

        MoveToShot(interactionShotPoint, durationOverride);

    }
    private void FramePlayerPreview(BaseController actor, BaseController target, float? durationOverride = null)
    {
        // The middle formation slot stays in place even after its occupant dies.
        Vector3 origin = actor.transform.position;
        Vector3 direction = enemyLineCenter != null
            ? Vector3.ProjectOnPlane(enemyLineCenter.position - origin, Vector3.up) : Vector3.forward;
        if (direction == Vector3.zero) direction = Vector3.forward;
        Quaternion facing = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, -10f, 0f);
        float tanY = Mathf.Tan(targetCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float tanX = tanY * targetCamera.aspect;
        // The spawner can move the actor into its slot before physics updates Collider.bounds.
        Bounds body = actor.TryGetComponent(out BoxCollider hitbox) && hitbox.enabled
            ? new Bounds(actor.transform.TransformPoint(hitbox.center), Vector3.Scale(hitbox.size, actor.transform.lossyScale))
            : new Bounds(origin + Vector3.up * 0.5f, Vector3.up * 2f);
        // Shorter characters need a closer shoulder view to clear the adjacent party slot.
        float heightFactor = Mathf.InverseLerp(1.85f, 2.04f, body.size.y);
        float depth = body.size.y * Mathf.Lerp(0.27f, 0.37f, heightFactor) / tanY;
        Vector3 chest = body.center + Vector3.up * (body.size.y * Mathf.Lerp(0.31f, 0.235f, heightFactor));
        Vector3 offset = new Vector3(0.74f * depth * tanX, 0f, -depth);

        // Keep the current framing until a target reaches the actor or the command panel.
        bool sameActor = _previewActor == actor;
        Vector3 local = Quaternion.Inverse(facing) * (target.transform.position - chest) - offset;
        float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
        float left = Mathf.Atan(-0.44f * tanX) * Mathf.Rad2Deg;
        float right = Mathf.Atan(0.74f * tanX) * Mathf.Rad2Deg;
        float yaw = Mathf.Clamp(sameActor ? _previewYaw : 0f, angle - right, angle - left);
        yaw = Mathf.Clamp(yaw, -8f, 8f);
        if (sameActor && Mathf.Abs(_previewYaw - yaw) < 0.05f) return;

        bool pan = sameActor && (!IsMoving || IsPreviewPan);
        facing *= Quaternion.Euler(0f, yaw, 0f);
        interactionShotPoint.SetPositionAndRotation(chest + facing * offset, facing * Quaternion.Euler(3f, 0f, 0f));
        MoveToShot(interactionShotPoint, pan ? 0.18f : durationOverride);
        _previewActor = actor;
        _previewYaw = yaw;
        IsPreviewPan = pan;
    }

    public void FocusBattlePreviewShot(BaseController actor,BaseController target)
    {
        if (actor == null || target == null) return;

            
        FocusPlayerSideTargetPreviewShot(actor, target);
    }
    public void FocusBounceAttackShot(BaseController actor, BaseController target, float duration)
    {
        if (actor == null || target == null || targetCamera == null || interactionShotPoint == null) return;

        // Frame the jump from the party's flank, keeping the impact clear of the player's back.
        float framing = Mathf.Max(1f, 1.65f / targetCamera.aspect);
        Vector3 position = target.transform.position + new Vector3(4.4f, 2.25f, -2.75f) * framing;
        Vector3 incoming = (actor.transform.position - position).normalized;
        Vector3 receiver = (target.transform.position - position).normalized;
        Vector3 aim = Vector3.Lerp(receiver, incoming, 0.46f) + Vector3.up * 0.05f;
        interactionShotPoint.SetPositionAndRotation(position, Quaternion.LookRotation(aim));
        MoveToShot(interactionShotPoint, duration);
    }

    public void FocusMeleeAttackShot(BaseController actor, BaseController target, float? duration = null,
        Vector3? approachPosition = null)
    {
        if (actor == null || target == null || targetCamera == null || interactionShotPoint == null) return;
        _advancingMelee = actor.TryGetComponent<BattleMeleeFeedback>(out var melee) && melee.AdvancesOnSwing ? melee : null;
        _hasMeleeTravelShot = true;
        if (_advancingMelee != null) return;
        var actorCollider = actor.GetComponent<Collider>();
        var targetCollider = target.GetComponent<Collider>();
        Bounds bounds = actorCollider != null ? actorCollider.bounds : new Bounds(actor.transform.position, Vector3.one * 2f);
        if (approachPosition.HasValue)
        {
            var arrival = bounds;
            arrival.center += approachPosition.Value - actor.transform.position;
            bounds.Encapsulate(arrival);
        }
        bounds.Encapsulate(targetCollider != null ? targetCollider.bounds : new Bounds(target.transform.position, Vector3.one * 2f));
        bounds.Expand(0.6f);
        Vector3 direction = target.transform.position - actor.transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) direction = actor.transform.forward;
        direction.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, direction);
        Quaternion rotation = Quaternion.LookRotation(direction * 0.35f - side + Vector3.down * 0.3f);
        MoveToMeleeBounds(bounds, rotation, duration);
        _meleeTravelPosition = interactionShotPoint.position;
        _meleeTravelRotation = rotation;
    }
    public void FocusMeleeContactShot(BaseController actor, BaseController target)
    {
        if (!_hasMeleeTravelShot || actor == null || target == null || targetCamera == null || interactionShotPoint == null) return;
        if (_advancingMelee != null)
        {
            _meleeTravelPosition = targetCamera.transform.position;
            _meleeTravelRotation = targetCamera.transform.rotation;
            _travelAim = _meleeTravelPosition + targetCamera.transform.forward * Vector3.Distance(_meleeTravelPosition, target.transform.position);
            FrameAdvancingStrike(actor, target);
            return;
        }
        var renderers = actor.GetComponentsInChildren<SkinnedMeshRenderer>();
        Bounds bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(actor.transform.position, Vector3.one * 2f);
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        var collider = target.GetComponent<Collider>();
        bounds.Encapsulate(collider != null ? collider.bounds : new Bounds(target.transform.position, Vector3.one * 2f));
        bounds.Expand(0.6f);
        MoveToMeleeBounds(bounds, _meleeTravelRotation, 0.12f);
    }
    private void FrameAdvancingStrike(BaseController actor, BaseController target)
    {
        // Frame the destination once, before recoil or a lethal hit can move the target.
        var visual = _advancingMelee.MotionRoot;
        var body = actor.TryGetComponent<Collider>(out var actorBox) ? actorBox.bounds : new Bounds(actor.transform.position, Vector3.one * 2f);
        var victim = target.TryGetComponent<Collider>(out var hitBox) ? hitBox.bounds : new Bounds(target.transform.position, Vector3.one);
        body.center += _advancingMelee.GetContactPosition(target.transform) - actor.transform.position;
        float floor = Mathf.Min(body.min.y, victim.min.y);
        float height = Mathf.Max(body.size.y, victim.size.y);
        float distance = height * 0.56f / Mathf.Tan(targetCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        distance *= Mathf.Max(1f, 1.6f / targetCamera.aspect);
        // Sword side, slightly behind the attacker: near left silhouette, far right victim.
        float lowTarget = Mathf.Clamp01(1f - victim.size.y / body.size.y);
        Vector3 position = body.center + (visual.right - visual.forward * (0.28f - 0.4f * lowTarget)) * distance;
        position.y = floor + height * (0.56f - 0.19f * lowTarget);
        _contactAim = Vector3.Lerp(body.center, victim.center, 0.4f);
        _contactAim.y = floor + height * 0.57f;
        interactionShotPoint.SetPositionAndRotation(position, Quaternion.LookRotation(_contactAim - position));
    }

    private void LateUpdate()
    {
        if (_advancingMelee == null || !_advancingMelee.IsPlaying || targetCamera == null || interactionShotPoint == null) return;
        // Let the attacker move first. Blend the aim, not the rotation, to keep the target in frame.
        float t = _advancingMelee.ContactProgress;
        if (_advancingMelee.Phase != BattleMeleeFeedback.MeleePhase.Return)
            t = Mathf.InverseLerp(0.18f, 1f, t);
        t = Mathf.SmoothStep(0f, 1f, t);
        Vector3 position = Vector3.Lerp(_meleeTravelPosition, interactionShotPoint.position, t);
        // Clear the front of the formation before dropping to the strike height.
        position.y = Mathf.Lerp(_meleeTravelPosition.y, interactionShotPoint.position.y, t * t * t);
        Vector3 aim = Vector3.Lerp(_travelAim, _contactAim, t);
        targetCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(aim - position));
    }
    public void RestoreMeleeTravelShot()
    {
        if (!_hasMeleeTravelShot || targetCamera == null || interactionShotPoint == null) return;
        interactionShotPoint.SetPositionAndRotation(_meleeTravelPosition, _meleeTravelRotation);
        if (_advancingMelee != null) SnapToShot(interactionShotPoint);
        else MoveToShot(interactionShotPoint, 0.16f);
        _advancingMelee = null;
    }
    private void MoveToMeleeBounds(Bounds bounds, Quaternion rotation, float? duration)
    {
        Vector3 right = rotation * Vector3.right, up = rotation * Vector3.up, forward = rotation * Vector3.forward;
        float tanY = Mathf.Tan(targetCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float tanX = tanY * Mathf.Max(0.1f, targetCamera.aspect);
        float distance = 3f;
        for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 offset = Vector3.Scale(bounds.extents, new Vector3(x, y, z));
                    float depth = Vector3.Dot(offset, forward);
                    distance = Mathf.Max(distance, Mathf.Abs(Vector3.Dot(offset, right)) / tanX - depth,
                        Mathf.Abs(Vector3.Dot(offset, up)) / tanY - depth, targetCamera.nearClipPlane - depth);
                }
        interactionShotPoint.SetPositionAndRotation(bounds.center - forward * (distance * 1.15f), rotation);
        MoveToShot(interactionShotPoint, duration);
    }
    public void FocusPlayerGroup()
    {
        MoveToShot(playerGroupShot);
    }
    public void FocusGroupEffectShot(Bounds bounds)
    {
        if (targetCamera == null || interactionShotPoint == null || bounds.size == Vector3.zero)
        {
            FocusPlayerGroup();
            return;
        }
        Quaternion rotation = playerGroupShot != null ? playerGroupShot.rotation : targetCamera.transform.rotation;
        Vector3 right = rotation * Vector3.right, up = rotation * Vector3.up, forward = rotation * Vector3.forward;
        float tanY = Mathf.Tan(targetCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float tanX = tanY * Mathf.Max(0.1f, targetCamera.aspect);
        float distance = 2f;
        for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 offset = Vector3.Scale(bounds.extents, new Vector3(x, y, z));
                    float depth = Vector3.Dot(offset, forward);
                    distance = Mathf.Max(distance, Mathf.Abs(Vector3.Dot(offset, right)) / tanX - depth,
                        Mathf.Abs(Vector3.Dot(offset, up)) / tanY - depth, targetCamera.nearClipPlane - depth);
                }
        interactionShotPoint.SetPositionAndRotation(bounds.center - forward * (distance * 1.2f), rotation);
        MoveToShot(interactionShotPoint);
    }
    public void FocusEnemyGroup()
    {
        MoveToShot(enemyGroupShot);
    }
    public void FocusDefault()
    {
        MoveToShot(defaultBattleShot);
    }
    public void SnapToShot(Transform shot)
    {
        if (targetCamera == null || shot == null) return;
        _previewActor = null;

        targetCamera.transform.position = shot.position;
        targetCamera.transform.rotation = shot.rotation;
    }
    public void MoveToShot(Transform shot,float?durationOverride=null)
    {
        if(targetCamera==null||shot==null) return;
        _previewActor = null;
        IsPreviewPan = false;

        if (_cameraMoveRoutine != null)
            StopCoroutine(_cameraMoveRoutine);

        float duration= durationOverride ?? moveDuration;

        _cameraMoveRoutine = StartCoroutine(MoveRoutine(shot,duration));
    }
    private IEnumerator MoveRoutine(Transform shot,float duration)
    {
        Vector3 startPos = targetCamera.transform.position;
        Quaternion startRot = targetCamera.transform.rotation;

        Vector3 targetPos = shot.position;
        Quaternion targetRot = shot.rotation;

        float elasped = 0f;
        while (elasped < duration)
        {
            elasped += Time.deltaTime;
            float t = Mathf.Clamp01(elasped / duration);
            t = moveCurve.Evaluate(t);

            targetCamera.transform.position = Vector3.Lerp(startPos, targetPos, t);
            targetCamera.transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
            yield return null;
        }
        targetCamera.transform.position = targetPos;
        targetCamera.transform.rotation = targetRot;
        _cameraMoveRoutine = null;
        IsPreviewPan = false;
    }
}







