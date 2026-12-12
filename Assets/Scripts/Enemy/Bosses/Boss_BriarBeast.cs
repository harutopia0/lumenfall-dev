using System;
using System.Collections;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Encounter coordinator for the Glowcap Caverns solo boss (<c>Briar Beast</c>, GC05).
/// Plays the intro roar, manages <see cref="BriarBeast"/>, and fires <see cref="OnEncounterDefeated"/> on defeat.
/// </summary>
public class Boss_BriarBeast : MonoBehaviour, IArenaBossEncounter
{
    [Header("Boss Reference")]
    [SerializeField] private BriarBeast beast;

    [Header("Intro Roar")]
    [SerializeField] private float introRoarDuration = 0.8f;
    [SerializeField] private SoundCue roarCue;

    public event Action OnEncounterDefeated;
    public Transform EncounterOrigin => beast != null ? beast.transform : transform;
    public BriarBeast Beast => beast;

    private bool encounterFinished;
    private Coroutine introCo;

    private void Awake()
    {
        if (beast == null) beast = GetComponent<BriarBeast>() ?? GetComponentInChildren<BriarBeast>(true);
    }

    private void OnEnable()
    {
        if (beast != null) beast.OnDefeated += HandleBeastDefeated;
    }

    private void OnDisable()
    {
        if (beast != null) beast.OnDefeated -= HandleBeastDefeated;
    }

    public void BeginEncounter()
    {
        encounterFinished = false;
        if (beast != null)
        {
            beast.gameObject.SetActive(true);
            beast.TriggerIntroRoar();
        }

        if (introCo != null) StopCoroutine(introCo);
        introCo = StartCoroutine(PlayIntroRoar());
    }

    public void ResetEncounter()
    {
        if (introCo != null) StopCoroutine(introCo);
        encounterFinished = false;
        beast?.ResetToOrigin();
    }

    private IEnumerator PlayIntroRoar()
    {
        if (roarCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(roarCue, EncounterOrigin.position);
        }
        EventBus.Publish(new CameraShakeEvent(0.55f));
        yield return new WaitForSeconds(introRoarDuration);
    }

    private void HandleBeastDefeated(Enemy _)
    {
        if (encounterFinished) return;
        encounterFinished = true;
        OnEncounterDefeated?.Invoke();
    }
}
