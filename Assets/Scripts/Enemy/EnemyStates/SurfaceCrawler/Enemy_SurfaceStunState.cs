using UnityEngine;

/// <summary>
/// Brief stun freeze state for perimeter surface crawlers (export_alt <c>Climber.DoStun()</c>):
/// zeroes velocity, plays <c>stun</c> animation, then resumes crawling.
/// </summary>
public class Enemy_SurfaceStunState : EnemyState
{
    private readonly Enemy_SurfaceCrawler crawler;
    private readonly float stunDuration;
    private float timer;

    public Enemy_SurfaceStunState(
        Enemy_SurfaceCrawler crawler,
        StateMachine stateMachine,
        string animBoolName,
        float stunDuration = 0.35f) : base(crawler, stateMachine, animBoolName)
    {
        this.crawler = crawler;
        this.stunDuration = Mathf.Max(0.1f, stunDuration);
    }

    public override void Enter()
    {
        base.Enter();
        timer = stunDuration;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        crawler.EnemyAudio?.SetMovementLoop(false);
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            stateMachine.ChangeState(crawler.SurfaceCrawlState);
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }
}
