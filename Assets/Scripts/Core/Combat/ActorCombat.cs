using UnityEngine;
using System.Collections;

/// <summary>
/// 데미지, 힐링, 죽음을 포함한 전투 메커니즘을 처리합니다
/// </summary>
public class ActorCombat : MonoBehaviour
{
    [SerializeField]
    protected bool inDeath = false;

    [SerializeField]
    protected bool isPlayer = false;

    [SerializeField]
    protected Actor target;

    [SerializeField]
    protected float spasticity = 0f; // 경직/스턴 지속시간

    [SerializeField]
    protected bool stun = false;

    [SerializeField]
    protected bool inCast = false;

    private int dmgTxtFloor = 0;
    private float dmgTxtTime = 0f;

    private ActorStats actorStats;
    private ActorRoot actorRoot;

    /// <summary>
    /// 액터가 죽었는가?
    /// </summary>
    public bool InDeath => inDeath;

    /// <summary>
    /// 이 액터가 플레이어인가?
    /// </summary>
    public bool IsPlayer
    {
        get => isPlayer;
        set => isPlayer = value;
    }

    /// <summary>
    /// 현재 타겟 액터
    /// </summary>
    public Actor Target
    {
        get => target;
        set => target = value;
    }

    /// <summary>
    /// 액터가 스턴 상태인가?
    /// </summary>
    public bool Stun
    {
        get => stun;
        set => stun = value;
    }

    /// <summary>
    /// 액터가 시전 중인가?
    /// </summary>
    public bool InCast
    {
        get => inCast;
        set => inCast = value;
    }

    /// <summary>
    /// 현재 경직/스턴 지속시간
    /// </summary>
    public float Spasticity => spasticity;

    private void Awake()
    {
        actorStats = GetComponent<ActorStats>();
        actorRoot = GetComponent<ActorRoot>();
    }

    private void Update()
    {
        // 시간에 따라 경직 감소
        if (spasticity > 0f)
        {
            spasticity -= Time.deltaTime;
        }
    }

    /// <summary>
    /// 액터를 힐링합니다
    /// </summary>
    /// <param name="deal">힐링 딜 구조체</param>
    /// <param name="forced">죽었어도 강제로 힐링</param>
    public void Heal(Deal deal, bool forced = false)
    {
        int heal = deal.Total();
        if (deal.hp > 0f) heal += Mathf.RoundToInt(actorStats.CurrentHP * deal.hp);
        if (deal.mhp > 0f) heal += Mathf.RoundToInt(actorStats.FinalStat.hp * deal.mhp);
        if (deal.lhp > 0f) heal += Mathf.RoundToInt((actorStats.FinalStat.hp - actorStats.CurrentHP) * deal.lhp);
        Heal(heal, forced);
    }

    /// <summary>
    /// 고정된 양만큼 액터를 힐링합니다
    /// </summary>
    /// <param name="healAmount">힐링할 양</param>
    /// <param name="forced">죽었어도 강제로 힐링</param>
    public void Heal(int healAmount, bool forced = false)
    {
        if (inDeath) return;
        if (actorStats.CurrentHP < 1 && !forced) return;

        healAmount += Mathf.FloorToInt(healAmount * actorStats.FinalStat.extraHeal);

        if (actorStats.CurrentHP + healAmount > actorStats.MaxHP)
            healAmount = actorStats.MaxHP - actorStats.CurrentHP;

        if (healAmount < GameConstants.MIN_HEAL) return;

        PlayHitEffect(GameConstants.HEALING_EFFECT, true);

        actorStats.CurrentHP += healAmount;
        if (actorStats.CurrentHP > actorStats.MaxHP)
            actorStats.CurrentHP = actorStats.MaxHP;

        ShowDamageText(healAmount.ToString(), Color.green, GameConstants.HEAL_TEXT_SCALE, GameConstants.HEAL_TEXT_START_Y);
    }

