using System.Collections.Generic;
using UnityEngine;

public class LumenDouble_NeutralState : EnemyState
{
    private enum ActionKind
    {
        Slash,
        Dash,
        BladeArt,
        Fireball,
        Dive,
        Wail,
        SuperDash,
        Focus
    }

    private readonly Boss_LumenDouble boss;
    private float decisionTimer;
    private bool usedAirDoubleJump;
    private ActionKind lastAction = ActionKind.Slash;
    private int repeatCount;

    public LumenDouble_NeutralState(Boss_LumenDouble boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        base.Enter();
        LumenDoubleProfileSO p = boss.Profile;
        float minD = p != null ? p.decisionIntervalMin : 0.35f;
        float maxD = p != null ? p.decisionIntervalMax : 0.75f;
        decisionTimer = Random.Range(minD, maxD);
        usedAirDoubleJump = false;
        boss.SetAnimBoolSafe("run", false);
    }

    public override void Exit()
    {
        boss.SetAnimBoolSafe("run", false);
        base.Exit();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb == null) return;

        Transform target = boss.ResolveTarget();
        LumenDoubleProfileSO p = boss.Profile;
        float speed = p != null ? p.runSpeed : 8.5f;
        float minRange = p != null ? p.preferredMinRange : 2.6f;
        float maxRange = p != null ? p.preferredMaxRange : 7.5f;

