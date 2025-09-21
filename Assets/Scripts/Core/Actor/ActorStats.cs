using UnityEngine;

/// <summary>
/// 기본, 가변, 조건부 스텟을 포함한 액터 통계 관리
/// </summary>
public class ActorStats : MonoBehaviour
{
    [SerializeField]
    protected Stat baseStat; // 기본 스텟

    [SerializeField]
    protected Stat variableStat; // 가변 스텟 (버프 등)

    [SerializeField]
    private Stat normalStat; // 현재 일반 스텟

    [SerializeField]
    private Stat conditionalStat; // 조건부 스텟 (특수 효과)

    public int level = 1;
    public int currentHP = 0;
    protected int life = 0;

    /// <summary>
    /// 기본 스텟 속성
    /// </summary>
    public Stat BaseStat
    {
        get => baseStat;
        set
        {
            baseStat = value;
            normalStat = this.MaxStat;
            GetComponent<ActorRoot>()?.SetAttackSpeed(FinalStat.attackSpeed);
        }
    }

    /// <summary>
    /// 가변 스텟 속성 (버프, 장비)
    /// </summary>
    public Stat VariableStat
    {
        get => variableStat;
        set
        {
            variableStat = value;
            normalStat += ((MaxStat) - normalStat);
            GetComponent<ActorRoot>()?.SetAttackSpeed(FinalStat.attackSpeed);
        }
    }

    /// <summary>
    /// 최대 스텟 (기본 + 가변)
    /// </summary>
    public Stat MaxStat => baseStat + variableStat;

    /// <summary>
    /// 조건이 적용된 최대 스텟
    /// </summary>
    public Stat MaxStatWithConditions => baseStat + variableStat + conditionalStat;

    /// <summary>
    /// 현재 일반 스텟
    /// </summary>
    public Stat NormalStat
    {
        get => normalStat + conditionalStat;
        set
        {
            currentHP += (int)(value.hp - normalStat.hp);
            normalStat = value;
            GetComponent<ActorRoot>()?.SetAttackSpeed(FinalStat.attackSpeed);
        }
    }

    /// <summary>
    /// 최종 계산된 스텟
    /// </summary>
    public Stat FinalStat => normalStat + conditionalStat;

    /// <summary>
    /// 조건부 스텟 속성
    /// </summary>
    public Stat ConditionalStat
    {
        get => conditionalStat;
        set
        {
            conditionalStat = value;
            GetComponent<ActorRoot>()?.SetAttackSpeed(FinalStat.attackSpeed);
        }
    }

    /// <summary>
    /// 현재 HP 속성
    /// </summary>
    public int CurrentHP
    {
        get => currentHP;
        set => currentHP = value;
    }

    /// <summary>
    /// 부활용 라이프 카운트
    /// </summary>
    public int Life
    {
        get => life;
        set => life = value;
    }

    /// <summary>
    /// 정수형 최대 HP
    /// </summary>
    public int MaxHP => Mathf.FloorToInt(FinalStat.hp);

    /// <summary>
    /// 액터가 체력이 가득한가?
    /// </summary>
    public bool IsFullHealth => currentHP >= MaxHP;

    /// <summary>
    /// 액터가 죽었는가?
    /// </summary>
    public bool IsDead => currentHP <= 0;

    /// <summary>
    /// 체력 백분율 (0-1)
    /// </summary>
    public float HealthPercentage => MaxHP > 0 ? (float)currentHP / MaxHP : 0f;

    private void Awake()
    {
        variableStat = new Stat();
        normalStat = this.MaxStat;
        conditionalStat = new Stat();
        currentHP = MaxHP;
        life = 0;
    }

    /// <summary>
    /// 최대 HP를 증가시키고 선택적으로 전체 힐링
    /// </summary>
    /// <param name="hpIncrease">최대 HP 증가량</param>
    /// <param name="healToFull">증가 후 전체 HP로 힐링할지 여부</param>
    public void IncreaseMaxHP(int hpIncrease, bool healToFull = true)
    {
        Stat statIncrease = new Stat { hp = hpIncrease };
        VariableStat += statIncrease;

        if (healToFull)
        {
            currentHP = MaxHP;
        }
    }

    /// <summary>
    /// 모든 임시 스텟 수정 리셋
    /// </summary>
    public void ResetTemporaryStats()
    {
        variableStat = new Stat();
        conditionalStat = new Stat();
        NormalStat = MaxStat;
    }

    /// <summary>
    /// 현재 HP를 유효한 범위로 검증 및 클램프
    /// </summary>
    public void ValidateHP()
    {
        currentHP = Mathf.Clamp(currentHP, 0, MaxHP);
    }
}