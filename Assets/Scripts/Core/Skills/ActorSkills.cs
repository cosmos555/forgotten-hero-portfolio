using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 액터의 스킬, 시전, 스킬 실행을 관리합니다
/// </summary>
public class ActorSkills : MonoBehaviour
{
    [SerializeField]
    protected List<ActiveData> activeSkills = new List<ActiveData>();

    private int usingActiveIndex = -1;
    private float executeActiveTime = 0f;
    private float motionDelay = 0f;

    private ActorStats actorStats;
    private ActorCombat actorCombat;
    private ActorRoot actorRoot;

    /// <summary>
    /// 액티브 스킬 목록
    /// </summary>
    public List<ActiveData> ActiveSkills
    {
        get => activeSkills;
        set => activeSkills = value;
    }

    /// <summary>
    /// 현재 실행 중인 스킬의 인덱스
    /// </summary>
    public int UsingActiveIndex => usingActiveIndex;

    /// <summary>
    /// 현재 스킬이 실행 중인가?
    /// </summary>
    public bool IsExecutingSkill => usingActiveIndex != -1;

    private void Awake()
    {
        actorStats = GetComponent<ActorStats>();
        actorCombat = GetComponent<ActorCombat>();
        actorRoot = GetComponent<ActorRoot>();
    }

    private void Update()
    {
        // 대기 중인 스킬 실행
        if (usingActiveIndex != -1 && Time.time > executeActiveTime)
        {
            ExecuteActiveSkill();
        }
    }

    /// <summary>
    /// 액티브 스킬 사용을 시도합니다
    /// </summary>
    /// <param name="skillIndex">사용할 스킬의 인덱스</param>
    /// <param name="forced">조건을 무시하고 강제 실행</param>
    /// <returns>성공 또는 실패 이유를 나타내는 에러 코드</returns>
    public ActiveErr UseActiveSkill(int skillIndex, bool forced = false)
    {
        if (actorCombat.InDeath) return ActiveErr.etc;
        if (actorStats.CurrentHP < 1) return ActiveErr.etc;
        if (actorCombat.Stun) return ActiveErr.etc;
        if (actorCombat.Spasticity > 0f) return ActiveErr.etc;
        if (actorCombat.InCast) return ActiveErr.etc;
        if (skillIndex >= activeSkills.Count) return ActiveErr.etc;

        // 플레이어의 이동 스킬 제한 확인
        if (actorCombat.IsPlayer && Info.Active[activeSkills[skillIndex].infoKey].moving)
        {
            if (UI.Game.Joystick.Direction != Vector2.zero)
            {
                return ActiveErr.etc;
            }
        }

        // 쿨다운 확인
        float currentTime = Time.time;
        float coolTime = CalculateCooldown(skillIndex);

        if (currentTime - activeSkills[skillIndex].useTime - activeSkills[skillIndex].delay <= coolTime)
        {
            return ActiveErr.CoolTime;
        }

        // 타겟 요구사항 확인
        var targetError = ValidateTarget(skillIndex);
        if (targetError != ActiveErr.None) return targetError;

        // 동시 스킬 실행 처리
        if (usingActiveIndex != -1)
        {
            if (!forced) return ActiveErr.Wait;
            activeSkills[usingActiveIndex].useTime = GameConstants.UNUSED_SKILL_TIME;
        }

        if (Time.time <= motionDelay && !forced)
        {
            return ActiveErr.Wait;
        }

        // 스킬 실행 시작
        StartSkillExecution(skillIndex, currentTime);
        return ActiveErr.None;
    }

    /// <summary>
    /// 스킬의 쿨다운 시간을 계산합니다
    /// </summary>
    private float CalculateCooldown(int skillIndex)
    {
        string infoKey = activeSkills[skillIndex].infoKey;
        float coolTime = 1f / actorStats.FinalStat.attackSpeed;

        if (Info.Active[infoKey].type != ActiveType.DefaultAttack)
        {
            coolTime = Info.Active[infoKey].coolTime * (1f - actorStats.FinalStat.coolRdx);
        }

        return coolTime;
    }

