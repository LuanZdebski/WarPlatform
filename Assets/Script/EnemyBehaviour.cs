using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyBehaviour : MonoBehaviour
{
    // Variáveis públicas e serializadas
    public float speedStanding = 5f;
    public float speedCrouched = 2.5f;
    public float speedProne = 1f;
    public float jumpForce = 10f;
    public float stopDistance = 1.5f;
    public float decisionInterval = 0.8f;

    // Componentes e variáveis de estado
    private Rigidbody2D rb;
    private Animator animator;
    private bool isGrounded = false;
    private bool isPerformingAction = false;
    private bool isJumping = false;

    // Configurações do Collider e Raycast
    [SerializeField] private BoxCollider2D boxCollider;
    [SerializeField] private Vector2 standingColliderSize;
    [SerializeField] private Vector2 standingColliderOffset;
    [SerializeField] private Vector2 crouchedColliderSize;
    [SerializeField] private Vector2 crouchedColliderOffset;
    [SerializeField] private Vector2 proneColliderSize;
    [SerializeField] private Vector2 proneColliderOffset;
    [SerializeField] private Transform headCheckCrouched;
    [SerializeField] private Transform headCheckStanding;
    [SerializeField] private Transform headCheckProne;
    [SerializeField] private Vector2 headCheckSize = new Vector2(0.6f, 0.2f);
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.1f;

    [SerializeField] private Transform wallCheck;
    [SerializeField] private float wallCheckDistance = 0.5f;

    // Variáveis de IA e locomoção
    public Transform moveToLocation;
    private bool behavioursActive = true;

    private enum Posture { Standing, Crouched, Prone }
    private Posture currentPosture = Posture.Standing;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        StartCoroutine(BehaviorLoop());
    }

    private void FixedUpdate()
    {
        bool wasGrounded = isGrounded;
        isGrounded = IsGrounded(); // A função IsGrounded() agora retorna o valor bool

        // Lógica de animação de queda
        if (!isGrounded && rb.linearVelocity.y < -0.1f)
        {
            animator.SetBool("IsFalling", true);
        }
        else
        {
            animator.SetBool("IsFalling", false);
        }

        // Lógica para transição de queda para impacto
        if (!wasGrounded && isGrounded && rb.linearVelocity.y < 0)
        {
            // O impacto s deve ser ativado se o inimigo no estiver pulando e estiver com velocidade negativa
            if (!isJumping)
            {
                StartCoroutine(PerformImpact());
            }
            isJumping = false; // Reseta o estado de pulo
        }

        // Se o inimigo estiver em uma ao especial, para o movimento
        if (isPerformingAction)
        {
            rb.linearVelocity = Vector2.zero;
            animator.SetFloat("Speed", 0);
            return;
        }

        // Lógica de movimento e IA
        if (behavioursActive && moveToLocation != null)
        {
            MoveTowardsLocation();
        }

        animator.SetFloat("Speed", Mathf.Abs(rb.linearVelocity.x));
    }

    IEnumerator BehaviorLoop()
    {
        while (true)
        {
            // Sua lgica de deciso de IA
            yield return new WaitForSeconds(decisionInterval);
        }
    }

    void MoveTowardsLocation()
    {
        if (moveToLocation == null) return;

        float distX = moveToLocation.position.x - transform.position.x;
        float absX = Mathf.Abs(distX);
        float dir = Mathf.Sign(distX);

        transform.localScale = (dir > 0) ? Vector3.one : new Vector3(-1, 1, 1);

        bool wallInFront = Physics2D.Raycast(wallCheck.position, Vector2.right * dir, wallCheckDistance, groundLayer);

        if (isGrounded && wallInFront)
        {
            Jump();
        }

        bool blockedStanding = Physics2D.Raycast(headCheckStanding.position, Vector2.right * dir, 0.3f, groundLayer);
        bool blockedCrouched = Physics2D.Raycast(headCheckCrouched.position, Vector2.right * dir, 0.3f, groundLayer);
        bool blockedProne = Physics2D.Raycast(headCheckProne.position, Vector2.right * dir, 0.3f, groundLayer);

        if (!blockedStanding && CanStandUpFromCrouch())
            SetPosture(Posture.Standing);
        else if (!blockedCrouched && CanStandUpFromProne())
            SetPosture(Posture.Crouched);
        else if (!blockedProne)
            SetPosture(Posture.Prone);

        if (currentPosture == Posture.Prone && CanStandUpFromProne())
            SetPosture(Posture.Crouched);
        if (currentPosture == Posture.Crouched && CanStandUpFromCrouch())
            SetPosture(Posture.Standing);

        float speed = GetCurrentSpeed();

        if (absX > stopDistance)
        {
            rb.linearVelocity = new Vector2(dir * speed, rb.linearVelocity.y);
        }
        else
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            moveToLocation = null;
        }
    }

    void Jump()
    {
        if (!isGrounded || isPerformingAction) return;

        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        isJumping = true;
        isPerformingAction = true;

        rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);

        animator.SetTrigger("IsJumping");
        animator.SetBool("IsFalling", false);

        StartCoroutine(ResetActionStateAfterDelay(0.1f));
    }

    private IEnumerator PerformImpact()
    {
        isPerformingAction = true;
        rb.linearVelocity = Vector2.zero;
        animator.SetTrigger("Impact");
        animator.SetBool("IsFalling", false);

        yield return new WaitForSeconds(0.8f);

        isPerformingAction = false;
    }

    private IEnumerator ResetActionStateAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        isPerformingAction = false;
    }

    float GetCurrentSpeed()
    {
        switch (currentPosture)
        {
            case Posture.Standing: return speedStanding;
            case Posture.Crouched: return speedCrouched;
            case Posture.Prone: return speedProne;
            default: return 0f;
        }
    }

    private void UpdateCollider()
    {
        switch (currentPosture)
        {
            case Posture.Standing:
                boxCollider.size = standingColliderSize;
                boxCollider.offset = standingColliderOffset;
                break;
            case Posture.Crouched:
                boxCollider.size = crouchedColliderSize;
                boxCollider.offset = crouchedColliderOffset;
                break;
            case Posture.Prone:
                boxCollider.size = proneColliderSize;
                boxCollider.offset = proneColliderOffset;
                break;
        }
    }

    void SetPosture(Posture newPosture)
    {
        if (isPerformingAction) return;
        currentPosture = newPosture;
        UpdateCollider();
        animator.SetInteger("Posture", (int)newPosture);
    }

    private bool CanStandUpFromCrouch()
    {
        return !Physics2D.OverlapBox(headCheckStanding.position, headCheckSize, 0f, groundLayer);
    }

    private bool CanStandUpFromProne()
    {
        return !Physics2D.OverlapBox(headCheckCrouched.position, headCheckSize, 0f, groundLayer);
    }

    bool IsGrounded()
    {
        Collider2D hit = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        return hit != null;
    }
}