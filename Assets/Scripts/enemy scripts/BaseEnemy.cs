using UnityEngine;

/// <summary>
/// Base class for all enemies. Contains a basic state machine.<br/>
/// All enemies inherit from this class and override the state machine functions for their own behaviour.
/// </summary>
public abstract class BaseEnemy : MonoBehaviour
{
    /* GAMEOBJECTS */
    [Header("GameObjects")]
    [SerializeField] protected GameObject deathParticlePrefab;
    [SerializeField] protected Color enemyColor;

    /* STATS */
    [Header("Stats")]
    [SerializeField] protected float health = 10f;
    [SerializeField] protected float moveSpeed = 5f;
    [SerializeField] protected float accel = 20f;
    [SerializeField] protected float damping = 10f;

    /* STATE VARIABLES */
    /// <summary> States: {Idle, TooFar, TooClose, Circling, Attacking, Retreating} </summary>
    protected enum EnemyState {TooFar, TooClose, Idle, Circling, Attacking, Retreating};
    protected EnemyState state = EnemyState.Idle;
    // idle
    [Header("State Stuff")]
    [SerializeField] protected float minIdleTime = 1f;
    [SerializeField] protected float maxIdleTime = 3f;
    protected float idleTimer;
    protected Vector2 idleDir;              // when idle, move in a random direction
    /// <summary> True before spotting player, false after </summary>
    protected bool noticedPlayer = false;
    // circling
    [SerializeField] protected float minCircleTime = 1f;
    [SerializeField] protected float maxCircleTime = 3f;
    protected float circleTimer;
    /// <summary> 1 or -1, multiplies perp vector for CW or CCW circling </summary>
    protected float circleDirection;        // 1 or -1, multiplier on the perp vector for CW or CCW
    // retreating
    protected bool scared = false;
    protected float scaredTimer = 0;
    // attacking

    /* ATTACK STUFF */
    [Header("Attack Stuff")]
    [SerializeField] protected float attackCooldown = 3f;
    [SerializeField] protected float attackDamage = 20f;
    [SerializeField] protected float attackForeswing = 0.7f;
    [SerializeField] protected float attackBackswing = 0.5f;
    [SerializeField] protected float attackRange = 2.5f;
    protected float cooldownTimer = 0;
    
    /* METHODS */
    protected float tooFar = 3f;
    protected float tooClose = 1f;
    protected virtual bool PlayerTooFar => distance > tooFar;
    protected virtual bool PlayerTooClose => distance < tooClose;
    protected virtual bool PlayerInRange => !PlayerTooFar && !PlayerTooClose;
    protected virtual bool ReadyToAttack => circleTimer <= 0 && cooldownTimer <= 0;
    
    /* OTHER STUFF */
    protected Rigidbody2D body;             // enemy rigidbody
    protected Transform playerTransform;    // player position
    protected Hurtbox hurtbox;

    protected float distance;               // distance from enemy to player
    protected Vector2 direction;            // direction from enemy to player
    protected float noticePlayerDistance = 5f;   // distance enemy can spot player from (radius)
















/* UNITY FUNCTIONS */

    /// <summary>
    /// Gets the following:<br/>
    /// => BaseEnemy.body: the enemy's rigidbody2D <br/>
    /// => BaseEnemy.playerTransform: the player transform
    /// </summary>
    protected virtual void Start()
    {
        // get enemy rigidbody
        body = GetComponent<Rigidbody2D>();

        // get player transform
        playerTransform = GameObject.FindWithTag("Player").transform;

        // get hurtbox
        hurtbox = GetComponentInChildren<Hurtbox>();
        hurtbox.maxHealth = health;
    }

    // Update is called once per frame
    /// <summary>
    /// Calculates float distance and Vector2 direction
    /// </summary>
    protected virtual void Update()
    {
        CalculateDistanceAndDirection();
        UpdateState();
    }

    protected virtual void FixedUpdate()
    {
        cooldownTimer -= Time.deltaTime;
        SwitchState();
    }










/* USER FUNCTIONS */

    /* UNITY UPDATE FUNCTIONS */

    // calculates dist and dir to player
    private void CalculateDistanceAndDirection()
    {
        distance = Vector2.Distance(transform.position, playerTransform.position);
        direction = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;
    }







    /* STATE UPDATE FUNCTIONS */

    /// <summary>
    /// Generic state switching function. Runs the function corresponding to the state the enemy is in. 
    /// </summary>
    protected virtual void SwitchState()
    {
        // run the corresponding State function
        switch(state)
        {
            case EnemyState.Idle:           Idle();             break;
            case EnemyState.TooFar:         TooFar();           break;
            case EnemyState.TooClose:       TooClose();         break;
            case EnemyState.Circling:       Circle(1);          break;
            case EnemyState.Attacking:      SelectAttack();     break;
            case EnemyState.Retreating:     Retreat();          break;
        }
    }

