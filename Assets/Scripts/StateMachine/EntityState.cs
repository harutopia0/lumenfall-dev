using UnityEngine;

public abstract class EntityState
{
    protected StateMachine stateMachine;
    protected string animBoolName;

    protected Animator anim;
    protected Rigidbody2D rb;

    protected float stateTimer;
    protected bool triggerCalled;
    
    public EntityState(StateMachine stateMachine, string animBoolName)
    {
        this.stateMachine = stateMachine;
        this.animBoolName = animBoolName;
    }

    public virtual void PhysicsUpdate()
    {
        // This method can be overridden in derived classes to handle physics updates
    }


    public virtual void Enter()
    {
        if (anim != null && !string.IsNullOrEmpty(animBoolName))
        {
            anim.SetBool(animBoolName, true);
        }
        triggerCalled = false;
    }

    public virtual void Update()
    {
        stateTimer -= Time.deltaTime;

        UpdateAnimationParameters();
    }

    public virtual void Exit()
    {
        if (anim != null && !string.IsNullOrEmpty(animBoolName))
        {
            anim.SetBool(animBoolName, false);
        }
    }

    public void AnimationTrigger()
    {
        triggerCalled = true;
    }

    public virtual void AnimationTrigger(string triggerName)
    {
        // This method can be overridden in derived classes to handle custom animation triggers
    }

    public virtual void UpdateAnimationParameters()
    {
        // This method can be overridden in derived classes to update animation parameters
    }
}
