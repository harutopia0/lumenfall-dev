/// <summary>
/// Contract for world-space interactables activated by pressing Up while grounded near them
/// (e.g., ability pedestals, NPCs).
/// </summary>
public interface IWorldInteractable
{
    /// <summary>
    /// Priority when multiple interactables overlap; higher values take precedence.
    /// </summary>
    int InteractionPriority { get; }

    /// <summary>
    /// Returns whether the interactable can currently be triggered by <paramref name="player"/>.
    /// </summary>
    bool CanInteract(Player player);

    /// <summary>
    /// Executes the interaction for <paramref name="player"/>. Returns <c>true</c> if interaction started.
    /// </summary>
    bool TryInteract(Player player);
}