    /// <summary>
    /// Decide which attack to do in here, and set selectedMove <br/>
    /// base.SelectAttack() runs AFTER enemy selects moves
    /// </summary>
    protected virtual void SelectAttack()
    {
        // move select code here

        ExecuteAttack();
    }

    /// <summary>
    /// Put a switch(selectedMove) here
    /// </summary>
    protected virtual void ExecuteAttack()
    {
        
    }







    /// <summary>
    /// Placeholder state machine updating function. Runs the UpdateState functions.
    /// </summary>
    protected virtual void UpdateState()
    {
        switch (state)
        {
            case EnemyState.Idle:           UpdateIdle();           break;
            case EnemyState.TooFar:         UpdateTooFar();         break;
            case EnemyState.TooClose:       UpdateTooClose();       break;
            case EnemyState.Circling:       UpdateCircling();       break;
            case EnemyState.Attacking:      UpdateAttacking();      break;
            case EnemyState.Retreating:     UpdateRetreating();     break;
        }
    }

    /// <summary>
    /// Idle is the base state for an enemy. 
    /// </summary>
    protected virtual void UpdateIdle()
    {
        // dormant until noticed player
        if (!noticedPlayer)
        {
            if (distance > noticePlayerDistance) return;
            noticedPlayer = true;
        }
        ChooseNextState();  // 
    }

    private void ChooseNextState()
    {
        // if idleTimer not over yet keep idling unless player is too close
        idleTimer -= Time.deltaTime;
        if (idleTimer > 0f && distance > noticePlayerDistance) return;
        // if idleTimer ended or player too close change behaviour
        idleTimer = 0f;
        if (scared)         { state = EnemyState.Retreating; return; }
        if (PlayerTooFar)   { state = EnemyState.TooFar; return; }
        if (PlayerTooClose) { state = EnemyState.TooClose; return; }
        // if all of the above are false, begin circling
        state = EnemyState.Circling;
    }

    /// <summary>
    /// If the player is no longer too far, enter the idle state
    /// </summary>
    protected virtual void UpdateTooFar()
    {
        if (!PlayerTooFar) state = EnemyState.Idle;
    }

    /// <summary>
    /// If no longer too close, enter idle state. 
    /// circleTimer continues so enemy eventually stops running and attacks.
    /// </summary>
    protected virtual void UpdateTooClose()
    {
        circleTimer -= Time.deltaTime;
        if (ReadyToAttack) {state = EnemyState.Attacking; return;}
        if (!PlayerTooClose) state = EnemyState.Idle;
    }

    /// <summary>
    /// Cancel the Circling state if certain conditions are met. 
    /// These are [scared], [!PlayerInRange], [ReadyToAttack]
    /// </summary>
    protected virtual void UpdateCircling()
    {
        if (scared)         { state = EnemyState.Retreating; return; }
        if (!PlayerInRange) { state = EnemyState.Idle; return; }

        circleTimer -= Time.deltaTime;
        // this is so hopefully it waits one extra frame for TooFar (or TooClose) to update 
        // that way i.e. enemy1 will attack from the updated TooFar distance
        // (the old TooFar is too far to reliably land an attack)
        // (see enemy1_control.cs line ~45 where TooFar is overriden)
        // 1 frame will be spent in idle, which will then transition to the attack state
        if (ReadyToAttack) state = EnemyState.Idle;
    }

    protected virtual void UpdateAttacking()
    {
        if (scared) { state = EnemyState.Retreating; return; }
        // else { EnterIdle(); return; }
    }

    // base behaviour for retreating
    /// <summary>
    /// If scaredTimer has finished, enter idle state
    /// </summary>
    protected virtual void UpdateRetreating()
    {
        scaredTimer -= Time.deltaTime;
        if (scaredTimer <= 0) EnterIdle();
    }

    // base behaviour for entering idle
    /// <summary>
    /// Enter idle state, set idle timer
    /// </summary>
    protected virtual void EnterIdle()
    {
        state = EnemyState.Idle;
        idleTimer = Random.Range(minIdleTime, maxIdleTime);
        scared = false;
    }
    // note that melee enemies finish their attack close to the player, so they rarely enter this state












    /* STATE BEHAVIOUR FUNCTIONS */