    /// <summary>
    /// 스킬의 타겟 요구사항을 검증합니다
    /// </summary>
    private ActiveErr ValidateTarget(int skillIndex)
    {
        string infoKey = activeSkills[skillIndex].infoKey;

        if (!Info.Active[infoKey].target) return ActiveErr.None;

        if (actorCombat.Target == null) return ActiveErr.Target;

        float range = Info.Active[infoKey].range;
        if (range == 0) range = actorStats.FinalStat.attackRange;

        float distance = Vector3.Distance(actorCombat.Target.transform.position, transform.position);
        if (distance > range) return ActiveErr.Range;

        return ActiveErr.None;
    }

    /// <summary>
    /// 스킬의 실행 시퀀스를 시작합니다
    /// </summary>
    private void StartSkillExecution(int skillIndex, float currentTime)
    {
        string motion = Info.Active[activeSkills[skillIndex].infoKey].motion;

        activeSkills[skillIndex].useTime = currentTime + GameConstants.FRAME_DELAY;
        usingActiveIndex = skillIndex;
        activeSkills[skillIndex].delay = 0f;

        if (string.IsNullOrEmpty(motion))
        {
            // 모션이 없는 스킬의 즉시 실행
            motionDelay = currentTime + GameConstants.FRAME_DELAY;
            executeActiveTime = currentTime + GameConstants.FRAME_DELAY;
        }
        else
        {
            // 모션이 있는 스킬의 지연 실행
            actorRoot?.PlayAnimation(motion);
            motionDelay = currentTime + actorRoot.AttackTime + GameConstants.FRAME_DELAY;
            executeActiveTime = currentTime + actorRoot.AttackTime / 2f;
        }
    }

    /// <summary>
    /// 액티브 스킬을 실행합니다
    /// </summary>
    private void ExecuteActiveSkill()
    {
        if (usingActiveIndex == -1) return;

        string infoKey = activeSkills[usingActiveIndex].infoKey;
        int skillLevel = activeSkills[usingActiveIndex].level;

        // 실행 전에 타겟과 범위를 다시 검증
        if (!ValidateSkillExecution(infoKey)) return;

        // 스킬 이팩트 재생
        if (!string.IsNullOrEmpty(Info.Active[infoKey].effect))
        {
            Effect.Play(Info.Active[infoKey].effect, transform.position);
        }

        // 모든 비헤이비어 실행
        ExecuteSkillBehaviors(infoKey, skillLevel);

        // 하드 캐스팅 처리
        if (Info.Active[infoKey].hardCasting)
        {
            ApplyCastingCondition(Info.Active[infoKey].casting);
        }

        CheckConditions();
        CompleteSkillExecution();
    }

    /// <summary>
    /// 스킬 실행 조건을 검증합니다
    /// </summary>
    private bool ValidateSkillExecution(string infoKey)
    {
        if (!Info.Active[infoKey].target) return true;

        if (actorCombat.Target == null || actorCombat.Target.InDeath || actorCombat.Target.hp < 1)
        {
            CancelActiveSkill();
            return false;
        }

        float range = Info.Active[infoKey].range == 0 ? actorStats.FinalStat.attackRange : Info.Active[infoKey].range;
        if (Vector3.Distance(actorCombat.Target.transform.position, transform.position) > range)
        {
            CancelActiveSkill();
            return false;
        }

        return true;
    }

    /// <summary>
    /// 스킬의 모든 비헤이비어를 실행합니다
    /// </summary>
    private void ExecuteSkillBehaviors(string infoKey, int skillLevel)
    {
        for (int behaviorIndex = 0; behaviorIndex < Info.Active[infoKey].behaviours.Length; behaviorIndex++)
        {
            var behavior = Info.Active[infoKey].behaviours[behaviorIndex];
            var variable = behavior.variable + (behavior.lVariable * (skillLevel - 1));
            variable.Floor();

            if (!string.IsNullOrEmpty(behavior.projectile))
            {
                CreateProjectiles(infoKey, skillLevel, behaviorIndex, behavior, variable);
            }
            else
            {
                ExecuteNonProjectileBehavior(infoKey, skillLevel, behaviorIndex, behavior, variable);
            }
        }
    }

