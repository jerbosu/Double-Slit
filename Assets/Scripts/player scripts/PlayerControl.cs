// using System;
// using System.Runtime.CompilerServices;
// using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using Unity.Mathematics;
// using System;
// using Unity.VisualScripting;
// using UnityEditor.Rendering;


public class character_movement : MonoBehaviour
{
    /// <summary> Player Rigidbody2D </summary>
    [Header("Player Controller")]
    private Rigidbody2D body;
    /// <summary> The movement input vector (is only ever in 45-degree increments for wasd) </summary>
    private Vector2 moveInput;
    /// <summary> The Unity-generated script for reading inputs </summary>
    private PlayerInputActions inputActions;
    /// <summary> Player sprite (currently a yellow ring thing) </summary>
    SpriteRenderer sr;
    private GameObject playerHurtbox;

    /// <summary>
    /// how fast to speed up (uses addForce so is bigger)
    /// </summary>
    [Header("Physics")]
    private const float ACCEL = 50f;
    /// <summary> how fast to slow down (uses lerp so smaller) </summary>
    private const float DAMPING = 5f;
    /// <summary> base movement speed </summary>
    private const float MAX_SPEED = 1.5f;
    /// <summary> Particles emitted while moving </summary>
    private ParticleSystem moveParticles;

    /// <summary> Light attack gameobject (contains animation clip) </summary>
    [Header("Light Attack")]
    [SerializeField] private GameObject lightAttack_prefab;
    /// <summary> Used to alternate left and right lightAttacks </summary>
    private int counter = 0;
    /// <summary> counter % 2 == 0 </summary>
    bool mirror;
    /// <summary> Mouse screen position.<br/> Must be converted to world coordinates using Camera.main.ScreenToWorldPoint(mouseScreenPos); </summary>
    private Vector2 mouseScreenPos;
    /// <summary> cooldown between light attacks </summary>
    private const float COOLDOWN_LIGHT_ATTACK = 0.3f;
    /// <summary> last time light attacked </summary>
    private float lasttime_lightAttack = -Mathf.Infinity;
    /// <summary> timer for light attack's input buffering </summary>
    private float bufferTimer_lightAttack = 0f;
    /// <summary> input buffer duration for light attack </summary>
    private const float BUFFER_LIGHT_ATTACK = 0.15f;

    /// <summary>
    /// Heavy attack gameobject (contains animation clip)
    /// </summary>
    [Header("Heavy Attack")]
    public GameObject heavyAttack_prefab;
    /// <summary> A single particle inside the player that is cleared and re-emitted to indicate heavy attack status.  </summary>
    private ParticleSystem heavyAttackIndicator;
    /// <summary> Cooldown between heavy attacks </summary>
    private const float COOLDOWN_HEAVY_ATTACK = 1f;
    /// <summary> Last time player heavy attacked </summary>
    private float lasttime_heavyAttack = -Mathf.Infinity;
    /// <summary> Timer for heavy attack's input buffering </summary>
    private float bufferTimer_heavyAttack = 0f;
    /// <summary> Duration a heavy attack can be successfully buffered for </summary>
    private const float BUFFER_HEAVY_ATTACK = 0.2f;
    /// <summary> Amount of velocity added when heavy attacking </summary>
    private const float RECOIL = 4f;
    /// <summary> Whether heavy attack has reloaded yet. Used to set color indicators </summary>
    private bool heavyAttackAvailable = true;
    /// <summary> How long the heavy attack lingers for </summary>
    private const float HEAVY_ATTACK_DURATION = 0.25f;

    /// <summary> The curve used to determine the lerp speed of hitbox size and offset </summary>
    [Header("Hitbox Animation")]
    [SerializeField] private AnimationCurve hitboxCurve;
    /// <summary> start and end sizes and offsets (adjust in editor) </summary>
    [SerializeField] private Vector2 hitboxStartSize, hitboxEndSize, hitboxStartOffset, hitboxEndOffset;