    /// <summary>
    /// State Idle: move around randomly until spotting the player
    /// </summary>
    protected virtual void Idle()
    {
        // if not noticed player, move around randomly
        if (!noticedPlayer)
        {
            idleDir = Random.insideUnitCircle.normalized;
            if (distance < noticePlayerDistance) {noticedPlayer = true;}
        }
        // if noticed player but idle, move randomly biased towards player (pretty sure this almost never happens)
        else
        {
            idleDir = Quaternion.Euler(0f, 0f, Random.Range(-90f, 90f)) * direction;
        }
        
        // addforce based on direction
        body.AddForce(0.5f * accel * idleDir, ForceMode2D.Force);

        // lerp clamp velocity
        if (body.linearVelocity.magnitude > moveSpeed)
        {
            body.linearVelocity = Vector2.Lerp(body.linearVelocity, Vector2.zero, Time.fixedDeltaTime * damping);
        }

        // Debug.Log("Idle: " + idleTimer.ToString());
    }

    /// <summary>
    /// State TooFar: enemy wants to get closer
    /// </summary>
    protected virtual void TooFar()
    {
        body.AddForce(direction * accel, ForceMode2D.Force);
        if (body.linearVelocity.magnitude > moveSpeed)
        {
            body.linearVelocity = Vector2.Lerp(body.linearVelocity, Vector2.zero, Time.fixedDeltaTime * damping);
        }
        circleDirection = Random.value > 0.5f ? 1f : -1f;
    }

    /// <summary>
    /// State TooClose: enemy wants to move away
    /// </summary>
    protected virtual void TooClose()
    {
        body.AddForce(-direction * accel, ForceMode2D.Force);
        if (body.linearVelocity.magnitude > moveSpeed)
        {
            body.linearVelocity = Vector2.Lerp(body.linearVelocity, Vector2.zero, Time.fixedDeltaTime * damping);
        }
        circleDirection = Random.value > 0.5f ? 1f : -1f;
    }

    /// <summary>
    /// State Circling: enemy circles the player in a random direction
    /// </summary>
    /// <param name="mult">Multiplier on the speed at which to circle. Value of 1 = circle at moveSpeed speed.</param>
    protected virtual void Circle(float mult)
    {
        Vector2 perp = Vector2.Perpendicular(direction) * circleDirection;

        // tangential accel
        body.AddForce(perp * accel * mult, ForceMode2D.Force);
        // normal accel
        float tanVelocity = Vector2.Dot(body.linearVelocity, perp);
        // add net force
        body.AddForce(direction * Mathf.Pow(tanVelocity, 2) / distance * mult, ForceMode2D.Force);

        // lerp clamp
        if (body.linearVelocity.magnitude > moveSpeed)
        {
            body.linearVelocity = body.linearVelocity.normalized * moveSpeed;
        }
    }

    /// <summary>
    /// State Aiming: enemy aims at player (ranged enemies only). 
    /// </summary>
    protected virtual void Aiming()
    {
        
    }

    /// <summary>
    /// A placeholder "default" Attack() function. Meant to be overridden.
    /// </summary>
    protected virtual void Attack()
    {
        SelectAttack();
        cooldownTimer = attackCooldown;
        EnterIdle();
    }

    /// <summary>
    /// Generic Retreat() function. Runs down scaredTimer while retreating from the player. 
    /// </summary>
    protected virtual void Retreat()
    {
        body.AddForce(-direction * accel * 0.5f, ForceMode2D.Force);
        if (body.linearVelocity.magnitude > moveSpeed)
        {
            body.linearVelocity = Vector2.Lerp(body.linearVelocity, Vector2.zero, Time.fixedDeltaTime * damping * 2f);
        }
        scaredTimer -= Time.deltaTime;

        // Debug.Log("Retreating: " + scaredTimer.ToString());
    }



    protected virtual void Die(float damage)
    {
        // calculate direction of travel (knockback direction from damage source)
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 180f;

        // instantiate death particles, rotate in travel direction
        GameObject deathParticles = Instantiate(deathParticlePrefab, transform.position, Quaternion.identity);
        ParticleSystem ps = deathParticles.GetComponent<ParticleSystem>();
        deathParticles.transform.rotation = Quaternion.Euler(0f, 0f, angle - ps.shape.arc / 2);

        // vary particle speeds based on damage, emit, destroy after 1 second
        var main = ps.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(damage * 1f, damage * 2f);
        main.startColor = enemyColor;
        ps.Emit(12);
        Destroy(deathParticles, 1f);

        // small camerashake
        CameraFollow.Instance.Shake(4f, 0.1f);

        // destroy enemy object (if you use 0 seconds the game freezes so please dont)
        Destroy(gameObject, 0.01f);
    }
}
