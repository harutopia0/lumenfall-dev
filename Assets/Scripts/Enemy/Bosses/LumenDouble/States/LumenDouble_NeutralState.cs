using System.Collections.Generic;
using UnityEngine;

public class LumenDouble_NeutralState : EnemyState
{
    private enum ActionKind
    {
        Slash,
        UpSlash,
        DashClose,
        DashAway,
        BladeArt,
        Fireball,
        JumpDive,
        Dive,
        Wail,
        SuperDash,
        Focus
    }

    private readonly Boss_LumenDouble boss;
    private float decisionTimer;
    private float landAnimTimer;
    private bool wasGrounded;
    private bool usedAirDoubleJump;
    private string currentLocomotionBool = "idle";
    private int moveMode;
    private ActionKind lastAction = ActionKind.Slash;
    private int repeatCount;

    public LumenDouble_NeutralState(Boss_LumenDouble boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        LumenDoubleProfileSO p = boss.Profile;
        float minD = p != null ? p.decisionIntervalMin : 0.65f;
        float maxD = p != null ? p.decisionIntervalMax : 1.15f;
        float mult = (p != null && boss.IsPhase2) ? p.phase2DecisionSpeedMultiplier : 1f;
        decisionTimer = Random.Range(minD, maxD) * mult;

        usedAirDoubleJump = false;
        wasGrounded = boss.groundDetected;
        landAnimTimer = 0f;
        moveMode = 0;
        currentLocomotionBool = "idle";
        boss.SetExclusiveAnimBool("idle");
    }

    public override void Exit()
    {
        boss.ClearAllAnimBools();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb == null) return;

        Transform target = boss.ResolveTarget();
        LumenDoubleProfileSO p = boss.Profile;
        float speed = p != null ? p.runSpeed : 8.5f;
        float minRange = p != null ? p.preferredMinRange : 2.8f;
        float maxRange = p != null ? p.preferredMaxRange : 7.5f;