    /// <summary>
    /// 액터에게 데미지를 입힙니다
    /// </summary>
    /// <param name="deal">데미지 딜 구조체</param>
    /// <param name="attacker">공격하는 액터</param>
    /// <param name="spasticity">적용할 스턴 지속시간</param>
    /// <param name="absolute">절대 데미지인가 (회피 무시)</param>
    /// <param name="condition">적중 시 적용할 상태</param>
    public void Hit(Deal deal, Actor attacker = null, float spasticity = 0f, bool absolute = false, ConditionData condition = null)
    {
        if (inDeath) return;
        if (actorStats.CurrentHP < 1) return;

        bool isCrit = false;
        if (attacker != null)
        {
            float critRate = Random.Range(0f, 1f);
            if (critRate < attacker.NStat.critRate)
            {
                deal = deal * attacker.NStat.critDamage;
                isCrit = true;
            }
        }

        // 적중 이펙트 재생
        if (isCrit)
        {
            PlayHitEffect(GameConstants.CRITICAL_HIT_EFFECT, true);
        }
        else
        {
            PlayHitEffect(GameConstants.IMPACT_HIT_EFFECT, true);
        }

        // 데미지 계산
        int damage = CalculateDamage(deal, attacker);

        // 회피 처리
        if (!absolute && CheckAvoidance())
        {
            UI.Game.Manager.DamageText(Util.LocalStr("UI", "Avoid"), transform.position, dmgTxtFloor++);
            return;
        }

        // 지정된 경우 상태 적용
        if (condition != null)
            GetComponent<Actor>().AddCondition(condition, deal, attacker);

        // 경직 처리
        ApplyStiffness(spasticity);

        // 데미지 적용
        actorStats.CurrentHP -= damage;
        actorRoot?.Hit();
        GetComponent<Actor>()?.PlayAnimation("Damaged", spasticity > 0f);

        ShowDamageText(damage.ToString(), Color.white, 1f, 0f, isPlayer, isCrit);

        if (actorStats.CurrentHP < 1)
            Death();
    }

    /// <summary>
    /// 모든 수정자 적용 후 최종 데미지를 계산합니다
    /// </summary>
    private int CalculateDamage(Deal deal, Actor attacker)
    {
        int physicalDamage = deal.physics - Mathf.FloorToInt(actorStats.FinalStat.pdef);
        if (physicalDamage < 0) physicalDamage = 0;

        int magicalDamage = deal.magic - Mathf.FloorToInt(actorStats.FinalStat.mdef);
        if (magicalDamage < 0) magicalDamage = 0;

        int totalDamage = physicalDamage + magicalDamage;
        totalDamage = Mathf.FloorToInt(totalDamage * (1f - actorStats.FinalStat.dmgReduction));
        totalDamage += deal.absolute;

        // 퍼센트 기반 데미지 처리
        if (deal.hp > 0f) totalDamage += Mathf.RoundToInt(actorStats.CurrentHP * deal.hp);
        if (deal.mhp > 0f) totalDamage += Mathf.RoundToInt(actorStats.FinalStat.hp * deal.mhp);
        if (deal.lhp > 0f) totalDamage += Mathf.RoundToInt((actorStats.FinalStat.hp - actorStats.CurrentHP) * deal.lhp);

        if (totalDamage < GameConstants.MIN_DAMAGE) totalDamage = GameConstants.MIN_DAMAGE;

        // 공격자 효과 처리 (흡혈, 반사)
        HandleAttackerEffects(attacker, totalDamage);

        return totalDamage;
    }

    /// <summary>
    /// 공격자에게 발생하는 효과를 처리합니다 (흡혈, 데미지 반사)
    /// </summary>
    private void HandleAttackerEffects(Actor attacker, int damage)
    {
        if (attacker == null) return;

        // 흡혈
        if (attacker.NStat.absorb > 0f)
        {
            int absorbAmount = Mathf.FloorToInt(damage * attacker.NStat.absorb);
            if (absorbAmount < GameConstants.MIN_HEAL) absorbAmount = GameConstants.MIN_HEAL;
            attacker.GetComponent<ActorCombat>()?.Heal(absorbAmount);
        }

        // 데미지 반사
        if (actorStats.FinalStat.reflDmg > 0f)
        {
            Deal reflectionDeal = new Deal
            {
                absolute = Mathf.FloorToInt(damage * actorStats.FinalStat.reflDmg)
            };
            attacker.GetComponent<ActorCombat>()?.Hit(reflectionDeal);
        }
    }

