using UnityEngine;
using System.Collections.Generic;   // for hashset

/// <summary>
/// Attach this to anything with a Collider2D with isTrigger that does damage
/// </summary>
public class Hitbox : MonoBehaviour
{
    // drag + drop these into an attack prefab and customize in inspector
    [SerializeField] private float damage = 10f;
    [SerializeField] private float knockbackForce = 10f;
    [SerializeField] private float healOnHit = 5f;

    [SerializeField] public bool isParryAttack = false;     // use to classify if player/enemy uses a parry attack/stance

    [HideInInspector] public Hurtbox attackerHurtbox;

    private CapsuleCollider2D col;
    private Rigidbody2D parent;
    private HashSet<Hurtbox> alreadyHit = new HashSet<Hurtbox>();

    void Awake()
    {
        col = GetComponent<CapsuleCollider2D>();            // get the collider
        parent = GetComponentInParent<Rigidbody2D>();       // get attacker rigidbody2d

        // if parent not null, by default set attackerHurtbox to the parent's hurtbox
        if (parent != null)
            attackerHurtbox = parent.GetComponentInChildren<Hurtbox>();
    }










    /// <summary>
    /// for animating hitboxes (i.e. heavy attack)
    /// </summary>
    /// <param name="size"> New size of the hitbox </param>
    /// <param name="offset"> Direction to offset the hitbox in </param>
    public void SetShape(Vector2 size, Vector2 offset)
    {
        col.size = size;
        col.offset = offset;
    }

    /// <summary>
    /// Initialize the Hitbox with its owner's Hurtbox. <br/>
    /// => if the parent has a Hurtbox child (i.e. enemy1), it'll be assigned automatically <br/>
    /// => if there is no parent (i.e. projectiles independent of parent), use this init
    /// </summary>
    /// <param name="owner">the Hurtbox of the attacker that spawned this Hitbox</param>
    public void Init(Hurtbox owner)
    {
        if (owner == null)
        {
            Debug.LogError("Hitbox was initialized without an owner's Hurtbox.", this);
            return;
        }

        attackerHurtbox = owner;
    }

    // Unity auto calls this when colliders collide (wow)
    void OnTriggerEnter2D(Collider2D other)
    {
        
        Hurtbox hurtbox = other.GetComponent<Hurtbox>();    // get the hurtbox of the colliding gameobject
        
        if (hurtbox == null) return;                        // if it doesnt have a hurtbox cancel
        if (hurtbox == attackerHurtbox) return;             // stops attacker from damaging itself
        

        if (alreadyHit.Contains(hurtbox)) return;           // this hitbox instance has already hit this target
        

        alreadyHit.Add(hurtbox);                            // else, add to hit targets
        float tempDamage = damage;

        Parryable parryable = hurtbox.GetComponentInParent<Parryable>();
        if (isParryAttack && parryable != null && parryable.isParryable)
        {
            parryable.Parry();
            tempDamage = damage * 2;        // if successful parry, double damage
            healOnHit = 100;
            // return;
        }

        // knockback force calc
        Vector2 knockback = (other.transform.position - transform.position).normalized * knockbackForce;
        parent.AddForce(-knockback * 0.5f, ForceMode2D.Impulse);    // knockback on attacking entity
        hurtbox.TakeDamage(tempDamage, knockback);                      // knockback on attacked entity
        
        if (attackerHurtbox != null)
            attackerHurtbox.Heal(healOnHit);
    }
}