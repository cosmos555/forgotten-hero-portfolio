using UnityEngine;

/// <summary>
/// 액터의 이동, 방향, 외부 힘을 처리합니다
/// </summary>
public class ActorMovement : MonoBehaviour
{
    [SerializeField]
    protected Vector2 moveDirection = Vector2.zero;

    [SerializeField]
    protected Vector2 lastMoveDirection = Vector2.zero;

    [SerializeField]
    protected Vector3 externalForce = Vector3.zero;

    [SerializeField]
    protected bool isFixed = false;

    private ActorStats actorStats;
    private ActorCombat actorCombat;
    private ActorRoot actorRoot;

    /// <summary>
    /// 현재 이동 방향
    /// </summary>
    public Vector2 MoveDirection
    {
        get => moveDirection;
        set => moveDirection = value;
    }

    /// <summary>
    /// 마지막 0이 아닌 이동 방향 (바라보는 방향 유지용)
    /// </summary>
    public Vector2 LastMoveDirection
    {
        get => lastMoveDirection;
        set => lastMoveDirection = value;
    }

    /// <summary>
    /// 액터에게 적용된 외부 힘 (넘어뜨리기 등)
    /// </summary>
    public Vector3 ExternalForce
    {
        get => externalForce;
        set => externalForce = value;
    }

    /// <summary>
    /// 액터의 위치가 고정되어 있는가 (이동 불가)?
    /// </summary>
    public bool IsFixed
    {
        get => isFixed;
        set => isFixed = value;
    }

    /// <summary>
    /// 액터가 현재 이동 중인가?
    /// </summary>
    public bool IsMoving => moveDirection != Vector2.zero;

    /// <summary>
    /// 현재 이동 속도
    /// </summary>
    public float CurrentMoveSpeed => actorStats?.FinalStat.moveSpeed ?? 0f;

    private void Awake()
    {
        actorStats = GetComponent<ActorStats>();
        actorCombat = GetComponent<ActorCombat>();
        actorRoot = GetComponent<ActorRoot>();
    }

    private void Update()
    {
        HandleMovement();
        HandleExternalForces();
        UpdateFacingDirection();
        UpdateAnimations();
    }

    /// <summary>
    /// 일반적인 이동 입력을 처리합니다
    /// </summary>
    private void HandleMovement()
    {
        // 이동이 허용되는지 확인
        if (!CanMove()) return;

        // 이동 적용
        if (moveDirection != Vector2.zero)
        {
            Vector3 movement = moveDirection * Time.deltaTime * CurrentMoveSpeed;
            transform.localPosition += movement;
            lastMoveDirection = moveDirection;
        }
    }

    /// <summary>
    /// 액터가 현재 이동할 수 있는지 확인합니다
    /// </summary>
    private bool CanMove()
    {
        if (actorStats?.CurrentHP <= 0) return false;
        if (actorCombat?.InDeath == true) return false;
        if (actorCombat?.Stun == true) return false;
        if (actorCombat?.InCast == true) return false;
        if (isFixed) return false;
        if (actorCombat?.Spasticity > 0f) return false;

        return true;
    }

    /// <summary>
    /// 외부 힘을 처리합니다 (넘어뜨리기, 밀어내기 효과)
    /// </summary>
    private void HandleExternalForces()
    {
        if (externalForce != Vector3.zero)
        {
            transform.localPosition += externalForce;
            externalForce /= GameConstants.FORCE_REDUCTION_FACTOR;

            // 매우 작은 힘 중지
            if (externalForce.magnitude < 0.01f)
            {
                externalForce = Vector3.zero;
            }
        }
    }

    /// <summary>
    /// 이동 또는 타겟에 따라 바라보는 방향을 업데이트합니다
    /// </summary>
    private void UpdateFacingDirection()
    {
        if (!CanMove()) return;

        float direction = 0f;

        // 바라보는 방향 결정
        if (moveDirection != Vector2.zero)
        {
            direction = moveDirection.x;
        }
        else if (actorCombat?.Target != null)
        {
            if (actorCombat.Target.gameObject.activeSelf && actorCombat.Target.hp > 0)
            {
                direction = actorCombat.Target.transform.position.x - transform.position.x;
            }
        }

        // 시각적 표현에 방향 적용
        if (direction != 0f)
        {
            actorRoot?.SetDirection(direction);
        }
    }

    /// <summary>
    /// 이동 애니메이션을 업데이트합니다
    /// </summary>
    private void UpdateAnimations()
    {
        if (!CanMove()) return;

        if (IsMoving)
        {
            GetComponent<Actor>()?.PlayAnimation("Move");
        }
        else
        {
            GetComponent<Actor>()?.PlayAnimation("Idle");
        }
    }