    /// <summary>
    /// 스킬 비헤이비어를 위한 투사체를 생성합니다
    /// </summary>
    private void CreateProjectiles(string infoKey, int skillLevel, int behaviorIndex,
        ActiveInfo.Behaviour behavior, ActiveInfo.Behaviour.Variable variable)
    {
        Deal deal = GetBehaviorDeal(infoKey, skillLevel, behaviorIndex);
        Vector3 targetPosition = CalculateTargetPosition(infoKey);

        for (int j = 0; j < variable.count; j++)
        {
            int projectileCount = CalculateProjectileCount(behavior, variable);
            CreateProjectileSpread(behavior, variable, deal, targetPosition, j, projectileCount, infoKey);
        }
    }

    /// <summary>
    /// 투사체의 타겟 위치를 계산합니다
    /// </summary>
    private Vector3 CalculateTargetPosition(string infoKey)
    {
        if (Info.Active[infoKey].target && actorCombat.Target != null)
        {
            return actorCombat.Target.transform.position - transform.position;
        }

        var actorMovement = GetComponent<ActorMovement>();
        Vector3 moveDirection = actorMovement?.LastMoveDirection ?? Vector3.up;
        return moveDirection * Info.Active[infoKey].range;
    }

    /// <summary>
    /// 생성할 투사체의 개수를 계산합니다
    /// </summary>
    private int CalculateProjectileCount(ActiveInfo.Behaviour behavior, ActiveInfo.Behaviour.Variable variable)
    {
        int count = Mathf.FloorToInt(variable.projectileCount);
        if (!behavior.moving)
        {
            count = Mathf.FloorToInt(variable.projectileCount + actorStats.FinalStat.projCount);
        }
        return count;
    }

    /// <summary>
    /// 투사체가 아닌 비헤이비어를 실행합니다 (자신 효과)
    /// </summary>
    private void ExecuteNonProjectileBehavior(string infoKey, int skillLevel, int behaviorIndex,
        ActiveInfo.Behaviour behavior, ActiveInfo.Behaviour.Variable variable)
    {
        Deal deal = GetBehaviorDeal(infoKey, skillLevel, behaviorIndex);

        switch (behavior.type)
        {
            case BehaviourType.SelfCondition:
                ApplySelfCondition(behavior, skillLevel, variable, deal);
                break;
            case BehaviourType.SelfHit:
                actorCombat?.Hit(deal, GetComponent<Actor>());
                break;
            case BehaviourType.SelfHeal:
                actorCombat?.Heal(deal.physics + deal.magic + deal.absolute);
                break;
        }
    }

    /// <summary>
    /// 자신 상태를 적용합니다 (버프/디버프)
    /// </summary>
    private void ApplySelfCondition(ActiveInfo.Behaviour behavior, int skillLevel,
        ActiveInfo.Behaviour.Variable variable, Deal deal)
    {
        ConditionData condition = new ConditionData
        {
            infoKey = behavior.condition.infoKey,
            level = skillLevel,
            duration = variable.conditionDuration
        };
        GetComponent<Actor>()?.AddCondition(condition, deal, GetComponent<Actor>());
    }

    /// <summary>
    /// 하드캐스트 스킬에 대한 캐스팅 상태를 적용합니다
    /// </summary>
    private void ApplyCastingCondition(float duration)
    {
        ConditionData condition = new ConditionData
        {
            infoKey = GameConstants.CASTING_CONDITION,
            level = 1,
            duration = duration
        };
        GetComponent<Actor>()?.AddCondition(condition);
    }

    /// <summary>
    /// 비헤이비어의 데미지 딜을 계산합니다
    /// </summary>
    private Deal GetBehaviorDeal(string infoKey, int skillLevel, int behaviorIndex)
    {
        Deal deal = new Deal();
        var behaviorDeal = Info.Active[infoKey].behaviours[behaviorIndex].deal +
                          (Info.Active[infoKey].behaviours[behaviorIndex].lDeal * (skillLevel - 1));

        float damageMultiplier = 1f + actorStats.FinalStat.incDmg;

        deal.physics = Mathf.FloorToInt((actorStats.FinalStat * behaviorDeal.physics).GetTotalStat() / 100 * damageMultiplier);
        deal.magic = Mathf.FloorToInt((actorStats.FinalStat * behaviorDeal.magic).GetTotalStat() / 100 * damageMultiplier);
        deal.absolute = Mathf.FloorToInt((actorStats.FinalStat * behaviorDeal.absolute).GetTotalStat() / 100 * damageMultiplier);

        return deal;
    }

