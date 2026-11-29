
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] InputActionReference moveAction;
    [SerializeField] float moveSpeed = 5f;

    Rigidbody2D rb;
    Animator animator;
    SpriteRenderer spriteRenderer;
    Vector2 movement;
    float movementMultiplier = 1f;
    bool movementLocked;

    public float BaseMoveSpeed => moveSpeed;
    public float CurrentMoveSpeed => movementLocked ? 0f : moveSpeed * movementMultiplier;
    public float MovementMultiplier => movementMultiplier;
    public bool IsMovementLocked => movementLocked;

    public void SetMovementLocked(bool locked)
    {
        movementLocked = locked;
        if (locked && rb != null)
            rb.linearVelocity = Vector2.zero;
    }

    public void SetMovementMultiplier(float multiplier)
    {
        movementMultiplier = Mathf.Max(0f, multiplier);
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void OnEnable()
    {
        moveAction.action.Enable();
    }

    void OnDisable()
    {
        moveAction.action.Disable();
    }

    void Update()
    {
        movement = moveAction.action.ReadValue<Vector2>().normalized;
        UpdateMovementAnimation(movementLocked || CurrentMoveSpeed <= 0f ? Vector2.zero : movement);
    }

    void FixedUpdate()
    {
        rb.linearVelocity = movementLocked ? Vector2.zero : movement * moveSpeed * movementMultiplier;
    }

    void UpdateMovementAnimation(Vector2 direction)
    {
        if (animator == null)
            return;

        bool movingSideways = Mathf.Abs(direction.x) > 0.01f && Mathf.Abs(direction.x) >= Mathf.Abs(direction.y);
        bool movingUp = direction.y > 0.01f && Mathf.Abs(direction.y) > Mathf.Abs(direction.x);
        bool movingDown = direction.y < -0.01f && Mathf.Abs(direction.y) >= Mathf.Abs(direction.x);

        if (spriteRenderer != null && movingSideways)
            spriteRenderer.flipX = direction.x < 0f;

        animator.SetBool("walk", movingSideways);
        animator.SetBool("walk up", movingUp);
        animator.SetBool("walk down", movingDown);
    }
}