    /// <summary>
    /// 액터에게 넘어뜨리기 힘을 적용합니다
    /// </summary>
    /// <param name="force">적용할 힘 벡터</param>
    /// <param name="duration">힘의 지속시간 (선택사항)</param>
    public void ApplyKnockback(Vector3 force, float duration = 0f)
    {
        externalForce += force;

        if (duration > 0f)
        {
            // 지속시간이 지정되면 코루틴을 구현하여
            // 시간에 따라 자동으로 힘을 감소시킬 수 있음
            StartCoroutine(ReduceForceOverTime(duration));
        }
    }

    /// <summary>
    /// 특정 방향으로 넘어뜨리기를 적용합니다
    /// </summary>
    /// <param name="direction">넘어뜨리기 방향 (정규화됨)</param>
    /// <param name="strength">넘어뜨리기 강도</param>
    public void ApplyKnockback(Vector2 direction, float strength)
    {
        Vector3 force = direction.normalized * strength;
        ApplyKnockback(force);
    }

    /// <summary>
    /// 모든 이동을 즉시 중지합니다
    /// </summary>
    public void StopMovement()
    {
        moveDirection = Vector2.zero;
        externalForce = Vector3.zero;
    }

    /// <summary>
    /// 액터를 특정 위치로 순간이동시킵니다
    /// </summary>
    /// <param name="position">목표 위치</param>
    public void Teleport(Vector3 position)
    {
        transform.position = position;
        StopMovement();
    }

    /// <summary>
    /// 액터를 현재 위치에서 상대적으로 이동시킵니다
    /// </summary>
    /// <param name="offset">현재 위치로부터의 오프셋</param>
    public void MoveRelative(Vector3 offset)
    {
        if (CanMove())
        {
            transform.localPosition += offset;
        }
    }

    /// <summary>
    /// 검증과 함께 이동 방향을 설정합니다
    /// </summary>
    /// <param name="direction">새로운 이동 방향</param>
    public void SetMoveDirection(Vector2 direction)
    {
        if (CanMove())
        {
            moveDirection = direction;
        }
    }

    /// <summary>
    /// 액터가 특정 위치로 이동할 수 있는지 확인합니다
    /// </summary>
    /// <param name="targetPosition">확인할 위치</param>
    /// <returns>이동이 가능하면 true</returns>
    public bool CanMoveTo(Vector3 targetPosition)
    {
        if (!CanMove()) return false;

        // 여기에 추가 검사를 추가할 수 있음:
        // - 충돌 감지
        // - 경계 검사
        // - 지형 검증

        return true;
    }

    /// <summary>
    /// 목표 위치까지의 거리를 가져옵니다
    /// </summary>
    /// <param name="targetPosition">목표 위치</param>
    /// <returns>목표까지의 거리</returns>
    public float GetDistanceTo(Vector3 targetPosition)
    {
        return Vector3.Distance(transform.position, targetPosition);
    }

    /// <summary>
    /// 목표 위치로의 방향을 가져옵니다
    /// </summary>
    /// <param name="targetPosition">목표 위치</param>
    /// <returns>정규화된 방향 벡터</returns>
    public Vector2 GetDirectionTo(Vector3 targetPosition)
    {
        Vector3 direction = targetPosition - transform.position;
        return direction.normalized;
    }

    /// <summary>
    /// 시간에 따라 힘을 감소시키는 코루틴
    /// </summary>
    private System.Collections.IEnumerator ReduceForceOverTime(float duration)
    {
        Vector3 initialForce = externalForce;
        float elapsed = 0f;

        while (elapsed < duration && externalForce.magnitude > 0.01f)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / duration;
            externalForce = Vector3.Lerp(initialForce, Vector3.zero, progress);
            yield return null;
        }

        externalForce = Vector3.zero;
    }

    /// <summary>
    /// 액터가 목표의 범위 내에 있는지 확인합니다
    /// </summary>
    /// <param name="target">목표 위치</param>
    /// <param name="range">확인할 범위</param>
    /// <returns>범위 내에 있으면 true</returns>
    public bool IsInRange(Vector3 target, float range)
    {
        return GetDistanceTo(target) <= range;
    }

    /// <summary>
    /// 현재 이동 속도로 목표 위치를 향해 이동합니다
    /// </summary>
    /// <param name="targetPosition">이동할 목표 위치</param>
    /// <param name="stopDistance">이동을 멈출 거리</param>
    public void MoveTowards(Vector3 targetPosition, float stopDistance = 0.1f)
    {
        if (!CanMove()) return;

        float distance = GetDistanceTo(targetPosition);
        if (distance <= stopDistance)
        {
            moveDirection = Vector2.zero;
            return;
        }

        Vector2 direction = GetDirectionTo(targetPosition);
        SetMoveDirection(direction);
    }
}