        if (target == null)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            boss.SetAnimBoolSafe("run", false);
            return;
        }

        float dx = target.position.x - boss.transform.position.x;
        float absDx = Mathf.Abs(dx);
        boss.FaceTarget();

        float moveX = 0f;
        if (absDx > maxRange)
        {
            moveX = Mathf.Sign(dx) * speed;
        }
        else if (absDx < minRange * 0.65f)
        {
            moveX = -Mathf.Sign(dx) * speed * 0.85f;
        }

        if (boss.UseArenaBounds && boss.ArenaBounds.IsResolved)
        {
            if (boss.transform.position.x <= boss.ArenaBounds.MinX + 0.5f && moveX < 0f) moveX = 0f;
            if (boss.transform.position.x >= boss.ArenaBounds.MaxX - 0.5f && moveX > 0f) moveX = 0f;
        }

        rb.linearVelocity = new Vector2(moveX, rb.linearVelocity.y);
        boss.SetAnimBoolSafe("run", Mathf.Abs(moveX) > 0.2f && boss.groundDetected);

        if (boss.groundDetected)
        {
            usedAirDoubleJump = false;
        }
        else if (p != null && p.allowWallCling && boss.wallDetected && rb.linearVelocity.y < 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -p.wallSlideSpeed));
        }
    }

    public override void Update()
    {
        base.Update();
        if (stateMachine.currentState != this) return;

        Transform target = boss.ResolveTarget();
        if (target == null) return;

        // Opportunistic jump / double jump when player is elevated
        LumenDoubleProfileSO p = boss.Profile;
        float dy = target.position.y - boss.transform.position.y;
        if (dy > 2.2f && rb != null)
        {
            if (boss.groundDetected && Random.value < 0.03f)
            {
                float jv = p != null ? p.jumpVelocity : 18f;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jv);
                boss.PlayCue(p != null ? p.jumpCue : default);
            }
            else if (!boss.groundDetected && !usedAirDoubleJump && rb.linearVelocity.y < 1f && Random.value < 0.04f)
            {
                usedAirDoubleJump = true;
                float djv = p != null ? p.doubleJumpVelocity : 16.5f;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, djv);
                boss.PlayCue(p != null ? p.doubleJumpCue : default);
            }
        }

        decisionTimer -= Time.deltaTime;
        if (decisionTimer > 0f) return;

        ChooseNextAttack(target);
    }

    private void ChooseNextAttack(Transform target)
    {
        LumenDoubleProfileSO p = boss.Profile;
        float dx = Mathf.Abs(target.position.x - boss.transform.position.x);
        float dy = target.position.y - boss.transform.position.y;

        List<ActionKind> candidates = new List<ActionKind>(8);

        if (dx <= 3.6f)
        {
            candidates.Add(ActionKind.Slash);
            candidates.Add(ActionKind.Slash);
        }

        candidates.Add(ActionKind.Dash);

        if (p != null && (p.allowDashSlash || p.allowCycloneSlash || p.allowGreatSlash))
        {
            candidates.Add(ActionKind.BladeArt);
        }

        if (p != null && p.allowFireball && dx >= 3.2f)
        {
            candidates.Add(ActionKind.Fireball);
        }

        if (p != null && p.allowDive && (dy < -1.0f || !boss.groundDetected || dx <= 5.5f))
        {
            candidates.Add(ActionKind.Dive);
        }

        if (p != null && p.allowWail && dx <= 4.5f && dy >= -0.5f)
        {
            candidates.Add(ActionKind.Wail);
        }

        if (p != null && p.allowSuperDash && boss.groundDetected && dx >= 6.5f)
        {
            candidates.Add(ActionKind.SuperDash);
        }

        if (p != null && boss.groundDetected && boss.Health != null
            && boss.FocusHealsUsed < p.maxFocusHeals
            && (boss.Health.CurrentHp / Mathf.Max(1f, boss.Health.MaxHp)) <= p.focusHpThresholdRatio
            && dx >= 5.5f)
        {
            candidates.Add(ActionKind.Focus);
        }

        if (candidates.Count == 0)
        {
            candidates.Add(ActionKind.Slash);
        }

        ActionKind picked = candidates[Random.Range(0, candidates.Count)];
        if (picked == lastAction && repeatCount >= 1 && candidates.Count > 1)
        {
            for (int i = 0; i < 4; i++)
            {
                ActionKind alt = candidates[Random.Range(0, candidates.Count)];
                if (alt != lastAction)
                {
                    picked = alt;
                    break;
                }
            }
        }

        if (picked == lastAction) repeatCount++;
        else { lastAction = picked; repeatCount = 0; }

        switch (picked)
        {
            case ActionKind.Slash:
                LumenDouble_SlashState.SlashVariant variant = LumenDouble_SlashState.SlashVariant.Side;
                if (dy > 1.8f && dx < 2.2f) variant = LumenDouble_SlashState.SlashVariant.Up;
                else if (!boss.groundDetected && dy < -1.2f && dx < 2.4f) variant = LumenDouble_SlashState.SlashVariant.Down;
                else if (p != null && p.allowWallCling && boss.wallDetected && !boss.groundDetected) variant = LumenDouble_SlashState.SlashVariant.Wall;
                boss.SlashState.Prepare(variant);
                stateMachine.ChangeState(boss.SlashState);
                break;

            case ActionKind.Dash:
                stateMachine.ChangeState(boss.DashState);
                break;

            case ActionKind.BladeArt:
                LumenDoubleBladeArt art = boss.PickAllowedBladeArt();
                if (art != LumenDoubleBladeArt.None)
                {
                    boss.BladeArtState.Prepare(art);
                    stateMachine.ChangeState(boss.BladeArtState);
                }
                else
                {
                    boss.SlashState.Prepare(LumenDouble_SlashState.SlashVariant.Side);
                    stateMachine.ChangeState(boss.SlashState);
                }
                break;

            case ActionKind.Fireball:
                boss.SpellCastState.Prepare(LumenDouble_SpellCastState.SpellKind.Fireball);
                stateMachine.ChangeState(boss.SpellCastState);
                break;

            case ActionKind.Dive:
                boss.SpellCastState.Prepare(LumenDouble_SpellCastState.SpellKind.Dive);
                stateMachine.ChangeState(boss.SpellCastState);
                break;

            case ActionKind.Wail:
                boss.SpellCastState.Prepare(LumenDouble_SpellCastState.SpellKind.Wail);
                stateMachine.ChangeState(boss.SpellCastState);
                break;

            case ActionKind.SuperDash:
                stateMachine.ChangeState(boss.SuperDashState);
                break;

            case ActionKind.Focus:
                stateMachine.ChangeState(boss.FocusState);
                break;
        }
    }
}