        if (target == null)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            UpdateLocomotionAnims(0f);
            return;
        }

        float dx = target.position.x - boss.transform.position.x;
        float absDx = Mathf.Abs(dx);
        boss.FaceTarget(0.35f);

        float approachThreshold = moveMode > 0 ? maxRange - 0.8f : maxRange;
        float retreatThreshold = moveMode < 0 ? minRange * 0.65f + 0.8f : minRange * 0.65f;

        if (absDx > approachThreshold) moveMode = 1;
        else if (absDx < retreatThreshold) moveMode = -1;
        else moveMode = 0;

        float moveX = 0f;
        if (moveMode > 0)
        {
            moveX = Mathf.Sign(dx) * speed;
        }
        else if (moveMode < 0)
        {
            moveX = -Mathf.Sign(dx) * speed * 0.82f;
        }

        if (boss.UseArenaBounds && boss.ArenaBounds.IsResolved)
        {
            if (boss.transform.position.x <= boss.ArenaBounds.MinX + 0.5f && moveX < 0f) moveX = 0f;
            if (boss.transform.position.x >= boss.ArenaBounds.MaxX - 0.5f && moveX > 0f) moveX = 0f;
        }

        rb.linearVelocity = new Vector2(moveX, rb.linearVelocity.y);

        if (boss.groundDetected)
        {
            usedAirDoubleJump = false;
        }
        else if (p != null && p.allowWallCling && boss.wallDetected && rb.linearVelocity.y < 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -p.wallSlideSpeed));
        }

        UpdateLocomotionAnims(moveX);
    }

    private void UpdateLocomotionAnims(float moveX)
    {
        bool grounded = boss.groundDetected;
        if (grounded && !wasGrounded)
        {
            landAnimTimer = 0.14f;
        }
        wasGrounded = grounded;

        if (landAnimTimer > 0f)
        {
            landAnimTimer -= Time.fixedDeltaTime;
        }

        LumenDoubleProfileSO p = boss.Profile;
        bool wallSliding = !grounded && p != null && p.allowWallCling && boss.wallDetected && rb.linearVelocity.y <= 0.1f;

        string desired;
        if (wallSliding)
        {
            desired = "wallSlide";
        }
        else if (!grounded)
        {
            float vy = rb.linearVelocity.y;
            if (vy > 1.2f) desired = "jump";
            else if (vy < -0.5f) desired = "fall";
            else desired = (currentLocomotionBool == "jump" || currentLocomotionBool == "fall") ? currentLocomotionBool : "fall";
        }
        else if (landAnimTimer > 0f)
        {
            desired = "land";
        }
        else if (Mathf.Abs(moveX) > 0.25f)
        {
            desired = "run";
        }
        else
        {
            desired = "idle";
        }

        if (desired != currentLocomotionBool)
        {
            currentLocomotionBool = desired;
            boss.SetExclusiveAnimBool(desired);
        }
    }

    public override void Update()
    {
        base.Update();
        if (stateMachine.currentState != this) return;
        if (boss.TryTriggerPhase2Transition()) return;

        Transform target = boss.ResolveTarget();
        if (target == null) return;

        if (boss.QueuedFollowUp == Boss_LumenDouble.LumenDoubleComboFollowUp.Dive
            && !boss.groundDetected
            && rb != null
            && rb.linearVelocity.y <= 3.5f)
        {
            if (boss.TryConsumeQueuedFollowUp()) return;
        }

        LumenDoubleProfileSO p = boss.Profile;
        float dy = target.position.y - boss.transform.position.y;
        if (dy > 2.2f && rb != null && boss.QueuedFollowUp == Boss_LumenDouble.LumenDoubleComboFollowUp.None)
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
                if (boss.WingsVfxAnim != null)
                {
                    boss.WingsVfxAnim.gameObject.SetActive(true);
                    boss.WingsVfxAnim.Play(0, 0, 0f);
                }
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

        Player playerComp = target.GetComponent<Player>();
        bool playerHealing = playerComp != null &&
            (playerComp.CurrentState == playerComp.lumenMendChargeState
             || playerComp.CurrentState == playerComp.lumenMendGetState
             || playerComp.CurrentState == playerComp.lumenMendGetOnceState);

        List<ActionKind> candidates = new List<ActionKind>(12);

        // Reactive anti-air when Player jumps above
        if (dy > 1.8f && dx <= 3.4f)
        {
            if (p != null && p.allowWail)
            {
                candidates.Add(ActionKind.Wail);
                candidates.Add(ActionKind.Wail);
            }
            candidates.Add(ActionKind.UpSlash);
            candidates.Add(ActionKind.UpSlash);
        }

        // Reactive point-blank escape / counter
        if (dx < 2.2f && boss.groundDetected)
        {
            if (Time.time >= boss.NextDashAllowedTime)
            {
                candidates.Add(ActionKind.DashAway);
            }
            if (p != null && (p.allowCycloneSlash || p.allowGreatSlash))
            {
                candidates.Add(ActionKind.BladeArt);
            }
            if (p != null && p.allowWail)
            {
                candidates.Add(ActionKind.Wail);
            }
            candidates.Add(ActionKind.Slash);
        }
        else if (dx <= 4.0f)
        {
            candidates.Add(ActionKind.Slash);
            candidates.Add(ActionKind.Slash);
        }

        // Punish healing or distant Player
        if (playerHealing || dx >= 7.5f)
        {
            if (p != null && p.allowSuperDash && boss.groundDetected)
            {
                candidates.Add(ActionKind.SuperDash);
                if (playerHealing) candidates.Add(ActionKind.SuperDash);
            }
            if (p != null && p.allowFireball)
            {
                candidates.Add(ActionKind.Fireball);
                candidates.Add(ActionKind.Fireball);
            }
            if (Time.time >= boss.NextDashAllowedTime)
            {
                candidates.Add(ActionKind.DashClose);
                candidates.Add(ActionKind.DashClose);
            }
        }
        else
        {
            if (Time.time >= boss.NextDashAllowedTime && dx > 5.2f)
            {
                candidates.Add(ActionKind.DashClose);
            }
            if (p != null && p.allowFireball && dx >= 4.2f)
            {
                candidates.Add(ActionKind.Fireball);
            }
        }

        if (p != null && (p.allowDashSlash || p.allowCycloneSlash || p.allowGreatSlash))
        {
            candidates.Add(ActionKind.BladeArt);
        }

        if (p != null && p.allowDive)
        {
            if (!boss.groundDetected || dy < -1.0f)
            {
                candidates.Add(ActionKind.Dive);
            }
            else if (dx <= 6.0f && rb != null)
            {
                candidates.Add(ActionKind.JumpDive);
            }
        }

        if (p != null && p.allowWail && dx <= 4.5f && dy >= -0.5f)
        {
            candidates.Add(ActionKind.Wail);
        }

        if (p != null && boss.groundDetected && boss.Health != null
            && boss.FocusHealsUsed < p.maxFocusHeals
            && (boss.Health.CurrentHp / Mathf.Max(1f, boss.Health.MaxHp)) <= p.focusHpThresholdRatio
            && dx >= 5.5f && !playerHealing)
        {
            candidates.Add(ActionKind.Focus);
        }

        if (candidates.Count == 0)
        {
            candidates.Add(dx <= 4.5f ? ActionKind.Slash : ActionKind.Fireball);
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

        float comboChance = boss.IsPhase2 && p != null ? p.phase2ComboChance : 0.30f;
        bool queueCombo = Random.value < comboChance;

        switch (picked)
        {
            case ActionKind.UpSlash:
                boss.SlashState.Prepare(LumenDouble_SlashState.SlashVariant.Up);
                stateMachine.ChangeState(boss.SlashState);
                break;

            case ActionKind.Slash:
                LumenDouble_SlashState.SlashVariant variant = LumenDouble_SlashState.SlashVariant.Side;
                if (dy > 1.8f && dx < 2.6f) variant = LumenDouble_SlashState.SlashVariant.Up;
                else if (!boss.groundDetected && dy < -1.2f && dx < 2.4f) variant = LumenDouble_SlashState.SlashVariant.Down;
                else if (p != null && p.allowWallCling && boss.wallDetected && !boss.groundDetected) variant = LumenDouble_SlashState.SlashVariant.Wall;
                boss.SlashState.Prepare(variant);
                stateMachine.ChangeState(boss.SlashState);
                break;

            case ActionKind.DashClose:
                boss.NextDashAllowedTime = Time.time + (p != null ? p.dashCooldown : 2.6f);
                Boss_LumenDouble.LumenDoubleComboFollowUp closeFollow = Boss_LumenDouble.LumenDoubleComboFollowUp.None;
                if (queueCombo)
                {
                    closeFollow = boss.CanUseBladeArt(LumenDoubleBladeArt.DashSlash) && Random.value < 0.45f
                        ? Boss_LumenDouble.LumenDoubleComboFollowUp.GaleRend
                        : Boss_LumenDouble.LumenDoubleComboFollowUp.SideSlash;
                }
                boss.DashState.Prepare(dashAway: false, closeFollow);
                stateMachine.ChangeState(boss.DashState);
                break;

            case ActionKind.DashAway:
                boss.NextDashAllowedTime = Time.time + (p != null ? p.dashCooldown : 2.6f);
                Boss_LumenDouble.LumenDoubleComboFollowUp awayFollow = Boss_LumenDouble.LumenDoubleComboFollowUp.None;
                if (queueCombo && p != null && p.allowFireball)
                {
                    awayFollow = Boss_LumenDouble.LumenDoubleComboFollowUp.Fireball;
                }
                boss.DashState.Prepare(dashAway: true, awayFollow);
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
                if (queueCombo && Time.time >= boss.NextDashAllowedTime && dx > 5.0f)
                {
                    boss.QueuedFollowUp = Boss_LumenDouble.LumenDoubleComboFollowUp.DashClose;
                }
                boss.SpellCastState.Prepare(LumenDouble_SpellCastState.SpellKind.Fireball);
                stateMachine.ChangeState(boss.SpellCastState);
                break;

            case ActionKind.JumpDive:
                if (rb != null)
                {
                    float jv = p != null ? p.jumpVelocity : 18f;
                    rb.linearVelocity = new Vector2(Mathf.Sign(target.position.x - boss.transform.position.x) * (p != null ? p.runSpeed : 8.5f), jv);
                    boss.PlayCue(p != null ? p.jumpCue : default);
                    boss.QueuedFollowUp = Boss_LumenDouble.LumenDoubleComboFollowUp.Dive;
                }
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
