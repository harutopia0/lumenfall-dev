using System;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Holds the player stationary and invulnerable while an NPC dialogue box is open,
/// then either returns to <c>Idle</c> or executes a post-dialogue callback (such as Cantor granting Astral Wail).
/// </summary>
public class Player_DialogueLockState : PlayerState
{
    private Vector3 npcPosition;
    private string activeDialogueId;
    private Action onDialogueFinished;
    private bool subscribed;

    public override bool CanGaleStepDuringState => false;

    public Player_DialogueLockState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Configures target NPC position and dialogue identifier before entering the state.
    /// </summary>
    public void Configure(Vector3 speakerPosition, string dialogueId, Action onFinished = null)
    {
        npcPosition = speakerPosition;
        activeDialogueId = dialogueId ?? string.Empty;
        onDialogueFinished = onFinished;
    }

    public override void Enter()
    {
        base.Enter();

        player.bladeArts?.CancelCharge();
        player.ResetLook();
        player.SetVelocity(0f, 0f);

        if (Mathf.Abs(npcPosition.x - player.transform.position.x) > 0.05f)
        {
            player.HandleFlip(npcPosition.x - player.transform.position.x);
        }

        EventBus.Subscribe<DialogueEndedEvent>(OnDialogueEnded);
        subscribed = true;
    }

    public override void Exit()
    {
        base.Exit();

        if (subscribed)
        {
            EventBus.Unsubscribe<DialogueEndedEvent>(OnDialogueEnded);
            subscribed = false;
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    private void OnDialogueEnded(DialogueEndedEvent evt)
    {
        if (!string.IsNullOrEmpty(activeDialogueId) && evt.DialogueId != activeDialogueId)
        {
            return;
        }

        Action callback = onDialogueFinished;
        onDialogueFinished = null;

        if (callback != null)
        {
            callback.Invoke();
            if (stateMachine.currentState == this)
            {
                stateMachine.ChangeState(player.idleState);
            }
        }
        else
        {
            stateMachine.ChangeState(player.idleState);
        }
    }
}