    /// <summary>
    /// Particles that shoot out behind when dashing
    /// </summary>
    [Header("Dash")]
    public GameObject dashParticlePrefab;
    /// <summary> Whether player is in the dash state (used for damage immunity) </summary>
    private bool isDashing = false;
    /// <summary> time until next dash is availabe </summary>
    private float dashTimer = 0f;
    /// <summary> Time of the last dash </summary>
    private float lastDashTime = -Mathf.Infinity;
    /// <summary> Dash direction </summary>
    private Vector2 dashDirection;
    /// <summary> Direction the player last faced </summary>
    private Vector2 lastFacingDirection;
    /// <summary> dash speed </summary>
    private const float DASH_SPEED = 14;
    /// <summary> Dash duration (aka invulnerability duration) </summary>
    private const float DASH_DURATION = 0.2f;
    /// <summary> Dash cooldown duration </summary>
    private const float DASH_COOLDOWN = 0.5f;
    /// <summary> Dash's input buffer timer </summary>
    private float bufferTimer_dash = 0f;
    /// <summary> Dash's input buffer duration </summary>
    private const float BUFFER_DASH = 0.15f;

    

    // Unity functions

    // Runs once when script is loaded (use for internal init)
    void Awake()
    {
        inputActions = new PlayerInputActions();    // init player input listener
        inputActions.Player.Enable();               // enable inputs for player
    }

    // Start is called once before the first execution of Update
    void Start()
    {
        // get Rigidbody2D and SpriteRenderer
        body = GetComponent<Rigidbody2D>();
        sr = GetComponentInChildren<SpriteRenderer>();

        // Set up movement and heavy attack indicator particles
        moveParticles = transform.Find("particles").GetComponent<ParticleSystem>(); // movement particle system
        heavyAttackIndicator = transform.Find("heavyAttackIndicator").GetComponent<ParticleSystem>();

        // subscribe OnParried to event (it fires when onParried fires)
        GetComponent<Parryable>().onParried += OnParried;

        // when taking damage, flash the screen red
        playerHurtbox = GetComponentInChildren<Hurtbox>().gameObject;
        GetComponentInChildren<Hurtbox>().onHit += () => 
            ScreenFlash.Instance.Flash(new Color(1f, 0f, 0f, 0.1f), 0.05f, true);
    }

    /// <summary>
    /// Subscribes to inputActions events, and fire the corresponding function when one is triggered <br/>
    /// Currently listens for Light Attack, Heavy Attack, and Dash <br/>
    /// When adding more moves, add them here
    /// </summary>
    void OnEnable()
    {
        inputActions.Player.Enable();                           
        inputActions.Player.Attack_light.performed += OnLightAttack;
        inputActions.Player.Attack_heavy.performed += OnHeavyAttack;
        inputActions.Player.Dash.performed += OnDash;
    }

    /// <summary>
    /// Unsubscribes from inputActions events when they are inactive to save CPU space ig
    /// </summary>
    void OnDisable()
    {
        inputActions.Player.Attack_light.performed -= OnLightAttack;
        inputActions.Player.Attack_heavy.performed -= OnHeavyAttack;
        inputActions.Player.Dash.performed -= OnDash;
        inputActions.Player.Disable();
    }

    // Use Update for input related stuff (dependent on frame rate)
    void Update()
    {   

        /* MOVEMENT AND MOUSE INPUTS */
        ReadInputs();

        /* VISUALS OR SOMETHING */
        // ApplySquashStretch();
        UpdateMoveParticles();
        HandleHeavyAttack_Cooldown();

        /* INPUT BUFFERS */
        // light attack buffer
        Buffer(ref bufferTimer_lightAttack, lasttime_lightAttack, COOLDOWN_LIGHT_ATTACK, LightAttack);
        // heavy attack buffer
        Buffer(ref bufferTimer_heavyAttack, lasttime_heavyAttack, COOLDOWN_HEAVY_ATTACK, HeavyAttack);
        // dash buffer
        Buffer(ref bufferTimer_dash, lastDashTime, DASH_COOLDOWN, Dash);
    }

    // Use FixedUpdate for physics related stuff (independent of frame rate) 
    void FixedUpdate() 
    {   
        
        // read player input and apply movement
        PlayerMovement();

    }


















    /* PLAYER FUNCTIONS */

