using UnityEngine;

public class StateMachine
{
    public EntityState currentState { get; private set; }
    public bool canChangeState = true;

    public void Initalize(EntityState startState)
    {
        currentState = startState;
        currentState.Enter();
    }

    public void PhysicsUpdateActiveState()
    {
        currentState?.PhysicsUpdate();
    }

    public void ChangeState(EntityState newState)
    {
        if (!canChangeState) return;

        currentState?.Exit();
        currentState = newState;
        currentState?.Enter();
    }

    public void ResetAndInitialize(EntityState startState)
    {
        currentState?.Exit();
        canChangeState = true;
        currentState = startState;
        currentState?.Enter();
    }

    public void UpdateActiveState()
    {
        currentState?.Update();
    }

    public void SwitchOffStateMachine() => canChangeState = false;
}
