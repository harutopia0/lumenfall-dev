using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages asynchronous additive scene loading and activation gating across transition lifecycle phases.
/// </summary>
public class SceneLoad
{
    public enum Phases
    {
        FetchBlocked,
        Fetch,
        FetchComplete,
        ActivationBlocked,
        WillActivate,
        Activation,
        ActivationComplete,
        UnloadUnusedAssets,
        GarbageCollect,
        StartCall,
        Finish
    }

    public string TargetSceneName { get; }
    public Phases Phase { get; private set; } = Phases.FetchBlocked;
    public AsyncOperation Operation { get; private set; }
    public bool IsFinished { get; private set; }
    public bool HasFailed { get; private set; }

    public Func<bool> IsFetchAllowed { get; set; }
    public Func<bool> IsActivationAllowed { get; set; }
    public Action FetchComplete { get; set; }
    public Action ActivationComplete { get; set; }
    public Action Complete { get; set; }

    public SceneLoad(string targetSceneName)
    {
        TargetSceneName = targetSceneName;
    }

    /// <summary>
    /// Runs the gated additive load coroutine until the target scene is fully activated.
    /// </summary>
    public IEnumerator BeginRoutine()
    {
        Phase = Phases.FetchBlocked;
        while (IsFetchAllowed != null && !IsFetchAllowed())
        {
            yield return null;
        }

        Phase = Phases.Fetch;
        Operation = SceneManager.LoadSceneAsync(TargetSceneName, LoadSceneMode.Additive);
        if (Operation == null)
        {
            HasFailed = true;
            IsFinished = true;
            Phase = Phases.Finish;
            Complete?.Invoke();
            yield break;
        }

        Operation.allowSceneActivation = false;

        while (Operation.progress < 0.9f)
        {
            yield return null;
        }

        Phase = Phases.FetchComplete;
        FetchComplete?.Invoke();

        Phase = Phases.ActivationBlocked;
        while (IsActivationAllowed != null && !IsActivationAllowed())
        {
            yield return null;
        }

        Phase = Phases.WillActivate;
        Operation.allowSceneActivation = true;

        Phase = Phases.Activation;
        while (!Operation.isDone)
        {
            yield return null;
        }

        Phase = Phases.ActivationComplete;
        ActivationComplete?.Invoke();

        Phase = Phases.Finish;
        IsFinished = true;
        Complete?.Invoke();
    }
}
