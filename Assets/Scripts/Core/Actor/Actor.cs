using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 컴포넌트 시스템 간의 조정을 담당하는 리팩토링된 Actor 클래스
/// 액터 기능의 주요 인터페이스 역할을 수행
/// </summary>
public class Actor : MonoBehaviour
{
    [SerializeField]
    protected ActorCenter center;

    [SerializeField]
    protected int experience;

    [SerializeField]
    protected Light2D actorLight;

    [SerializeField]
    protected ActorRoot actorRoot;

    // 컴포넌트 참조
    private ActorStats actorStats;
    private ActorCombat actorCombat;
    private ActorSkills actorSkills;
    private ActorMovement actorMovement;

    // 상태효과 시스템
    protected List<Condition> conditions = new List<Condition>();

    #region Properties

    /// <summary>
    /// 히트 감지 및 효과를 위한 액터 중심점
    /// </summary>
    public ActorCenter Center => center;

    /// <summary>
    /// 현재 경험치
    /// </summary>
    public int Exp
    {
        get => experience;
        set => experience = value;
    }

    /// <summary>
    /// 액터 라이트 컴포넌트
    /// </summary>
    public Light2D Light
    {
        get => actorLight;
        set => actorLight = value;
    }

    /// <summary>
    /// 애니메이션 및 비주얼을 위한 액터 루트
    /// </summary>
    public ActorRoot ActorRoot => actorRoot;

    /// <summary>
    /// 활성 상태효과 목록 (버프, 디버프)
    /// </summary>
    public List<Condition> Conditions
    {
        get => conditions;
        set => conditions = value;
    }

    // 컴포넌트 시스템에 위임되는 속성들
    public int Level
    {
        get => actorStats.level;
        set => actorStats.level = value;
    }

    public Stat Stat
    {
        get => actorStats.BaseStat;
        set => actorStats.BaseStat = value;
    }

    public Stat VStat
    {
        get => actorStats.VariableStat;
        set => actorStats.VariableStat = value;
    }

    public Stat MStat => actorStats.MaxStat;
    public Stat NMStat => actorStats.MaxStatWithConditions;
    public Stat NStat
    {
        get => actorStats.FinalStat;
        set => actorStats.NormalStat = value;
    }

    public Stat CStat
    {
        get => actorStats.ConditionalStat;
        set => actorStats.ConditionalStat = value;
    }

    public int hp
    {
        get => actorStats.CurrentHP;
        set => actorStats.CurrentHP = value;
    }

    public bool InDeath => actorCombat.InDeath;
    public bool IsPlayer
    {
        get => actorCombat.IsPlayer;
        set => actorCombat.IsPlayer = value;
    }

    public Actor Target
    {
        get => actorCombat.Target;
        set => actorCombat.Target = value;
    }

    public Vector2 MoveDir
    {
        get => actorMovement.MoveDirection;
        set => actorMovement.MoveDirection = value;
    }

    public Vector3 Force
    {
        get => actorMovement.ExternalForce;
        set => actorMovement.ExternalForce = value;
    }

    public List<ActiveData> Active
    {
        get => actorSkills.ActiveSkills;
        set => actorSkills.ActiveSkills = value;
    }

    public bool Stun
    {
        get => actorCombat.Stun;
        set => actorCombat.Stun = value;
    }

    public bool InCast
    {
        get => actorCombat.InCast;
        set => actorCombat.InCast = value;
    }

    #endregion

    #region Unity 라이프사이클

    protected void Awake()
    {
        InitializeComponents();
        ValidateComponents();
    }

    protected void Update()
    {
        UpdateConditions();
    }

    #endregion

    #region 초기화

