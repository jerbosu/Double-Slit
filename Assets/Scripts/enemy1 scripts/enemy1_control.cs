using UnityEngine;
using System.Collections;

public class enemy1_control : BaseEnemy
{
    /* VARIABLES */
    /// <summary> Telegraph for the attack AoE </summary>
    [Header("Attack")]
    [SerializeField] private GameObject telegraphPrefab;
    /// <summary> Prefab that holds the attack hitbox </summary>
    [SerializeField] private GameObject attackPrefab;
    /// <summary> Telegraph for the attack timing flash </summary>
    private SpriteRenderer telegraphFlash;
    /// <summary> Parry obj to track whether enemy is in parry state </summary>
    private Parryable parryWindow;
    /// <summary> Stores the reference to IEnum TelegraphAoE() </summary>
    private Coroutine telegraphCoroutine;
    /// <summary> Stores the reference to IEnum Brake() </summary>
    private Coroutine brakeCoroutine;
    /// <summary> Stores the reference to Instantiate(telegraphPrefab), the current attack's telegraph </summary>
    private GameObject activeTelegraph;
    /// <summary> Stores the reference to Instantiate(attackPrefab), the current attack's hitbox </summary>
    private GameObject attack;

    private Vector2 aimDirection;           // aiming direction
    private float aimLockTime = 0.3f;       // how long before the enemy attack should their aim be locked for
    private bool aimLocked = false;         // whether enemy aim is locked
    /// <summary> Starting position of attack; Brake() after travelling attackRange distance </summary>
    private Vector2 attackStartPos;
    /// <summary> Prediction for player's future location </summary>
    private Vector2 futurePos;

    private float foreswingTimer;

    /* STATE MACHINE VARIABLES */
    protected override bool PlayerTooFar => distance > attackRange * 0.9f;

    private Rigidbody2D playerBody;
    // private Hurtbox hurtbox;
    private SpriteRenderer sprite;