    /// <summary>
    /// 현재 실행 중인 스킬을 취소합니다
    /// </summary>
    public void CancelActiveSkill()
    {
        if (usingActiveIndex != -1)
        {
            activeSkills[usingActiveIndex].useTime = 0f;
            usingActiveIndex = -1;
            executeActiveTime = 0f;
        }
    }

    /// <summary>
    /// 스킬 실행을 완료하고 상태를 리셋합니다
    /// </summary>
    private void CompleteSkillExecution()
    {
        usingActiveIndex = -1;
        executeActiveTime = 0f;
    }

    /// <summary>
    /// 새로운 액티브 스킬을 추가합니다
    /// </summary>
    /// <param name="infoKey">스킬 정보 키</param>
    /// <param name="level">스킬 레벨</param>
    public void AddActiveSkill(string infoKey, int level = 1)
    {
        if (activeSkills == null) activeSkills = new List<ActiveData>();

        // 스킬이 이미 존재하는지 확인하고 업그레이드
        for (int i = 0; i < activeSkills.Count; i++)
        {
            if (activeSkills[i].infoKey == infoKey)
            {
                activeSkills[i].level += level;
                return;
            }
        }

        // 새 스킬 추가
        ActiveData newSkill = new ActiveData
        {
            infoKey = infoKey,
            level = level,
            useTime = GameConstants.UNUSED_SKILL_TIME
        };
        activeSkills.Add(newSkill);
    }

    /// <summary>
    /// 액티브 스킬을 제거합니다
    /// </summary>
    /// <param name="infoKey">제거할 스킬 정보 키</param>
    public void RemoveActiveSkill(string infoKey)
    {
        if (activeSkills == null) return;

        for (int i = 0; i < activeSkills.Count; i++)
        {
            if (activeSkills[i].infoKey == infoKey)
            {
                activeSkills.RemoveAt(i);
                return;
            }
        }
    }

    /// <summary>
    /// 액티브 상태를 확인하고 업데이트합니다
    /// </summary>
    private void CheckConditions()
    {
        // 일반적으로 상태 관리자와 상호작용
        // 구현은 시스템에서 상태를 처리하는 방식에 따라 달라짐
    }

    /// <summary>
    /// 투사체 퍼뜨리기 패턴을 생성합니다
    /// </summary>
    private void CreateProjectileSpread(ActiveInfo.Behaviour behavior, ActiveInfo.Behaviour.Variable variable,
        Deal deal, Vector3 targetPosition, int repeatIndex, int projectileCount, string infoKey)
    {
        if (projectileCount > 1 && variable.projectileAngle == 0)
        {
            variable.projectileAngle = GameConstants.DEFAULT_PROJECTILE_ANGLE;
        }

        float startAngle = -(variable.projectileAngle / 2f);
        float angleStep = variable.projectileAngle >= GameConstants.FULL_CIRCLE_ANGLE
            ? (variable.projectileAngle / projectileCount)
            : (variable.projectileAngle / (projectileCount - 1));

        for (int i = 0; i < projectileCount; i++)
        {
            float currentAngle = startAngle + (angleStep * i);
            CreateSingleProjectile(behavior, variable, deal, targetPosition, repeatIndex, currentAngle, infoKey);
        }
    }

    /// <summary>
    /// 단일 투사체를 생성합니다
    /// </summary>
    private void CreateSingleProjectile(ActiveInfo.Behaviour behavior, ActiveInfo.Behaviour.Variable variable,
        Deal deal, Vector3 targetPosition, int repeatIndex, float angle, string infoKey)
    {
        // 이 메서드는 실제 투사체 생성을 처리
        // 구현은 투사체 시스템 아키텍처에 따라 달라짐
        // 현재는 복잡한 투사체 생성 로직의 자리 표시자
    }
}