    /// <summary>
    /// 모든 컴포넌트 참조 초기화
    /// </summary>
    private void InitializeComponents()
    {
        actorStats = GetComponent<ActorStats>();
        actorCombat = GetComponent<ActorCombat>();
        actorSkills = GetComponent<ActorSkills>();
        actorMovement = GetComponent<ActorMovement>();

        // 컴포넌트 존재 보장
        if (actorStats == null) actorStats = gameObject.AddComponent<ActorStats>();
        if (actorCombat == null) actorCombat = gameObject.AddComponent<ActorCombat>();
        if (actorSkills == null) actorSkills = gameObject.AddComponent<ActorSkills>();
        if (actorMovement == null) actorMovement = gameObject.AddComponent<ActorMovement>();
    }

    /// <summary>
    /// 요구되는 모든 컴포넌트가 존재하는지 검증
    /// </summary>
    private void ValidateComponents()
    {
        if (center == null)
            Debug.LogWarning($"ActorCenter not assigned on {gameObject.name}");

        if (actorRoot == null)
            Debug.LogWarning($"ActorRoot not assigned on {gameObject.name}");
    }

    #endregion

    #region 공개 메소드

    /// <summary>
    /// 애니메이션 재생
    /// </summary>
    /// <param name="animationName">재생할 애니메이션 이름</param>
    /// <param name="forced">다른 애니메이션이 재생 중이더라도 강제 재생</param>
    public void PlayAnimation(string animationName, bool forced = false)
    {
        actorRoot?.PlayAnimation(animationName, forced);
    }

    /// <summary>
    /// 액티브 스킬 사용
    /// </summary>
    /// <param name="skillIndex">사용할 스킬 인덱스</param>
    /// <param name="forced">강제 스킬 사용</param>
    /// <returns>결과를 나타내는 오류 코드</returns>
    public ActiveErr UseActive(int skillIndex, bool forced = false)
    {
        return actorSkills.UseActiveSkill(skillIndex, forced);
    }

    /// <summary>
    /// 현재 실행 중인 스킬 취소
    /// </summary>
    public void CancelActive()
    {
        actorSkills.CancelActiveSkill();
    }

    /// <summary>
    /// 액티브 스킬 추가
    /// </summary>
    /// <param name="infoKey">스킬 정보 키</param>
    /// <param name="level">스킬 레벨</param>
    public void AddActive(string infoKey, int level = 1)
    {
        actorSkills.AddActiveSkill(infoKey, level);
    }

    /// <summary>
    /// 액티브 스킬 제거
    /// </summary>
    /// <param name="infoKey">스킬 정보 키</param>
    public void RemoveActive(string infoKey)
    {
        actorSkills.RemoveActiveSkill(infoKey);
    }

    /// <summary>
    /// 액터 힐링
    /// </summary>
    /// <param name="deal">힐링 딴 구조체</param>
    /// <param name="forced">강제 힐링</param>
    public void Heal(Deal deal, bool forced = false)
    {
        actorCombat.Heal(deal, forced);
    }

    /// <summary>
    /// 액터를 지정된 양만큼 힐링
    /// </summary>
    /// <param name="healAmount">힐링할 양</param>
    /// <param name="forced">강제 힐링</param>
    public void Heal(int healAmount, bool forced = false)
    {
        actorCombat.Heal(healAmount, forced);
    }

    /// <summary>
    /// 액터에게 데미지 전달
    /// </summary>
    /// <param name="deal">데미지 딴</param>
    /// <param name="attacker">공격하는 액터</param>
    /// <param name="spasticity">스턴 지속시간</param>
    /// <param name="absolute">절대 데미지</param>
    /// <param name="condition">적용할 상태효과</param>
    public void Hit(Deal deal, Actor attacker = null, float spasticity = 0f, bool absolute = false, ConditionData condition = null)
    {
        actorCombat.Hit(deal, attacker, spasticity, absolute, condition);
    }