    // read mouse position and set a movement flag
    void ReadInputs()
    {
        moveInput = inputActions.Player.Move.ReadValue<Vector2>();  // read player input
        mouseScreenPos = inputActions.Player.Look.ReadValue<Vector2>(); // read the mouse's screen position
        if (moveInput != Vector2.zero)
        {
            lastFacingDirection = moveInput;
        }
    }

    /// <summary>
    /// Actual movement control <br/>
    /// => if dashing, DashHandling()
    /// => else, regular movement
    /// </summary>
    void PlayerMovement()
    {
        // if dashing
        if (isDashing)
        {
            DashHandling();
            return;     // skip regular movement if dashing
        }

        // otherwise, regular movement
        MovementHandling();

        // Debug.Log(body.linearVelocity.magnitude);
    }

    /// <summary>
    /// While in dash state, set speed to a constant dash speed and move to movement direction. <br/>
    /// Also check if dash has finished, and if it has, clean up the dash (idk why dash cleanup is in movement tbh)
    /// </summary>
    void DashHandling()
    {
        dashTimer -= Time.fixedDeltaTime;
        dashDirection = moveInput.normalized;
        // if standing still, dash to the last facing direction
        if (dashDirection == Vector2.zero)
        {
            dashDirection = lastFacingDirection.normalized;
        }
        body.linearVelocity = dashDirection * DASH_SPEED;
        // if dash finished, clean up
        if (dashTimer <= 0f)
        {
            isDashing = false;
            playerHurtbox.layer = LayerMask.NameToLayer("Player"); // change layer back
        }
    }

    /// <summary>
    /// When moving, AddForce in the movement direction. <br/>
    /// => If no input, lerp to 0 speed <br/>
    /// If over max speed, lerp down to MAX_SPEED. <br/>
    /// => AddForce and lerp find an equilbrium, so actual max speed is slightly higher than MAX_SPEED
    /// </summary>
    void MovementHandling()
    {
        // get movement inputs
        Vector2 inputMoveDirection = moveInput.normalized;
        
        // vector movement physics
        if (inputMoveDirection != Vector2.zero)
        {
            body.AddForce(inputMoveDirection * ACCEL, ForceMode2D.Force);
            // clamp if exceeding max speed
            if (body.linearVelocity.magnitude > MAX_SPEED)
            {
                // body.linearVelocity = body.linearVelocity.normalized * MAX_SPEED;

                // project velocity onto input direction
                float inputAlignedSpeed = Vector2.Dot(body.linearVelocity, inputMoveDirection);
                
                if (inputAlignedSpeed > MAX_SPEED)
                {
                    // lerp the excess back toward cap, preserving RECOIL
                    Vector2 targetVelocity = body.linearVelocity.normalized * MAX_SPEED;
                    body.linearVelocity = Vector2.Lerp(body.linearVelocity, targetVelocity, Time.fixedDeltaTime * DAMPING * 2.5f);
                }
            }
        }
        else
        {
            body.linearVelocity = Vector2.Lerp(body.linearVelocity, Vector2.zero, Time.fixedDeltaTime * DAMPING);
        }
    }

    // movement particles
    void UpdateMoveParticles()
    {
        // if moving, emit particles backwards
        if (body.linearVelocity.magnitude > 0.01f)
        {
            float angle = Mathf.Atan2(body.linearVelocity.y, body.linearVelocity.x) * Mathf.Rad2Deg;
            
            // rotate only the particle system, not the visual
            transform.Find("particles").rotation = Quaternion.Euler(0f, 0f, angle + 180f - 25f);

            if (!moveParticles.isPlaying)
                moveParticles.Play();
        }
        else
        {
            if (moveParticles.isPlaying)
                moveParticles.Stop();
        }
    }

















    /* EVENT FUNCTIONS */
    // the input buffer function
    void Buffer(ref float bufferTimer, float lastTime, float cooldown, System.Action function)
    {
        if (bufferTimer > 0)
        {
            bufferTimer -= Time.unscaledDeltaTime;
            if (Time.unscaledTime - lastTime >= cooldown)
            {
                function();
            }
        }
    }

    // on left click (light attack):
    void OnLightAttack(InputAction.CallbackContext context)
    {
        bufferTimer_lightAttack = BUFFER_LIGHT_ATTACK;   // buffer input
    }

