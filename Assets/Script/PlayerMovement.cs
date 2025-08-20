using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

public class PlayerMovement : MonoBehaviour
{
    public float speedStanding = 5f;
    public float speedCrouched = 2.5f;
    public float speedProne = 1f;
    public float jumpForce = 10f;
    bool isTurretMode = false;
    bool reloading = false;
    bool isHoldingTrigger = false;
    bool isMirrored = false;
    bool canShoot = true;

    private PlayerInventory inventory;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private bool isGrounded = false;

    private PlayerInputActions inputActions;
    
    private Animator animator;
    public Animator headAnimator;
    public Animator turretAnimator;

    private Dictionary<string, Animator> weaponAnimators;
    public Animator noneAnimator;
    public Animator mp40Animator;
    public Animator thompsonAnimator;
    public Animator shotgunAnimator;
    public Animator pistolAnimator;
    public Animator revolverAnimator;
    public Animator springAnimator;



    private enum Posture { Standing, Crouched, Prone }
    private Posture currentPosture = Posture.Standing;
    private bool isInImpact = false;

    private Coroutine shootingRoutine;

    [SerializeField] private GameObject aimReticle;
    [SerializeField] private GameObject bulletPrefab;

    [SerializeField] private BoxCollider2D boxCollider;

    // Tamanhos e offsets para cada postura
    [SerializeField] private Vector2 standingColliderSize;
    [SerializeField] private Vector2 standingColliderOffset;

    [SerializeField] private Vector2 crouchedColliderSize;
    [SerializeField] private Vector2 crouchedColliderOffset;

    [SerializeField] private Vector2 proneColliderSize;
    [SerializeField] private Vector2 proneColliderOffset;

    [SerializeField] private Transform headCheckCrouched;
    [SerializeField] private Transform headCheckStanding;

    [SerializeField] private Vector2 headCheckSize = new Vector2(0.6f, 0.2f);
    [SerializeField] private LayerMask groundLayer;

    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.1f;

    private bool impactTriggered = false;


    private void Awake()
    {
        inputActions = new PlayerInputActions();

        weaponAnimators = new Dictionary<string, Animator>
    {
        { "Mp40", mp40Animator },
        { "Thompson", thompsonAnimator },
        { "Shotgun", shotgunAnimator },
        { "Pistol", pistolAnimator },
        { "Revolver", revolverAnimator },
        { "Springfield", springAnimator }
    };
    }

    private void OnEnable()
    {
        inputActions.Player.Enable();

        inputActions.Player.Move.performed += ctx => moveInput = ctx.ReadValue<Vector2>();
        inputActions.Player.Move.canceled += ctx => moveInput = Vector2.zero;

        inputActions.Player.Jump.performed += ctx => TryJump();
        inputActions.Player.PostureUp.performed += ctx => IncreasePosture();
        inputActions.Player.PostureDown.performed += ctx => DecreasePosture();

        inputActions.Player.TurretMode.performed += OnTurretModePressed;
        inputActions.Player.TurretMode.canceled += OnTurretModeReleased;
        inputActions.Player.Trigger.performed += OnTriggerPressed;
        inputActions.Player.Trigger.canceled += OnTriggerReleased;
        inputActions.Player.Reload.performed += OnReloadPerformed;

    }



    private void OnDisable()
    {
        inputActions.Player.TurretMode.performed -= OnTurretModePressed;
        inputActions.Player.TurretMode.canceled -= OnTurretModeReleased;
        inputActions.Player.Trigger.performed -= OnTriggerPressed;
        inputActions.Player.Trigger.canceled -= OnTriggerReleased;
        inputActions.Player.Reload.performed -= OnReloadPerformed;

        inputActions.Player.Disable();
    }

    private void OnReloadPerformed(InputAction.CallbackContext obj)
    {
        if (inventory.CanReload(inventory.currentEquippedWeapon) && !isTurretMode && !reloading)
        {
            if(inventory.currentEquippedWeapon.weaponName.Contains("Shotgun") || inventory.currentEquippedWeapon.weaponName.Contains("Springfield"))
            {
                StartCoroutine(ReloadShotgun());
            }
            else
            {
                StartCoroutine(ReloadRoutine());
            }
            

            
        }
    }

  