    void Awake()
    {
        // hurtbox = GetComponentInChildren<Hurtbox>();
        // hurtbox.maxHealth = health;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected override void Start()
    {
        // BaseEnemy init 
        base.Start();

        playerBody = playerTransform.GetComponent<Rigidbody2D>();
        telegraphFlash = transform.Find("telegraph_0").GetComponent<SpriteRenderer>();
        sprite = GetComponentInChildren<SpriteRenderer>();
        
        parryWindow = GetComponent<Parryable>();

        // behaviour init
        circleDirection = Random.value > 0.5f ? 1f : -1f;   // if greater than 0.5, 1 (CW), else -1 (CCW)
        circleTimer = Random.Range(minCircleTime, maxCircleTime);
        idleTimer = Random.Range(minIdleTime, maxIdleTime);
        foreswingTimer = attackForeswing;

        GetComponentInChildren<Hurtbox>().onDeathWithInfo += Die;
        GetComponent<Parryable>().onParried += OnParried;
    }

    // Update is called once per frame
    protected override void Update()
    {
        base.Update();  // calculates distance and direction

        // Debug.Log("Parryable: " + parryWindow.isParryable);
    }

    protected override void FixedUpdate()
    {
        cooldownTimer -= Time.deltaTime;
        base.SwitchState();
    }









    /* STATE UPDATE FUNCTIONS */
    protected override void EnterIdle()
    {
        base.EnterIdle();

        if (brakeCoroutine != null)
        {
            StopCoroutine(brakeCoroutine);
            brakeCoroutine = null;
        }
    }










    /* ACTION FUNCTIONS */
    // Attack (ram the player)
    /// <summary>
    /// Enemy1 Attack: lunge at the player, dealing contact damage <br/>
    /// => IF player moves out of range, cancel attack + cleanup + reset foreswing (duh) <br/>
    /// => ELSE IF player in range, UpdateAttackWindup() <br/>
    /// => ELSE IF player in range AND windup finished, LaunchAttack()
    /// </summary>
    protected override void Attack()
    {
        // IF player moves out of range: cancel attack and cleanup
        if (distance > attackRange && foreswingTimer > aimLockTime)
        {
            state = EnemyState.Idle;
            foreswingTimer = attackForeswing;
            Cleanup();
            return;
        }

        // ELSE IF player in range: begin windup
        if (foreswingTimer > 0f)
        {
            UpdateAttackWindup();
            return;
        }

        // ELSE IF player in range AND windup finished: launch attack
        LaunchAttack();
    }

    /// <summary>
    /// Handles the attack telegraph + futurePos + aim locking, telegraph flash, and parry window
    /// </summary>
    private void UpdateAttackWindup()
    {
        // IF telegraph not made, start it
        if (telegraphCoroutine == null) telegraphCoroutine = StartCoroutine(TelegraphAoE());
        foreswingTimer -= Time.deltaTime;

        // WHILE aim not locked, predict player futurePos
        // ELSE lock aim at current futurePos, flash telegraph, open parry window
        if (foreswingTimer > aimLockTime)
        {
            futurePos = (Vector2)playerTransform.position + playerBody.linearVelocity * aimLockTime;
        }
        else
        {
            if (!aimLocked)
            {
                aimDirection = (futurePos - (Vector2)transform.position).normalized;
                aimLocked = true;
            }

            telegraphFlash.color = new Color(1f, 0f, 0f, foreswingTimer / aimLockTime); // maybe change this to not be hardcoded red later
            telegraphFlash.transform.localScale *= 0.99f;
            parryWindow.isParryable = true;
        }

        // while winding up, lerp velocity to 0
        body.linearVelocity = Vector2.Lerp(
            body.linearVelocity,
            Vector2.zero,
            Time.fixedDeltaTime * damping * 5f);
    }

    /// <summary>
    /// Handles the actual attack
    /// </summary>
    private void LaunchAttack()
    {
        // set telegraph to fully transparent
        attackStartPos = body.position;
        telegraphFlash.color = new Color(1f, 0f, 0f, 0f);       // maybe change this to not be hardcoded red later
        telegraphFlash.transform.localScale = Vector3.one;

        // instantiate attack prefab, along with its hitbox and hurtbox, and destroy after 0.2 s
        attack = Instantiate(attackPrefab, transform.position, transform.rotation, transform);
        Hitbox hitbox = attack.GetComponentInChildren<Hitbox>();
        hitbox.attackerHurtbox = GetComponentInChildren<Hurtbox>();
        // Destroy(attack, 0.2f);  // maybe change this to when brakeCoroutine starts or hits a certain velocity or somethign instead of hardcoded // nvm i actually did that already lol

        // actual lunge, reset timers
        body.AddForce(aimDirection * 36f, ForceMode2D.Impulse);
        circleTimer = Random.Range(minCircleTime, maxCircleTime);
        cooldownTimer = attackCooldown;
        foreswingTimer = attackForeswing;
        aimLocked = false;

        // start post-attack braking
        if (brakeCoroutine == null)
            brakeCoroutine = StartCoroutine(Brake());

        // 
        scared = true;
        scaredTimer = attackBackswing;
    }

    void Cleanup()
    {
        if (telegraphCoroutine != null)     // if telegraph coroutine started, stop it
        {
            StopCoroutine(telegraphCoroutine);
            telegraphCoroutine = null;
        }

        if (activeTelegraph != null)        // if the telegraph sprite is active, destroy it
        {
            Destroy(activeTelegraph);
            activeTelegraph = null;
        }

        if (brakeCoroutine != null)
        {
            StopCoroutine(brakeCoroutine);
            brakeCoroutine = null;
        }
    }

    // Attack AoE telegraph
    IEnumerator TelegraphAoE()
    {
        
        // aim telegraph toward player
        float angle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        Quaternion rotation = Quaternion.Euler(0f, 0f, angle - 90f);

        activeTelegraph = Instantiate(telegraphPrefab, transform.position, rotation, transform);
        AttackTelegraph telegraph = activeTelegraph.GetComponent<AttackTelegraph>();
        telegraph.duration = foreswingTimer;
        telegraph.size = new Vector2(0.3f, attackRange);
        telegraph.lockTime = aimLockTime;
        telegraph.Init(transform, playerTransform);



        while (aimLocked == false)
        {
            telegraph.SetTargetOverride(futurePos);
            yield return null;
        }
        // yield return new WaitForSeconds(foreswingTimer - aimLockTime - 0.05f);

        // telegraph.SetTargetOverride(futurePos);

        yield return new WaitForSeconds(aimLockTime);

        Destroy(activeTelegraph);
        telegraphCoroutine = null;
    }

    // if just attacked or got parried, lerp to zero ("stun")
    // TEST THIS CUZ EVERYTHING GETS ONE SHOT BY PARRY RN 
    protected override void Retreat()
    {
        // body.AddForce(-direction * accel * 0.5f, ForceMode2D.Force);
        // if (body.linearVelocity.magnitude > moveSpeed)
        // {
        body.linearVelocity = Vector2.Lerp(body.linearVelocity, Vector2.zero, Time.fixedDeltaTime * damping * 2f);
        // }
        scaredTimer -= Time.deltaTime;

        // Debug.Log("Retreating: " + scaredTimer.ToString());
    }

    IEnumerator Brake()
    {
        // wait until enemy has traveled far enough
        while ((body.position - attackStartPos).magnitude < attackRange)
            yield return new WaitForFixedUpdate();

        // now brake
        parryWindow.isParryable = false;
        Destroy(attack);

        while (body.linearVelocity.magnitude > 0.1f)
        {
            body.linearVelocity = Vector2.Lerp(body.linearVelocity, Vector2.zero, Time.fixedDeltaTime * damping * 5f);
            yield return new WaitForFixedUpdate();
        }
    }





    /* EVENT FUNCTIONS */

    void OnParried()
    {
        // variable Cleanup
        // "stun" enemy and set to scared
        body.linearVelocity = Vector2.zero;
        StopAllCoroutines();
        parryWindow.isParryable = false;
        state = EnemyState.Retreating; 
        
        foreswingTimer = attackForeswing;   // reset foreswing timer
        
        telegraphFlash.color = new Color(1f, 0f, 0f, 0f);               // make the flash invisible again
        telegraphFlash.transform.localScale = new Vector3(1f, 1f, 1f);  // idk
        circleTimer = Random.Range(minCircleTime, maxCircleTime);       // set timer
        scared = true;  
        scaredTimer = attackBackswing;

        Cleanup();
    }

    // protected override void Die(float damage)
    // {
    //     base.Die(damage);
    // }

}
