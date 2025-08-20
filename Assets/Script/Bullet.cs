using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 10f;
    public Sprite impactSprite;    // sprite que vai aparecer no impacto
    public float impactDuration = 0.3f; // tempo que o sprite de impacto fica vis�vel

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private bool hasImpacted = false;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Sem gravidade, bala vai reta
        if (rb != null)
        {
            rb.gravityScale = 0;
            rb.linearVelocity = transform.right * speed;
        }
        
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasImpacted) return;

        // Aqui voc� pode filtrar colis�es, exemplo ch�o e objetos f�sicos
        if (other.gameObject.CompareTag("Ground"))
        {
            hasImpacted = true;
            StartCoroutine(ImpactEffect());
        }
    }

    private System.Collections.IEnumerator ImpactEffect()
    {
        // Troca sprite para impacto
        if (impactSprite != null && spriteRenderer != null)
        {
            spriteRenderer.sprite = impactSprite;
            rb.linearVelocity = Vector2.zero;  // para a bala
        }

        // Espera um tempinho mostrando o impacto
        yield return new WaitForSeconds(impactDuration);

        // Destr�i bala ap�s efeito
        Destroy(gameObject);
    }
}