    void Start()
    {
        GameObject turret = transform.Find("Turret").gameObject;
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        inventory = GetComponent<PlayerInventory>();
    }
    void Update()
    {
        
        if (isTurretMode && aimReticle.activeSelf)
        {
            Vector2 mousePosition = Mouse.current.position.ReadValue();

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                aimReticle.transform.parent as RectTransform, // O pai do reticle deve ser o Canvas
                mousePosition,
                null, // Ou Camera.main, se Canvas for Screen Space - Camera
                out Vector2 localPoint
            );

            aimReticle.GetComponent<RectTransform>().anchoredPosition = localPoint;

            //Updater
            Reticle scrp = aimReticle.GetComponent<Reticle>();

            int posture = animator.GetInteger("Posture");
            float speed = animator.GetFloat("Speed");

            if (posture == 1) // agachado
            {
                scrp.UpdateReticle(0.5f); // 50% mais preciso
            }
            else if (posture == 2) // deitado
            {
                scrp.UpdateReticle(0.25f); // 75% mais preciso
            }
            else if (speed > 0.01f) // andando/correndo
            {
                scrp.UpdateReticle(1.5f); // 50% menos preciso
            }
            else // parado normal
            {
                scrp.UpdateReticle(1f); // precisão normal
            }

            //Impedir de andar pra traz

            // Diferença no eixo X
            Vector2 worldPosition = Camera.main.ScreenToWorldPoint(mousePosition);
            float deltaX = worldPosition.x - transform.localPosition.x;

            // Bloqueia o movimento dependendo do lado do reticle
            if (deltaX > 0 && moveInput.x < 0) // mira à direita, tentando andar à esquerda
            {
                moveInput.x = 0;
            }
            else if (deltaX < 0 && moveInput.x > 0) // mira à esquerda, tentando andar à direita
            {
                moveInput.x = 0;
            }

        }
    }

    private void LateUpdate()
    {
        SyncAnimators();
    }

    void FixedUpdate()
    { 
        isGrounded = IsGrounded();

        // Atualiza estado da animação antes de usar
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        isInImpact = state.IsName("Impact");

        UpdateAnimations();

        if (!isInImpact)
        {
            float speed = GetCurrentSpeed();
            rb.linearVelocity = new Vector2(moveInput.x * speed, rb.linearVelocity.y);
        }
        else
        {
            // Travar horizontal, mas manter vertical
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        }

        if (!isTurretMode || reloading)
        {
            // Espelhar sprite
            if (moveInput.x > 0.01f)
            {
                transform.localScale = new Vector3(1, 1, 1);
                
            }
            else if (moveInput.x < -0.01f)
            {
                transform.localScale = new Vector3(-1, 1, 1);
                
            }
        }

        if (isTurretMode)
        {
            Vector2 mousePosition = Mouse.current.position.ReadValue();
            Vector2 worldPosition = Camera.main.ScreenToWorldPoint(mousePosition);

            // Posição X do personagem e da mira
            float direction = worldPosition.x - transform.position.x;

            // Mirror para esquerda ou direita
            if (direction > 0 && transform.localScale.x < 0)
            {
                transform.localScale = new Vector3(1, 1, 1);

            }
            else if (direction < 0 && transform.localScale.x > 0)
            {
                transform.localScale = new Vector3(-1, 1, 1);

            }

        }
        if(transform.localScale.x > 0)
        {
            isMirrored = false;
        }
        else
        {
            isMirrored = true;
        }
    }
    private void OnTriggerPressed(InputAction.CallbackContext obj)
    {
        
        if (isTurretMode && inventory.currentEquippedWeapon != null)
        {
            isHoldingTrigger = true;
            if (shootingRoutine == null)
            {
                if (!canShoot) return;

                if (inventory.currentEquippedWeapon.weaponName.Contains("Shotgun") || inventory.currentEquippedWeapon.weaponName.Contains("Springfield"))
                {
                    ShootShotgun();
                }
                else
                {
                   shootingRoutine = StartCoroutine(ShootingLoop());
                }
                
            }
        }
    }

    private void OnTriggerReleased(InputAction.CallbackContext obj)
    {
        isHoldingTrigger = false;
        if (shootingRoutine != null)
        {
            StopCoroutine(shootingRoutine);
            shootingRoutine = null;
        }
    }
    private IEnumerator ReloadRoutine()
    {
        reloading = true;
        EnableEquipAnimators(false);
        animator.SetLayerWeight(0, 0f);
        animator.SetLayerWeight(1, 1f);

        headAnimator.SetLayerWeight(0, 0f);
        headAnimator.SetLayerWeight(1, 0f);
        headAnimator.SetLayerWeight(2, 1f);
        headAnimator.GetComponent<SpriteRenderer>().enabled = true;

        turretAnimator.GetComponent<SpriteRenderer>().enabled = true;

        turretAnimator.SetTrigger("Reload");

        yield return new WaitForSeconds(2);
        headAnimator.GetComponent<SpriteRenderer>().enabled = false;
        turretAnimator.GetComponent<SpriteRenderer>().enabled = false;
        inventory.Reload(inventory.currentEquippedWeapon);
        animator.SetLayerWeight(0, 1f);
        animator.SetLayerWeight(1, 0f);
        EnableEquipAnimators(true);
        reloading = false;
        yield break;

    }
    IEnumerator PumpActionDelay()
    {
        
        canShoot = false;

        turretAnimator.SetTrigger("Pump"); // animação de engatilhar

        yield return new WaitForSeconds(1);

        canShoot = true;
        if (inputActions.Player.TurretMode.ReadValue<float>() > 0)
        {
            EnterTurretMode();
        }
        else
        {
            ExitTurretMode();
        }
        


    }

    IEnumerator ReloadShotgun()
    {
        Weapon weapon = inventory.currentEquippedWeapon;

        reloading = true;
        EnableEquipAnimators(false);
        animator.SetLayerWeight(0, 0f);
        animator.SetLayerWeight(1, 1f);

        headAnimator.SetLayerWeight(0, 0f);
        headAnimator.SetLayerWeight(1, 0f);
        headAnimator.SetLayerWeight(2, 1f);
        headAnimator.GetComponent<SpriteRenderer>().enabled = true;

        var ammoItem = inventory.ammoInventory.Find(a => a.weaponName.Contains(weapon.weaponName));

        while (weapon.ammo < weapon.clipSize && ammoItem != null && ammoItem.ammo > 0)
        {


            turretAnimator.GetComponent<SpriteRenderer>().enabled = true;

            // Animação de inserir cartucho
            turretAnimator.SetTrigger("Reload");

            // Espera até o final da animação (ou ponto que o cartucho entra)
            yield return new WaitForSeconds(0.8f);

            // Adiciona 1 cartucho
            weapon.ammo++;
            ammoItem.ammo--;

            // Pequeno delay entre cartuchos
            yield return new WaitForSeconds(0.1f);

            if (inputActions.Player.TurretMode.ReadValue<float>() > 0)
            {
                headAnimator.GetComponent<SpriteRenderer>().enabled = false;
                turretAnimator.GetComponent<SpriteRenderer>().enabled = false;
                animator.SetLayerWeight(0, 1f);
                animator.SetLayerWeight(1, 0f);
                EnableEquipAnimators(true);
                reloading = false;
                EnterTurretMode();
                yield break;
            }
        }
        headAnimator.GetComponent<SpriteRenderer>().enabled = false;
        turretAnimator.GetComponent<SpriteRenderer>().enabled = false;
        inventory.Reload(inventory.currentEquippedWeapon);
        animator.SetLayerWeight(0, 1f);
        animator.SetLayerWeight(1, 0f);
        EnableEquipAnimators(true);
        reloading = false;
    }

    private IEnumerator ShootingLoop()
    {
        Weapon actualWeapon = inventory.currentEquippedWeapon;
        GameObject turret = transform.Find("Turret").gameObject;
        Transform firePoint = turret.transform.Find("Firepoint");

        while (isHoldingTrigger)
        {
            if (actualWeapon.ammo > 0)
            {
                float spread = inventory.currentEquippedWeapon.spreadFire;

                if (animator.GetInteger("Posture") == 1)
                {
                    spread *= 0.5f; // 50% mais preciso
                }
                else if (animator.GetInteger("Posture") == 2)
                {
                    spread *= 0.25f; // 75% mais preciso
                }
                else if (animator.GetFloat("Speed") > 0.01)
                {
                    spread *= 1.5f; // 50% menos preciso
                }

                float randomAngle = Random.Range(-spread, spread);

                turretAnimator.SetTrigger("Shoot");
                Quaternion spreadRotation = firePoint.rotation * Quaternion.Euler(0, 0, randomAngle);
                GameObject bullet = Instantiate(bulletPrefab, firePoint.position, spreadRotation);


                Rigidbody2D rb = bullet.GetComponent<Rigidbody2D>();
                rb.linearVelocity = firePoint.right * 10f;

                Destroy(bullet, actualWeapon.range);

                actualWeapon.ammo--;

                yield return new WaitForSeconds(actualWeapon.fireCadency);
            }
            else
            {
                yield break;
            }

        }
    }

    void ShootShotgun()
    {
        Weapon actualWeapon = inventory.currentEquippedWeapon;
        GameObject turret = transform.Find("Turret").gameObject;
        Transform firePoint = turret.transform.Find("Firepoint");

        if(actualWeapon.ammo > 0)
        {
            turretAnimator.SetTrigger("Shoot");
            int pellets = 4; // quantidade de projéteis
            if (inventory.currentEquippedWeapon.weaponName.Contains("Shotgun")) { pellets = 4; }
            else { pellets = 1; }


            float baseAngle = firePoint.eulerAngles.z;

            for (int i = 0; i < pellets; i++)
            {
                // spread dinâmico
                float spread = Random.Range(-inventory.currentEquippedWeapon.spreadFire, inventory.currentEquippedWeapon.spreadFire);
                float finalAngle = baseAngle + spread;

                Quaternion rotation = Quaternion.Euler(0, 0, finalAngle);
                GameObject bullet = Instantiate(bulletPrefab, firePoint.position, rotation);

                Rigidbody2D rb = bullet.GetComponent<Rigidbody2D>();
                rb.linearVelocity = firePoint.right * 10f;

                Destroy(bullet, actualWeapon.range);
            }
            actualWeapon.ammo--;

            StartCoroutine(PumpActionDelay());
        }
    }

    private void OnTurretModePressed(InputAction.CallbackContext context)
    {
        if (!reloading)
        {
            EnterTurretMode();
        }
        
    }

    private void OnTurretModeReleased(InputAction.CallbackContext context)
    {
            ExitTurretMode();        
    }
    private void EnterTurretMode()
    {
        isTurretMode = true;
        // Ativar a mira
        aimReticle.SetActive(true);
        foreach (Transform child in aimReticle.transform)
        {
            child.gameObject.SetActive(true); // ativa cada filho
        }

        // Alterar parâmetro no Animator
        animator.SetBool("IsInTurretMode", true);
        animator.SetLayerWeight(0, 0f);  // desativa base
        animator.SetLayerWeight(1, 1f);  // ativa torreta

        // Você pode aqui também: desativar movimentação, pulo, etc.

    }

    private void ExitTurretMode()
    {
        if (isTurretMode && canShoot)
        { 
            // Esconder mira
            aimReticle.SetActive(false);
            foreach (Transform child in aimReticle.transform)
            {
                child.gameObject.SetActive(false); // ativa cada filho
            }

            // Resetar animador
            animator.SetBool("IsInTurretMode", false);
            animator.SetLayerWeight(0, 1f);  // ativa base
            animator.SetLayerWeight(1, 0f);  // desativa torreta

            // Reativar Animators
            EnableEquipAnimators(true);

            // Reativar controles normais
            isTurretMode = false;
        }
    }

    



    private void EnableEquipAnimators(bool v)
    {
        noneAnimator.gameObject.SetActive(v);
    }

    private void SyncAnimators()
    {
        CopyAnimatorParameters(headAnimator);
        CopyAnimatorParameters(noneAnimator);
        CopyAnimatorParameters(mp40Animator);
        CopyAnimatorParameters(thompsonAnimator);
        CopyAnimatorParameters(pistolAnimator);
        CopyAnimatorParameters(revolverAnimator);
        CopyAnimatorParameters(shotgunAnimator);
        CopyAnimatorParameters(springAnimator);

        AnimatorStateInfo mainState = animator.GetCurrentAnimatorStateInfo(0);

        if (mainState.IsName("Impact") && !impactTriggered)
        {
            mp40Animator.SetTrigger("Impact");
            noneAnimator.SetTrigger("Impact");
            thompsonAnimator.SetTrigger("Impact");
            springAnimator.SetTrigger("Impact");
            pistolAnimator.SetTrigger("Impact");
            revolverAnimator.SetTrigger("Impact");
            shotgunAnimator.SetTrigger("Impact");
            headAnimator.SetTrigger("Impact");
            impactTriggered = true;
        }
        else if (!mainState.IsName("Impact"))
        {
            impactTriggered = false; // reset para próxima vez
        }

        AimHead();

        if (!isTurretMode && !reloading)
        {
            turretAnimator.GetComponent<SpriteRenderer>().enabled = false;
            foreach (var animator in weaponAnimators.Values)
            {
                animator.GetComponent<SpriteRenderer>().enabled = false;
            }
            noneAnimator.GetComponent<SpriteRenderer>().enabled = false;
            // Verifica se há uma arma equipada
            if (inventory.currentEquippedWeapon != null)
            {
                string weaponName = inventory.currentEquippedWeapon.weaponName;

                // Ativa o correspondente se existir
                if (weaponAnimators.TryGetValue(weaponName, out Animator activeAnimator))
                {
                    activeAnimator.GetComponent<SpriteRenderer>().enabled = true;
                }
                else
                {
                    noneAnimator.GetComponent<SpriteRenderer>().enabled = true; // fallback se não encontrou
                }
            }
            else
            {
                noneAnimator.GetComponent<SpriteRenderer>().enabled = true;
            }


        }
        else
        {
            foreach (var animator in weaponAnimators.Values)
            {
                animator.GetComponent<SpriteRenderer>().enabled = false;
            }
            if (inventory.currentEquippedWeapon == null) { noneAnimator.GetComponent<SpriteRenderer>().enabled = true; CopyAnimatorParameters(noneAnimator); }
            else { noneAnimator.GetComponent<SpriteRenderer>().enabled = false; } 
            
            TurretConfig();
        }
       
    }

    private void TurretConfig()
    {
        if(inventory.currentEquippedWeapon != null)
        {
            turretAnimator.GetComponent<SpriteRenderer>().enabled = true;

            GameObject turret = transform.Find("Turret").gameObject;
            GameObject holder = turret.transform.Find("Holder").gameObject;
            int actualposture = animator.GetInteger("Posture");
            Weapon actualWeapon = inventory.currentEquippedWeapon;



            Vector3 aimWorldPos = Camera.main.ScreenToWorldPoint(aimReticle.transform.position);

            Vector3 direction = aimWorldPos - turret.transform.position; // direção da mira
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg; // converte para graus

            if (!reloading)
            {
                turret.transform.rotation = Quaternion.Euler(0, 0, angle); // aplica rotação
            }
            else
            {
                if (!isMirrored)
                {
                    Vector3 scale = turret.transform.localScale;
                    scale.x = Mathf.Abs(scale.x);
                    scale.y = Mathf.Abs(scale.y);
                    turret.transform.localScale = scale;
                    turret.transform.rotation = Quaternion.Euler(0, 0, 0);
                }
                else
                {
                    Vector3 scale = turret.transform.localScale;
                    scale.x = -Mathf.Abs(scale.x);
                    scale.y = -Mathf.Abs(scale.y);
                    turret.transform.localScale = scale;
                    turret.transform.rotation = Quaternion.Euler(0, 0, 180);
                }

            }
            
            float offsetX = Mathf.Sin(angle * Mathf.Deg2Rad) * 0.07f;
            float offsetY = Mathf.Sin(angle * Mathf.Deg2Rad) * 0.06f;
            if (aimWorldPos.y < transform.position.y)
                offsetX *= -1f;
                offsetY *= -1f;

            for (int i = 0; i <= 5; i++)
            {
                turretAnimator.SetLayerWeight(i, 0f);
            }

            switch (actualWeapon.weaponName)
            {
                case "Mp40":
                    turretAnimator.SetLayerWeight(0, 1f);
                    holder.transform.localPosition = new Vector3(0.24f, 0.08f, 0f);
                    if (actualposture.Equals(0)) 
                    {
                        if (animator.GetFloat("Speed") > 0f) { turret.transform.localPosition = new Vector3(-0.02f + offsetX, 0.4f, 0f); }
                        else { turret.transform.localPosition = new Vector3(-0.1f + offsetX, 0.4f, 0f); }

                    }
                    if (actualposture.Equals(1)) { turret.transform.localPosition = new Vector3(-0.02f + offsetX, 0.28f, 0f); }
                    if (actualposture.Equals(2)) { turret.transform.localPosition = new Vector3( 0.04f + offsetX, 0.12f, 0f); }
                    break;
                case "Pistol":
                    turretAnimator.SetLayerWeight(1, 1f);
                    holder.transform.localPosition = new Vector3(0.24f, 0.08f, 0f);
                    if (actualposture.Equals(0))
                    {
                        if (aimWorldPos.y < transform.position.y)
                        {
                            if (animator.GetFloat("Speed") > 0f) { turret.transform.localPosition = new Vector3(-0.02f, 0.4f + offsetY, 0f); }
                            else {                                 turret.transform.localPosition = new Vector3(-0.1f , 0.4f + offsetY, 0f); }
                        }
                        else
                        {
                            if (animator.GetFloat("Speed") > 0f) { turret.transform.localPosition = new Vector3(-0.02f + offsetX, 0.4f + offsetY, 0f); }
                            else {                                 turret.transform.localPosition = new Vector3(-0.1f  + offsetX,  0.4f + offsetY, 0f); }
                        }
                    }
                    if (actualposture.Equals(1)) { turret.transform.localPosition = new Vector3(-0.02f,  0.28f + offsetY , 0f); }
                    if (actualposture.Equals(2)) { turret.transform.localPosition = new Vector3( 0.04f , 0.12f + offsetY, 0f); }
                    break;
                case "Revolver":
                    turretAnimator.SetLayerWeight(2, 1f);
                    holder.transform.localPosition = new Vector3(0.24f, 0.08f, 0f);
                    if (actualposture.Equals(0))
                    {
                        if (aimWorldPos.y < transform.position.y)
                        {
                            if (animator.GetFloat("Speed") > 0f) { turret.transform.localPosition = new Vector3(-0.02f, 0.4f + offsetY, 0f); }
                            else { turret.transform.localPosition = new Vector3(-0.1f, 0.4f + offsetY, 0f); }
                        }
                        else
                        {
                            if (animator.GetFloat("Speed") > 0f) { turret.transform.localPosition = new Vector3(-0.02f + offsetX, 0.4f + offsetY, 0f); }
                            else { turret.transform.localPosition = new Vector3(-0.1f + offsetX, 0.4f + offsetY, 0f); }
                        }
                    }
                    if (actualposture.Equals(1)) { turret.transform.localPosition = new Vector3(-0.02f, 0.28f + offsetY, 0f); }
                    if (actualposture.Equals(2)) { turret.transform.localPosition = new Vector3(0.04f, 0.12f + offsetY, 0f); }
                    break;
                case "Shotgun":
                    turretAnimator.SetLayerWeight(3, 1f);
                    holder.transform.localPosition = new Vector3(0.24f, 0.08f, 0f);
                    if (actualposture.Equals(0))
                    {
                        if (animator.GetFloat("Speed") > 0f) { turret.transform.localPosition = new Vector3(-0.02f + offsetX, 0.4f, 0f); }
                        else { turret.transform.localPosition = new Vector3(-0.1f + offsetX, 0.4f, 0f); }

                    }
                    if (actualposture.Equals(1)) { turret.transform.localPosition = new Vector3(-0.02f + offsetX, 0.28f, 0f); }
                    if (actualposture.Equals(2)) { turret.transform.localPosition = new Vector3(0.04f + offsetX, 0.12f, 0f); }
                    break;
                case "Springfield":
                    turretAnimator.SetLayerWeight(4, 1f);
                    holder.transform.localPosition = new Vector3(0.24f, 0.08f, 0f);
                    if (actualposture.Equals(0))
                    {
                        if (animator.GetFloat("Speed") > 0f) { turret.transform.localPosition = new Vector3(-0.02f + offsetX, 0.4f, 0f); }
                        else { turret.transform.localPosition = new Vector3(-0.1f + offsetX, 0.4f, 0f); }

                    }
                    if (actualposture.Equals(1)) { turret.transform.localPosition = new Vector3(-0.02f + offsetX, 0.28f, 0f); }
                    if (actualposture.Equals(2)) { turret.transform.localPosition = new Vector3(0.04f + offsetX, 0.12f, 0f); }
                    break;
                case "Thompson":
                    turretAnimator.SetLayerWeight(5, 1f);
                    holder.transform.localPosition = new Vector3(0.24f, 0.08f, 0f);
                    if (actualposture.Equals(0))
                    {
                        if (animator.GetFloat("Speed") > 0f) { turret.transform.localPosition = new Vector3(-0.02f + offsetX, 0.4f, 0f); }
                        else { turret.transform.localPosition = new Vector3(-0.1f + offsetX, 0.4f, 0f); }

                    }
                    if (actualposture.Equals(1)) { turret.transform.localPosition = new Vector3(-0.02f + offsetX, 0.28f, 0f); }
                    if (actualposture.Equals(2)) { turret.transform.localPosition = new Vector3(0.04f + offsetX, 0.12f, 0f); }
                    break;
            }

            if (!reloading)
            {
                //mirror
                if (aimWorldPos.x > transform.position.x)
                {
                    Vector3 scale = turret.transform.localScale;
                    scale.x = Mathf.Abs(scale.x); 
                    scale.y = Mathf.Abs(scale.y);
                    turret.transform.localScale = scale;
                }
                else
                {
                    Vector3 scale = turret.transform.localScale;
                    scale.x = -Mathf.Abs(scale.x); 
                    scale.y = -Mathf.Abs(scale.y);
                    turret.transform.localScale = scale;
                }
            }

        }
    }

    private void AimHead()
    {
        

        Vector2 playerScreenPos = Camera.main.WorldToScreenPoint(transform.position);
        float playerY = playerScreenPos.y;
        float aimY = aimReticle.transform.position.y;

        bool isAimAbove = aimY > playerY + 90f;
        bool isAimBelow = aimY < playerY - 50f;
        if(!reloading)
        {
            if (isAimAbove)
            {
                headAnimator.SetLayerWeight(0, 0f);
                headAnimator.SetLayerWeight(1, 1f);
                headAnimator.SetLayerWeight(2, 0f);
            }
            if (isAimBelow)
            {
                headAnimator.SetLayerWeight(0, 0f);
                headAnimator.SetLayerWeight(1, 0f);
                headAnimator.SetLayerWeight(2, 1f);
            }
            if (!isAimAbove && !isAimBelow)
            {
                headAnimator.SetLayerWeight(0, 1f);
                headAnimator.SetLayerWeight(1, 0f);
                headAnimator.SetLayerWeight(2, 0f);
            }
        }


        if (isTurretMode || reloading)
        {
            headAnimator.GetComponent<SpriteRenderer>().enabled = true;
        }
        else
        {
            headAnimator.GetComponent<SpriteRenderer>().enabled = false;
        }
        

    }

    void CopyAnimatorParameters(Animator target)
    {
        target.SetFloat("Speed", animator.GetFloat("Speed"));
        target.SetInteger("Posture", animator.GetInteger("Posture"));
        target.SetBool("IsJumping", animator.GetBool("IsJumping"));
        target.SetBool("IsFalling", animator.GetBool("IsFalling"));
    }

    private bool CanStandUpFromCrouch()
    {
        return !Physics2D.OverlapBox(headCheckStanding.position, headCheckSize, 0f, groundLayer);
    }

    private bool CanStandUpFromProne()
    {
        return !Physics2D.OverlapBox(headCheckCrouched.position, headCheckSize, 0f, groundLayer);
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

    void TryJump()
    {
        if (isGrounded && currentPosture != Posture.Prone && currentPosture != Posture.Crouched)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            isGrounded = false;

            animator.SetTrigger("IsJumping");
            animator.ResetTrigger("IsFalling");
            animator.ResetTrigger("Impact");
        }
    }

    void IncreasePosture()
    {
        if(currentPosture == Posture.Crouched)
    {
            if (CanStandUpFromCrouch())
            {
                currentPosture = Posture.Standing;
                UpdateCollider();
            }
        }
    else if (currentPosture == Posture.Prone)
        {
            if (CanStandUpFromProne())
            {
                currentPosture = Posture.Crouched;
                UpdateCollider();
            }
        }
    }

    void DecreasePosture()
    {
        if (currentPosture == Posture.Standing)
            currentPosture = Posture.Crouched;
        else if (currentPosture == Posture.Crouched)
            currentPosture = Posture.Prone;
        UpdateCollider();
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

    private void UpdateAnimations()
    {
        float verticalVelocity = rb.linearVelocity.y;

        if (!isGrounded)
        {
            if (verticalVelocity < -0.1f)
            {
                animator.SetTrigger("IsFalling");
                animator.ResetTrigger("IsJumping");
            }
        }
        else
        {
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.IsName("Jump") || state.IsName("Fall"))
            {
                animator.SetTrigger("Impact");
            }

            animator.ResetTrigger("IsJumping");
            animator.ResetTrigger("IsFalling");
        }

        animator.SetFloat("Speed", Mathf.Abs(moveInput.x));
        animator.SetInteger("Posture", (int)currentPosture);
    }
    bool IsGrounded()
    {
        Collider2D hit = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        return hit != null;
    }
}