    /// <summary>
    /// 최대 HP 증가
    /// </summary>
    /// <param name="hpIncrease">증가시킬 양</param>
    /// <param name="heal">전체 힐링 여부</param>
    public void HPUP(int hpIncrease, bool heal = true)
    {
        actorStats.IncreaseMaxHP(hpIncrease, heal);

        // HP 증가 효과 표시
        HitEffect(GameConstants.HEART_BUFF_EFFECT, true);

        // 데미지 텍스트 표시 (기존 UI 시스템 사용)
        // 기존 UI 코드와의 호환성 유지
        UI.Game.Manager?.DamageText($"<sprite name=hp> +{hpIncrease}", transform.position, 0, false, false);
    }

    /// <summary>
    /// 히트 효과 재생
    /// </summary>
    /// <param name="effectName">효과 이름</param>
    /// <param name="randomPosition">중심점 반경 내에서 랜덤 위치 사용</param>
    public void HitEffect(string effectName, bool randomPosition = false)
    {
        if (center == null) return;

        if (randomPosition)
        {
            Vector3 position = new Vector3(0, Random.Range(0f, center.radius), 0f);
            position = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)) * position;
            position += center.transform.position;
            Effect.Play(effectName, position);
        }
        else
        {
            Effect.Play(effectName, center.transform.position);
        }
    }

    #endregion

    #region 상태효과 관리

    /// <summary>
    /// 액터에게 상태효과 (버프/디버프) 추가
    /// </summary>
    /// <param name="condition">상태효과 데이터</param>
    /// <param name="deal">관련된 딴</param>
    /// <param name="attacker">소스 액터</param>
    public void AddCondition(ConditionData condition, Deal deal = null, Actor attacker = null)
    {
        if (condition == null || condition.level == 0) return;

        // 이미 존재하는 상태효과인지 확인하고 새로고침
        for (int i = 0; i < conditions.Count; i++)
        {
            if (conditions[i].InfoKey == condition.infoKey)
            {
                conditions[i].StartTime = Time.time;
                return;
            }
        }

        // 새로운 상태효과 생성
        Condition newCondition = Pool.GetObject<Condition>(condition.infoKey);
        if (newCondition == null) return;

        newCondition.transform.SetParent(transform);
        newCondition.transform.localPosition = Vector3.zero;
        newCondition.Owner = this;
        newCondition.InfoKey = condition.infoKey;
        newCondition.level = condition.level;
        newCondition.Duration = condition.duration * (1f + NStat.incDur);
        newCondition.Attacker = attacker;

        if (deal != null)
        {
            newCondition.Deal.physics = deal.physics;
            newCondition.Deal.magic = deal.magic;
            newCondition.Deal.absolute = deal.absolute;
        }

        newCondition.InitObject();
        conditions.Add(newCondition);
    }

    /// <summary>
    /// 상태효과 제거
    /// </summary>
    /// <param name="infoKey">상태효과 정보 키</param>
    public void DelCondition(string infoKey)
    {
        for (int i = 0; i < conditions.Count; i++)
        {
            if (conditions[i].InfoKey == infoKey)
            {
                conditions[i].ReturnObject();
                conditions.RemoveAt(i);
                return;
            }
        }
    }

    /// <summary>
    /// 활성 상태효과 업데이트
    /// </summary>
    private void UpdateConditions()
    {
        for (int i = 0; i < conditions.Count; i++)
        {
            if (conditions[i].ActiveCount > 0)
            {
                conditions[i].ACount++;
                if (conditions[i].ACount > conditions[i].ActiveCount)
                {
                    conditions[i].ReturnObject();
                    conditions.RemoveAt(i);
                    i--;
                }
            }
        }
    }

    #endregion

    #region 액터 타입

    /// <summary>
    /// 액터 타입 열거형
    /// </summary>
    public enum Type
    {
        Player = 0,
        Monster
    }

    #endregion
}

/// <summary>
/// 액티브 스킬 에러 코드
/// </summary>
public enum ActiveErr
{
    None,
    CoolTime,
    Range,
    Target,
    Wait,
    etc
}