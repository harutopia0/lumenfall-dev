using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Interactive world NPC (e.g. Ribhaven Elder in RH02, Cantor in RH13) with first-talk and repeat
/// <see cref="DialogueSequenceAsset"/> support, <see cref="PersistentBoolItem"/> memory, and optional
/// post-dialogue ability grant (such as Cantor granting Astral Wail).
/// </summary>
public class NpcInteractable : MonoBehaviour, IWorldInteractable
{
    [Header("Dialogue")]
    [SerializeField] private string dialogueId = "npc_dialogue";
    [SerializeField] private DialogueSequenceAsset firstDialogue;
    [SerializeField] private DialogueSequenceAsset repeatDialogue;

    [Header("Optional Post-Dialogue Ability Grant (e.g. Cantor -> AstralWail)")]
    [SerializeField] private AbilityId grantAbilityAfterFirstDialogue = AbilityId.None;
    [SerializeField] private AbilityCatalogSO abilityCatalog;

    [Header("Prompt & Visuals")]
    [SerializeField] private PromptMarker promptMarker;
    [SerializeField] private string promptActionText = "TALK";
    [SerializeField] private Transform visualToFlip;
    [SerializeField] private bool defaultFacingRight = true;

    private bool hasTalkedBefore;
    private bool hasGrantedAbility;

    public bool HasTalkedBefore => hasTalkedBefore;
    public bool HasGrantedAbility => hasGrantedAbility;
    public int InteractionPriority => 10;

    private void Awake()
    {
        if (TryGetComponent<PersistentBoolItem>(out var persistentItem))
        {
            persistentItem.OnGetSaveState += (ref bool val) => val = hasTalkedBefore;
            persistentItem.OnSetSaveState += (bool val) =>
            {
                hasTalkedBefore = val;
                if (val && grantAbilityAfterFirstDialogue != AbilityId.None)
                {
                    hasGrantedAbility = true;
                }
            };
        }
    }

    /// <summary>
    /// Configures dialogue assets and optional post-dialogue ability grant programmatically.
    /// </summary>
    public void Configure(
        string id,
        DialogueSequenceAsset first,
        DialogueSequenceAsset repeat = null,
        AbilityId grantAbility = AbilityId.None,
        AbilityCatalogSO catalog = null)
    {
        dialogueId = id;
        firstDialogue = first;
        repeatDialogue = repeat;
        grantAbilityAfterFirstDialogue = grantAbility;
        abilityCatalog = catalog;
    }

    public bool CanInteract(Player player)
    {
        return player != null && !player.IsInDialogue && !player.IsAcquiringAbility;
    }

    public bool TryInteract(Player player)
    {
        if (!CanInteract(player)) return false;

        DialogueSequenceAsset sequence = hasTalkedBefore && repeatDialogue != null
            ? repeatDialogue
            : firstDialogue;

        if (sequence == null) return false;

        if (visualToFlip != null)
        {
            bool playerOnRight = player.transform.position.x >= transform.position.x;
            float sign = (playerOnRight == defaultFacingRight) ? 1f : -1f;
            Vector3 s = visualToFlip.localScale;
            s.x = Mathf.Abs(s.x) * sign;
            visualToFlip.localScale = s;
        }

        if (promptMarker != null) promptMarker.HideImmediate();

        bool shouldGrantAfter = !hasTalkedBefore
            && !hasGrantedAbility
            && grantAbilityAfterFirstDialogue != AbilityId.None;

        string activeId = string.IsNullOrEmpty(dialogueId) ? gameObject.name : dialogueId;

        bool locked = player.BeginDialogueLock(transform.position, activeId, () =>
        {
            hasTalkedBefore = true;
            if (shouldGrantAfter)
            {
                hasGrantedAbility = true;
                AbilityCatalogSO cat = abilityCatalog != null ? abilityCatalog : player.AbilityCatalog;
                AbilityDisplayData data = cat != null
                    ? cat.GetEntryOrDefault(grantAbilityAfterFirstDialogue)
                    : new AbilityDisplayData
                    {
                        id = grantAbilityAfterFirstDialogue,
                        displayName = grantAbilityAfterFirstDialogue.ToString(),
                        categoryLabel = "ARCANE SPELL",
                        acquireStyle = AbilityAcquireStyle.MagicalSpell,
                        orbTintColor = Color.white,
                        flashColor = Color.white
                    };
                player.BeginAbilityAcquire(grantAbilityAfterFirstDialogue, data, transform.position);
            }
        });

        if (!locked) return false;

        EventBus.Publish(new DialogueRequestedEvent(sequence, activeId));
        return true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Player player = other.GetComponent<Player>() ?? other.GetComponentInParent<Player>();
        if (player == null) return;

        player.SetNearInteractable(true, this);
        if (promptMarker != null && CanInteract(player))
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