    /// <summary>
    /// 공격이 회피되어야 하는지 확인합니다
    /// </summary>
    private bool CheckAvoidance()
    {
        if (actorStats.FinalStat.avoid > 0f)
        {
            float avoidRoll = Random.Range(0f, 1f);
            return avoidRoll < actorStats.FinalStat.avoid;
        }
        return false;
    }

    /// <summary>
    /// 경직 효과를 적용합니다
    /// </summary>
    private void ApplyStiffness(float stiffnessDuration)
    {
        stiffnessDuration -= stiffnessDuration * actorStats.FinalStat.reduceSpasticity;
        if (stiffnessDuration > 0f)
        {
            GetComponent<Actor>()?.CancelActive();
            this.spasticity = stiffnessDuration;
        }
    }

    /// <summary>
    /// 액터의 죽음을 처리합니다
    /// </summary>
    protected void Death()
    {
        if (actorStats.Life >= actorStats.FinalStat.resistDeath)
        {
            inDeath = true;
            GetComponent<Actor>()?.PlayAnimation("Death");
            OnDeath();
        }
        else
        {
            actorStats.Life++;
            PlayRevivalEffect();
        }
    }

    /// <summary>
    /// 부활 이펙트를 재생하고 부활 메커니즘을 처리합니다
    /// </summary>
    private void PlayRevivalEffect()
    {
        Effect.Play(GameConstants.REVIVAL_EFFECT, transform.position);

        if (isPlayer)
        {
            Time.timeScale = GameConstants.REVIVAL_TIME_SCALE;
            MainCamera.CurtainIn(GameConstants.REVIVAL_DURATION, () =>
            {
                Time.timeScale = 1f;
                ExecuteRevival();
                MainCamera.CurtainOut(GameConstants.REVIVAL_CURTAIN_FADE);
            });
        }
        else
        {
            StartCoroutine(Revival());
        }
    }

    /// <summary>
    /// 플레이어가 아닌 액터의 부활을 위한 코루틴
    /// </summary>
    private IEnumerator Revival()
    {
        yield return new WaitForSeconds(GameConstants.REVIVAL_DURATION);
        ExecuteRevival();
    }

    /// <summary>
    /// 부활 과정을 실행합니다
    /// </summary>
    private void ExecuteRevival()
    {
        Heal(Mathf.RoundToInt(actorStats.MaxStat.hp), true);

        // 레벨업 이펙트 생성
        Projectile levelUpEffect = Pool.GetObject<Projectile>(GameConstants.LEVELUP_PROJECTILE_POOL);
        SetupRevivalProjectile(levelUpEffect);

        // 부활 텍스트 표시
        ShowDamageText(Util.LocalStr("Stat", "resistDeath"), Color.red, GameConstants.REVIVAL_TEXT_SCALE, GameConstants.REVIVAL_TEXT_START_Y);
    }

    /// <summary>
    /// 부활 투사체 이펙트를 설정합니다
    /// </summary>
    private void SetupRevivalProjectile(Projectile projectile)
    {
        projectile.owner = GetComponent<Actor>();
        projectile.fromTransform = transform;
        projectile.target = null;
        projectile.transform.position = transform.position;
        projectile.gameObject.tag = gameObject.tag;
        projectile.condition = new ConditionData();
        projectile.deal = new Deal { physics = 1 };
        projectile.dest = Vector3.zero;
        projectile.delay = 0f;
        projectile.InitObject();
    }

    /// <summary>
    /// 지정된 위치에서 적중 이펙트를 재생합니다
    /// </summary>
    private void PlayHitEffect(string effectName, bool randomPosition = false)
    {
        var center = GetComponent<ActorCenter>();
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

    /// <summary>
    /// 적절한 포맷으로 데미지 텍스트를 표시합니다
    /// </summary>
    private void ShowDamageText(string text, Color color, float scale, float startY, bool isPlayerDamage = false, bool isCritical = false)
    {
        float now = Time.time;
        if (now - dmgTxtTime > GameConstants.DAMAGE_TEXT_INTERVAL)
        {
            dmgTxtFloor = 0;
            dmgTxtTime = now;
        }

        UI.Game.Manager.DamageText(text, transform.position, dmgTxtFloor++, isPlayerDamage, isCritical);
    }

    /// <summary>
    /// 죽음 이벤트를 처리하는 가상 메서드 (파생 클래스에서 오버라이드)
    /// </summary>
    protected virtual void OnDeath() { }
}