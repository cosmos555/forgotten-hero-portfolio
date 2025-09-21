using UnityEngine;

/// <summary>
/// 게임 전역 상수 및 설정 값들
/// </summary>
public static class GameConstants
{
    #region 시간 상수
    /// <summary>
    /// 표준 프레임 지연 시간 (초)
    /// </summary>
    public const float FRAME_DELAY = 0.016f;

    /// <summary>
    /// 스킬이 사용되지 않았을 때의 기본 사용 시간
    /// </summary>
    public const float UNUSED_SKILL_TIME = -999f;

    /// <summary>
    /// 데미지 텍스트 표시 간격
    /// </summary>
    public const float DAMAGE_TEXT_INTERVAL = 0.6f;

    /// <summary>
    /// 부활 효과 지속 시간
    /// </summary>
    public const float REVIVAL_DURATION = 1.33f;

    /// <summary>
    /// 부활 중 시간 배율
    /// </summary>
    public const float REVIVAL_TIME_SCALE = 0.6f;

    /// <summary>
    /// 부활 후 커튼 페이드 아웃 지속 시간
    /// </summary>
    public const float REVIVAL_CURTAIN_FADE = 0.6f;
    #endregion

    #region 전투 상수
    /// <summary>
    /// 가할 수 있는 최소 데미지
    /// </summary>
    public const int MIN_DAMAGE = 1;

    /// <summary>
    /// 최소 힐링 양
    /// </summary>
    public const int MIN_HEAL = 1;

    /// <summary>
    /// 다중 발사체 사용 시 기본 발사체 각도
    /// </summary>
    public const float DEFAULT_PROJECTILE_ANGLE = 15f;

    /// <summary>
    /// 발사체 퍼뜨리기를 위한 전체 원 각도
    /// </summary>
    public const float FULL_CIRCLE_ANGLE = 360f;

    /// <summary>
    /// 프레임마다 힘 감소 계수
    /// </summary>
    public const float FORCE_REDUCTION_FACTOR = 2f;
    #endregion

    #region UI 상수
    /// <summary>
    /// 힐링용 데미지 텍스트 크기
    /// </summary>
    public const float HEAL_TEXT_SCALE = 0.4f;

    /// <summary>
    /// 힐 텍스트 시작 Y 위치
    /// </summary>
    public const float HEAL_TEXT_START_Y = 0.8f;

    /// <summary>
    /// HP 증가용 데미지 텍스트 크기
    /// </summary>
    public const float HP_UP_TEXT_SCALE = 0.4f;

    /// <summary>
    /// HP 증가 텍스트 시작 Y 위치
    /// </summary>
    public const float HP_UP_TEXT_START_Y = 0.8f;

    /// <summary>
    /// 부활 텍스트 크기
    /// </summary>
    public const float REVIVAL_TEXT_SCALE = 0.5f;

    /// <summary>
    /// 부활 텍스트 시작 Y 위치
    /// </summary>
    public const float REVIVAL_TEXT_START_Y = 0f;
    #endregion

    #region 이동 상수
    /// <summary>
    /// 굴리기 이동용 Y 오프셋
    /// </summary>
    public const float ROLL_Y_OFFSET = 0.5f;

    /// <summary>
    /// 굴리기용 공격 시간 나눠수
    /// </summary>
    public const float ROLL_TIME_DIVISOR = 6f;
    #endregion

    #region 효과 이름
    /// <summary>
    /// 힐링 효과 이름
    /// </summary>
    public const string HEALING_EFFECT = "Healing_V5";

    /// <summary>
    /// 하트 버프 효과 이름
    /// </summary>
    public const string HEART_BUFF_EFFECT = "Heart_Buff_V2";

    /// <summary>
    /// 크리티컬 히트 효과 이름
    /// </summary>
    public const string CRITICAL_HIT_EFFECT = "CriticalHit";

    /// <summary>
    /// 임팩트 히트 효과 이름
    /// </summary>
    public const string IMPACT_HIT_EFFECT = "Impact_Hit_Lv2";

    /// <summary>
    /// 부활 효과 이름
    /// </summary>
    public const string REVIVAL_EFFECT = "Revival";
    #endregion

    #region 풀 오브젝트 이름
    /// <summary>
    /// 데미지 텍스트 풀 오브젝트 이름
    /// </summary>
    public const string DAMAGE_TEXT_POOL = "DamageText";

    /// <summary>
    /// 레벨업 발사체 풀 오브젝트 이름
    /// </summary>
    public const string LEVELUP_PROJECTILE_POOL = "Levelup";

    /// <summary>
    /// 전단계 발사체 풀 오브젝트 이름
    /// </summary>
    public const string PRE_PROJECTILE_POOL = "PreProjectile";
    #endregion

    #region 상태효과 이름
    /// <summary>
    /// 시전 상태효과 이름
    /// </summary>
    public const string CASTING_CONDITION = "Casting";
    #endregion
}