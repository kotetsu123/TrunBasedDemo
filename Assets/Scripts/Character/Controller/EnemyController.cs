using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyController : BaseController
{
    public override bool isPlayer => false;
    public override bool isDead =>data.isDead;

    public HpBar hpbarPrefab;
    [SerializeField, Min(0f)] private float hpBarHeight = 1.5f;
    private HpBar hpBarInstance;
    private readonly List<Renderer> _hiddenForAttack = new List<Renderer>();

    [SerializeField]
    private Canvas worldUICanvas;
    private bool _uiInitialized;

    public bool IsBossPhaseTwo { get; private set; }
    public bool IsBossCharging { get; private set; }
    private int _bossPhaseTwoOpeningStep;

    public bool HasBossPhaseTwoPattern => data != null
        && data.Team == Team.Enemy
        && data.enemyAiType == EnemyAiType.Boss
        && data.bossPhaseTwoAoeSkill != null
        && data.bossPhaseTwoAoeSkill.skillType == SkillType.Damage
        && data.bossPhaseTwoAoeSkill.targetType == SkillTargetType.EnemyAll;

    protected override int CalculateSkillDamage(SkillData skill)
    {
        int damage = base.CalculateSkillDamage(skill);

        if (IsBossCharging && skill == data.bossPhaseTwoAoeSkill)
        {
            float multiplier = Mathf.Max(1f, data.bossChargeDamageMultiplier);
            damage = Mathf.RoundToInt(damage * multiplier);
        }
        return damage;
    }
    public override void Init(Character character)
    {
        base.Init(character);
        IsBossPhaseTwo = false;
        ClearBossCharge();
    }

    public bool TryEnterBossPhaseTwo()
    {
        if (!HasBossPhaseTwoPattern || IsBossPhaseTwo || data.isDead
            || data.Hp <= 0 || data.MaxHp <= 0)
            return false;

        if (data.Hp > data.MaxHp * Mathf.Clamp01(data.bossPhaseTwoHpRatio))
            return false;

        IsBossPhaseTwo = true;
        _bossPhaseTwoOpeningStep = 0;
        return true;
    }

    public bool TryTakeBossPhaseTwoOpeningSkill(out SkillData skill)
    {
        skill = null;
        if (!IsBossPhaseTwo || !HasBossPhaseTwoPattern || IsBossCharging
            || data.isDead || data.Hp <= 0 || _bossPhaseTwoOpeningStep >= 2)
            return false;

        SkillData single = data.bossPhaseTwoSingleSkill;
        SkillData debuff = data.bossPhaseTwoDebuffSkill;
        if (single == null || single.skillType != SkillType.Damage
            || single.targetType != SkillTargetType.EnemySingle
            || debuff == null || !debuff.HasValidDebuff
            || debuff.targetType != SkillTargetType.EnemySingle)
            return false;

        // Consume one opening slot per boss action, even when its skill is unavailable.
        skill = _bossPhaseTwoOpeningStep == 0 ? single : debuff;
        _bossPhaseTwoOpeningStep++;
        return true;
    }

    public bool TryBeginBossCharge()
    {
        if (!HasBossPhaseTwoPattern || !IsBossPhaseTwo || IsBossCharging
            || data.isDead || data.Hp <= 0 || data.Mp < data.bossPhaseTwoAoeSkill.mpCost)
            return false;

        IsBossCharging = true;
        SetBossIntent("Charging: " + data.bossPhaseTwoAoeSkill.skillName);
        return true;
    }

    public void ClearBossCharge()
    {
        IsBossCharging = false;
        _bossPhaseTwoOpeningStep = 0;
        SetBossIntent(null);
    }

    private void SetBossIntent(string message)
    {
        if (data != null)
            data.intent = IsBossCharging && data.bossPhaseTwoAoeSkill != null
                && data.bossPhaseTwoAoeSkill.isDangerous
                ? ActionIntent.SkillDanerous : ActionIntent.Normal;

        hpBarInstance?.SetIntent(message);
        if (BattleManager.Instance != null
            && BattleManager.Instance.TimeLineIcons.TryGetValue(this, out TimeLineIcon icon)
            && icon != null)
            icon.SetIntent(message);
    }

    //Spawner 后面instantiate 后调用这个
   public void InjectWorldUICanvas(Canvas canvas)
    {
        worldUICanvas = canvas;
    }
    public void EnsureHpBarInitialized()
    {
        if (_uiInitialized) return;
        if (worldUICanvas == null)
        {
            return;
        }
        InitialzeHpBar();
        _uiInitialized = true;
    }
    private void InitialzeHpBar()
    {
        if (hpbarPrefab != null)
        {         
            hpBarInstance = Instantiate(hpbarPrefab, Vector3.zero, Quaternion.identity);
            hpBarInstance.transform.SetParent(worldUICanvas.transform, false);
            hpBarInstance.Bind(this); 
            hpBarInstance.transform.position = transform.position + Vector3.up * hpBarHeight;
            hpBarInstance.UpdateHp();
        }
    }
    private void LateUpdate()
    {
        var battle = BattleManager.Instance;
        bool showBar = battle == null || !battle.isActiveAndEnabled
            || battle.CurrentTarget == this || !battle.IsFocusingSingleEnemy;

        // Keep all models selectable until the player confirms the action.
        if (hpBarInstance != null && hpBarInstance.gameObject.activeSelf != showBar)
            hpBarInstance.gameObject.SetActive(showBar);

        if (!showBar && battle.HasConfirmedAction)
        {
            if (_hiddenForAttack.Count != 0) return;
            GetComponentsInChildren(true, _hiddenForAttack);
            _hiddenForAttack.RemoveAll(r => r.forceRenderingOff);
            foreach (var renderer in _hiddenForAttack)
                renderer.forceRenderingOff = true;
        }
        else if (_hiddenForAttack.Count != 0)
            RestoreModel();
    }

    private void RestoreModel()
    {
        foreach (var renderer in _hiddenForAttack)
            if (renderer != null) renderer.forceRenderingOff = false;
        _hiddenForAttack.Clear();
    }

    private void OnDisable() => RestoreModel();

    public override void TakeDamage(int damage)
    {
        if (damage > 0 && FieldBattleContext.IsBossStoryRetreatTarget(data))
            damage = Mathf.Min(damage, Mathf.Max(0, data.Hp - FieldBattleContext.BossStoryRetreatHp));
        // BaseController owns death handling, including lethal DOT ticks.
        base.TakeDamage(damage);
        if (hpBarInstance != null)
            hpBarInstance.UpdateHp();
    }
    protected override void OnDeath()
    {
        ClearBossCharge();
        if(hpBarInstance!=null)
        Destroy(hpBarInstance.gameObject); 
        base.OnDeath();
    }
}
