using UnityEngine;

public class LumenDouble_SlashState : EnemyState
{
    public enum SlashVariant
    {
        Side,
        Up,
        Down,
        Wall
    }

    private readonly Boss_LumenDouble boss;
    private SlashVariant variant = SlashVariant.Side;
    private float elapsed;
    private bool hitboxActivated;
    private bool hitboxDeactivated;
    private EnemyMeleeHitbox activeHitbox;
    private string activeBool = "slashSide";

    private const float WindupTime = 0.05f;
    private const float ActiveEndTime = 0.20f;
    private const float TotalDuration = 0.34f;

    public LumenDouble_SlashState(Boss_LumenDouble boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public void Prepare(SlashVariant slashVariant)
    {
        variant = slashVariant;
    }

    public override void Enter()
    {
        elapsed = 0f;
        hitboxActivated = false;
        hitboxDeactivated = false;
        boss.FaceTarget();

        switch (variant)
        {
            case SlashVariant.Up:
                activeBool = "slashUp";
                activeHitbox = boss.UpSlashHitbox;
                break;
            case SlashVariant.Down:
                activeBool = "slashDown";
                activeHitbox = boss.DownSlashHitbox;
                break;
            case SlashVariant.Wall:
                activeBool = "wallSlash";
                activeHitbox = boss.SideSlashHitbox;
                break;
            case SlashVariant.Side:
            default:
                activeBool = Random.value < 0.5f ? "slashSide" : "slashAlt";
                activeHitbox = boss.SideSlashHitbox;
                break;
        }

        boss.SetAnimBoolSafe(activeBool, true);
        if (boss.Profile != null) boss.PlayCue(boss.Profile.slashCue);
    }

    public override void Exit()
    {
        boss.SetAnimBoolSafe(activeBool, false);
        activeHitbox?.Deactivate();
        if (boss.SlashVfxAnim != null) boss.SlashVfxAnim.gameObject.SetActive(false);
        base.Exit();
    }

    public override void Update()
    {
        elapsed += Time.deltaTime;
        base.Update();

        if (!hitboxActivated && elapsed >= WindupTime)
        {
            hitboxActivated = true;
            float dmg = boss.Profile != null ? boss.Profile.slashDamage : 1f;
            activeHitbox?.Activate(dmg);
            if (boss.SlashVfxAnim != null)
            {
                boss.SlashVfxAnim.gameObject.SetActive(true);
                boss.SlashVfxAnim.Play(activeBool, 0, 0f);
            }
        }

        if (hitboxActivated && !hitboxDeactivated && elapsed >= ActiveEndTime)
        {
            hitboxDeactivated = true;
            activeHitbox?.Deactivate();
        }

        if (elapsed >= TotalDuration)
        {
            stateMachine.ChangeState(boss.NeutralState);
        }
    }
}