    // on right click (heavy attack):
    void OnHeavyAttack(InputAction.CallbackContext context)
    {
        bufferTimer_heavyAttack = BUFFER_HEAVY_ATTACK;
    }

    // on left shift click (dash)
    void OnDash(InputAction.CallbackContext context)
    {
        bufferTimer_dash = BUFFER_DASH;
    }

    /// <summary>
    /// if player is parried by enemy (placeholder for now)
    /// </summary>
    void OnParried()
    {
        
    }

















    /* PLAYER ACTIONS */

    /// <summary>
    /// Calculate the angle of the vector from the player to the mouse position
    /// </summary>
    /// <returns>The angle as a Quaternion</returns>
    Quaternion calcAimAngle()
    {
        Quaternion aimAngleEuler;

        // get angle of player to mouse vector
        Vector2 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);
        float aimAngle = Mathf.Atan2(
            mouseWorldPos.y - transform.position.y, 
            mouseWorldPos.x - transform.position.x
        ) * Mathf.Rad2Deg;
        aimAngleEuler = Quaternion.Euler(0f, 0f, aimAngle);

        return aimAngleEuler;
    }

    /// <summary>
    /// Launch light attack towards the mouse position
    /// </summary>
    void LightAttack()
    {
        Quaternion aimAngle = calcAimAngle();

        // alternate left and right swings
        counter += 1;
        mirror = counter % 2 == 0;
        lasttime_lightAttack = Time.unscaledTime;
        if (mirror) {
            aimAngle *= Quaternion.Euler(0f, 0f, 180f);
        }

        LaunchLightAttack(aimAngle);

        // debugging
        // Debug.Log("Clicked: " + counter.ToString() + 
        //     ", body (" + body.position.x.ToString() + "," + body.position.y.ToString() + 
        //     "), mouse (" + mouseWorldPos.x.ToString() + "," + mouseWorldPos.y.ToString() + 
        //     "), aimAngle: " + aimAngle.ToString()
        // );
    }

    /// <summary>
    /// Launches a light attack at the specified angle
    /// </summary>
    /// <param name="aimAngleEuler">The Quaternion angle to launch the light attack at</param>
    void LaunchLightAttack(Quaternion aimAngleEuler)
    {
        GameObject slash = Instantiate(lightAttack_prefab, transform.position, aimAngleEuler, transform);
        slash.GetComponent<slash_prefab>().Init(transform);
        Hitbox hitbox = slash.GetComponentInChildren<Hitbox>();        // get the attack's hitbox
        hitbox.attackerHurtbox = GetComponentInChildren<Hurtbox>();     // get the attacker's hurtbox

        if (mirror)
        {
            slash.transform.localScale = new Vector3(
                -2.5f + UnityEngine.Random.Range(-0.1f, 0.1f), 
                2f + UnityEngine.Random.Range(-0.1f, 0.1f), 
                1f
            );
        }
        else
        {
            slash.transform.localScale = new Vector3(
                2.5f + UnityEngine.Random.Range(-0.1f, 0.1f), 
                2f + UnityEngine.Random.Range(-0.1f, 0.1f), 
                1f
            );
        }

        // destroy it some time after creation
        Destroy(slash, 0.2f);
    }









    void HeavyAttack()
    {
        // calculate the aiming angle
        Quaternion aimAngle = calcAimAngle();

        // adjust flags and indicator
        HandleHeavyAttack_Launched();
        
        // launch the attack at that angle
        LaunchHeavyAttack(aimAngle);
    }

    /// <summary>
    /// Handles heavy attack cooldown flags and the availability particle indicator
    /// </summary>
    void HandleHeavyAttack_Launched()
    {
        heavyAttackAvailable = false;
        lasttime_heavyAttack = Time.unscaledTime;
        Color c = sr.color;
        c.a = 0.5f; // change alpha of sprite since heavy attack just performed
        sr.color = c;
        heavyAttackIndicator.Clear();   // clear the particle indicator
        heavyAttackIndicator.Emit(1);   // restart the particle indicator
    }

    /// <summary>
    /// Launch the actual heavy attack. <br/>
    /// => Instantiate the attack, inherit player velocity <br/>
    /// => Begin the hitbox animation <br/>
    /// => Add knockback to the player <br/>
    /// </summary>
    /// <param name="aimAngleEuler">The angle at which to launch the attack</param>
    void LaunchHeavyAttack(Quaternion aimAngleEuler)
    {
        // instantiate
        GameObject heavyAttack = Instantiate(heavyAttack_prefab, transform.position, aimAngleEuler);
        Hitbox hitbox = heavyAttack.GetComponentInChildren<Hitbox>();
        hitbox.Init(GetComponentInChildren<Hurtbox>());
        hitbox.isParryAttack = true;
        hitbox.attackerHurtbox = GetComponentInChildren<Hurtbox>();     // get the attacker's hurtbox

        // inherit velocity
        Rigidbody2D spawnedBody = heavyAttack.GetComponent<Rigidbody2D>();
        if (spawnedBody != null) {
            spawnedBody.linearVelocity = body.linearVelocity;   // inherit player velocity
        }

        // make it longer
        heavyAttack.transform.localScale = new Vector3(4f, 2f, 1f);     

        // start the animation
        if (hitbox != null) StartCoroutine(AnimateHitbox(hitbox, HEAVY_ATTACK_DURATION));   

        // calculate knockback vector (180 deg from aimAngle)
        Vector2 knockback = (Vector2)(aimAngleEuler.normalized * Quaternion.Euler(0f, 0f, 180f) * Vector3.right);
        body.AddForce(knockback * RECOIL, ForceMode2D.Impulse);

        Destroy(heavyAttack, HEAVY_ATTACK_DURATION);
    }

    /// <summary>
    /// Animate the heavy attack hitbox
    /// </summary>
    /// <param name="hitbox">The hitbox to animate</param>
    /// <param name="duration">How long the animation should take to get from start to end size/offset</param>
    /// <returns></returns>
    IEnumerator AnimateHitbox(Hitbox hitbox, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (hitbox == null) yield break; // stop if attack was destroyed early
            elapsed += Time.deltaTime;

            // calc how big of a lerp step to take based on how far (as a %) through the animation the hitbox is
            float t = hitboxCurve.Evaluate(elapsed / duration);

            hitbox.SetShape(
                Vector2.Lerp(hitboxStartSize, hitboxEndSize, t),
                Vector2.Lerp(hitboxStartOffset, hitboxEndOffset, t)
            );

            yield return null;
        }
    }

    /// <summary>
    /// Calculates time until heavy attack is available again, and sets color indicators when it is
    /// </summary>
    void HandleHeavyAttack_Cooldown()
    {
        if (Time.unscaledTime - lasttime_heavyAttack >= COOLDOWN_HEAVY_ATTACK && heavyAttackAvailable == false)
        {
            heavyAttackAvailable = true;

            Color c = sr.color;
            c.a = 1f;               // set alpha back to 1 if heavy attack available
            sr.color = c;
        }
    }




    // dash action
    void Dash()
    {
        if (Time.unscaledTime - lastDashTime >= DASH_COOLDOWN && !isDashing)
        {
            isDashing = true;
            dashTimer = DASH_DURATION;
            lastDashTime = Time.unscaledTime;
            dashDirection = moveInput.normalized;

            // if standing still, dash to the last facing direction
            if (dashDirection == Vector2.zero)
            {
                dashDirection = lastFacingDirection.normalized;
            }

            // set layer to the dash layer (so dashing lets you pass through enemies)
            playerHurtbox.layer = LayerMask.NameToLayer("PlayerDashing");  
            SpawnDashParticles();   // shoot out particle effect behind player when dashing

            // Debug.Log("Dashing");
        }
    }

    // dash particle effect
    void SpawnDashParticles()
    {
        GameObject particles = Instantiate(dashParticlePrefab, transform.position, Quaternion.identity);

        // rotate so particles shoot opposite to dash direction
        float angle = Mathf.Atan2(dashDirection.y, dashDirection.x) * Mathf.Rad2Deg;
        particles.transform.rotation = Quaternion.Euler(0f, 0f, angle + 180f - 20f);

        Destroy(particles, 1f);
    }
}