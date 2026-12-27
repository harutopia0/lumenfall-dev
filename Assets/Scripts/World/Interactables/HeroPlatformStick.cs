using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Moving-platform adhesion component matching <c>export_alt</c> <c>HeroPlatformStick</c>:
/// parents the <see cref="Player"/> to the platform while standing on top and sets
/// <see cref="RigidbodyInterpolation2D.None"/> so the player rides smoothly without velocity hacks,
/// then restores <see cref="RigidbodyInterpolation2D.Interpolate"/> and <c>DontDestroyOnLoad</c> on exit.
/// </summary>
[DisallowMultipleComponent]
public class HeroPlatformStick : MonoBehaviour
{
    private const float TopSurfaceTolerance = 0.35f;

    private readonly List<Player> attachedPlayers = new List<Player>(1);
    private Collider2D platformCollider;
    private BoneLift lift;
    private bool isActive = true;

    public bool HasAttachedPlayer => attachedPlayers.Count > 0;

    private void Awake()
    {
        platformCollider = GetComponent<Collider2D>();
        lift = GetComponent<BoneLift>();
    }

    private void OnDisable()
    {
        DetachAll();
    }

    private void OnDestroy()
    {
        DetachAll();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryAttachFromCollision(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryAttachFromCollision(collision);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision == null || collision.gameObject == null) return;
        Player player = collision.gameObject.GetComponentInParent<Player>();
        if (player == null || !attachedPlayers.Contains(player)) return;
        if (isActive)
        {
            Detach(player);
        }
        else
        {
            attachedPlayers.Remove(player);
        }
    }

    public void Activate()
    {
        if (isActive) return;
        isActive = true;
        for (int i = attachedPlayers.Count - 1; i >= 0; i--)
        {
            Player player = attachedPlayers[i];
            if (player == null)
            {
                attachedPlayers.RemoveAt(i);
                continue;
            }
            Attach(player);
        }
    }

    public void Deactivate()
    {
        if (!isActive) return;
        isActive = false;
        DetachAll();
    }

    public void Detach(Player player)
    {
        if (player == null) return;
        attachedPlayers.Remove(player);
        player.SetHeroParent(null);
        if (lift != null)
        {
            player.ClearActiveLift(lift);
        }
    }

    public void DetachAll()
    {
        for (int i = attachedPlayers.Count - 1; i >= 0; i--)
        {
            Player player = attachedPlayers[i];
            attachedPlayers.RemoveAt(i);
            if (player != null)
            {
                player.SetHeroParent(null);
                if (lift != null)
                {
                    player.ClearActiveLift(lift);
                }
            }
        }
    }

    public void NotifyLiftVelocity(float velocityY)
    {
        for (int i = attachedPlayers.Count - 1; i >= 0; i--)
        {
            Player player = attachedPlayers[i];
            if (player == null || !player.gameObject.activeInHierarchy || IsPlayerLeaving(player))
            {
                attachedPlayers.RemoveAt(i);
                if (player != null)
                {
                    player.SetHeroParent(null);
                    if (lift != null)
                    {
                        player.ClearActiveLift(lift);
                    }
                }
                continue;
            }

            if (lift != null)
            {
                player.SetActiveLift(lift, velocityY);
            }
        }
    }

    private void TryAttachFromCollision(Collision2D collision)
    {
        if (!isActive || collision == null || collision.gameObject == null) return;

        Player player = collision.gameObject.GetComponentInParent<Player>();
        if (player == null || player.IsSittingOnBench || IsPlayerLeaving(player)) return;

        if (!IsStandingOnTop(player, collision)) return;

        if (!attachedPlayers.Contains(player))
        {
            attachedPlayers.Add(player);
        }
        Attach(player);
    }

    private bool IsStandingOnTop(Player player, Collision2D collision)
    {
        if (platformCollider != null)
        {
            return player.GetFeetPosition().y >= platformCollider.bounds.max.y - TopSurfaceTolerance;
        }

        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < -0.5f)
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsPlayerLeaving(Player player)
    {
        EntityState st = player.CurrentState;
        return st != null &&
               (st == player.jumpState ||
                st == player.seraphJumpState ||
                st == player.briarLeapState ||
                st == player.galeStepState ||
                st == player.astralSurgeState ||
                st == player.starfallAnticState ||
                st == player.starfallPlungeState ||
                st == player.deadState ||
                st == player.sceneTransitionState);
    }

    private void Attach(Player player)
    {
        player.SetHeroParent(transform);
        if (player.rb != null)
        {
            player.rb.interpolation = RigidbodyInterpolation2D.None;
        }
        if (lift != null)
        {
            player.SetActiveLift(lift, lift.CurrentVelocityY);
        }
    }
}
