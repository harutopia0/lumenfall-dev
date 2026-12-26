using UnityEngine;

/// <summary>
/// World interactable attached to Echo Shrine <see cref="Boss_LumenDouble"/> encounters.
/// Displays a <c>CHALLENGE</c> prompt above the Echo boss and starts the linked <see cref="ArenaEncounterController"/>
/// when the player presses Up/Interact.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class EchoChallengeInteractable : MonoBehaviour, IWorldInteractable
{
    [SerializeField] private Boss_LumenDouble boss;
    [SerializeField] private ArenaEncounterController arenaEncounter;
    [SerializeField] private PromptMarker promptMarker;
    [SerializeField] private string promptActionText = "CHALLENGE";

    private Collider2D triggerCollider;
    private bool challengeStarted;
    private bool challengeCompleted;

    public int InteractionPriority => 25;

    private void OnValidate()
    {
#if UNITY_EDITOR
        if (promptMarker != null)
        {
            promptMarker.SetActionLabel(promptActionText);
        }
#endif
    }

    private void Awake()
    {
        if (boss == null) boss = GetComponentInParent<Boss_LumenDouble>();
        if (triggerCollider == null) triggerCollider = GetComponent<Collider2D>();
        if (triggerCollider != null) triggerCollider.isTrigger = true;
    }

    public void BindArenaEncounter(ArenaEncounterController controller)
    {
        arenaEncounter = controller;
    }

    public void SetChallengeStandby()
    {
        challengeStarted = false;
        if (challengeCompleted) return;
        if (triggerCollider != null) triggerCollider.enabled = true;
    }

    public void MarkCompleted()
    {
        challengeCompleted = true;
        challengeStarted = true;
        if (promptMarker != null) promptMarker.HideImmediate();
        if (triggerCollider != null) triggerCollider.enabled = false;
    }

    public bool CanInteract(Player player)
    {
        return !challengeStarted && !challengeCompleted && player != null && !player.IsAcquiringAbility;
    }

    public bool TryInteract(Player player)
    {
        if (!CanInteract(player)) return false;

        challengeStarted = true;
        player.SetNearInteractable(false, this);
        if (promptMarker != null) promptMarker.HideImmediate();
        if (triggerCollider != null) triggerCollider.enabled = false;

        if (arenaEncounter == null)
        {
            arenaEncounter = FindAnyObjectByType<ArenaEncounterController>();
        }

        if (arenaEncounter != null)
        {
            arenaEncounter.StartEncounter();
        }
        else if (boss != null)
        {
            boss.BeginEncounter();
        }

        return true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (challengeStarted || challengeCompleted) return;
        Player player = other.GetComponent<Player>() ?? other.GetComponentInParent<Player>();
        if (player == null) return;

        player.SetNearInteractable(true, this);
        if (promptMarker != null)
        {
            promptMarker.SetActionLabel(promptActionText);
            promptMarker.Show();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        Player player = other.GetComponent<Player>() ?? other.GetComponentInParent<Player>();
        if (player == null) return;

        player.SetNearInteractable(false, this);
        if (promptMarker != null) promptMarker.Hide();
    }
}
