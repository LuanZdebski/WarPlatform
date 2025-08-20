using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInventory : MonoBehaviour
{
    public Weapon primaryWeapon;
    public Weapon secondaryWeapon;
    public Weapon grenade;

    public Weapon currentEquippedWeapon;

    public List<AmmoInventory> ammoInventory = new List<AmmoInventory>();

    private PlayerInputActions inputActions;
    private bool pickup = false;

    private void Awake()
    {

        inputActions = new PlayerInputActions();

        inputActions.Player.EquipPrimary.performed += ctx => EquipWeapon(primaryWeapon);
        inputActions.Player.EquipSecundary.performed += ctx => EquipWeapon(secondaryWeapon);
        inputActions.Player.EquipMelle.performed += ctx => EquipWeapon(null);
        inputActions.Player.ThrowGranade.performed += ctx => UseGrenade();

    }

    private void OnEnable()
    {
        inputActions.Enable();

        inputActions.Player.Pickup.started += OnPickupPerformed;
        inputActions.Player.Pickup.canceled += OnPickupReleased;

    }
    private void Update()
    {
        VerifyNearItens();
    }

    

    private void VerifyNearItens()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 0.1f);
        foreach (var hit in hits)
        {
            var weapon = hit.GetComponent<Weapon>();
            var item = hit.GetComponent<Item>();
            if (weapon != null)
            {
                TryPickupWeapon(weapon);
            }
            else if (item != null)
            {
                TryPickupItem(item);
            }
        }
    }

    private void TryPickupItem(Item item)
    {
        switch (item.itenName)
        {
            case "AmmoBox":
                if (primaryWeapon != null || secondaryWeapon != null)
                {
                    AmmoInventory ammoItem1 = null;
                    AmmoInventory ammoItem2 = null;
                    if (primaryWeapon != null) { ammoItem1 = ammoInventory.Find(a => a.weaponName.Contains(primaryWeapon.weaponName)); }
                    if (secondaryWeapon != null) { ammoItem2 = ammoInventory.Find(a => a.weaponName.Contains(secondaryWeapon.weaponName)); }
                    
                    bool needsAmmo = ammoItem1 != null && primaryWeapon != null && ammoItem1.ammo < primaryWeapon.maxExtraAmmo ||
                                     ammoItem2 != null && secondaryWeapon != null && ammoItem2.ammo < secondaryWeapon.maxExtraAmmo;

                    if (needsAmmo)
                    {
                        if (primaryWeapon != null) { ammoItem1.ammo = primaryWeapon.maxExtraAmmo; }
                        if (secondaryWeapon != null) { ammoItem2.ammo = secondaryWeapon.maxExtraAmmo; }
                        
                        Destroy(item.gameObject);
                    }
                }

                break;
        }

    }

    private void OnPickupPerformed(InputAction.CallbackContext obj)
    {
        pickup = true;
    }
    private void OnPickupReleased(InputAction.CallbackContext obj)
    {
        pickup = false;
    }

    private void OnDisable()
    {
        inputActions.Disable();
    }

    void EquipWeapon(Weapon weapon)
    {
        currentEquippedWeapon = weapon;

        if (weapon == null)
        {
            Debug.Log("Equipou a faca");
        }
        else
        {
            Debug.Log("Equipou: " + weapon.weaponName);
        }
    }

    void UseGrenade()
    {
        if (grenade != null && grenade.ammo > 0)
        {
            //grenade.Use();
            grenade.ammo--;

            if (grenade.ammo <= 0)
            {
                grenade = null;
            }
        }
    }

    void TryPickupWeapon(Weapon weapon)
    {
        bool haveThisWeapon = primaryWeapon != null && weapon.weaponName.Contains(primaryWeapon.weaponName) || secondaryWeapon != null && weapon.weaponName.Contains(secondaryWeapon.weaponName);
        if (haveThisWeapon)
        {
            if(ammoInventory.Find(a => a.weaponName.Contains(weapon.weaponName)).ammo < weapon.maxExtraAmmo)
            {
                PickupSameWeapon(weapon);
            }    
        }
        else
        {
            if (pickup)
            {
                PickupNewWeapon(weapon);
            }     
        }
    }

    public bool CanReload(Weapon weapon)
    {
        var ammoItem = ammoInventory.Find(a => a.weaponName.Contains(weapon.weaponName));
        return ammoItem != null && ammoItem.ammo > 0 && weapon.ammo < weapon.clipSize;
    }

    public void Reload(Weapon weapon)
    {
        var ammoItem = ammoInventory.Find(a => a.weaponName.Contains(weapon.weaponName));
        if (ammoItem != null && ammoItem.ammo > 0)
        {
            int neededBullets = weapon.clipSize - weapon.ammo;
            int bulletsToLoad = Mathf.Min(neededBullets, ammoItem.ammo);

            weapon.ammo += bulletsToLoad;
            ammoItem.ammo -= bulletsToLoad;

            Debug.Log("Munição de " + weapon.weaponName + " restante: " + ammoItem.ammo);
        }
    }
    void PickupSameWeapon(Weapon weaponOnGround)
    {
        WeaponSlotType slot = weaponOnGround.slotType;
        Weapon existingWeapon = GetWeaponBySlot(slot);

        if (existingWeapon != null && existingWeapon.weaponName == weaponOnGround.weaponName)
        {
            // Encontra o item de munição correspondente no inventário
            var ammoItem = ammoInventory.Find(a => a.weaponName == weaponOnGround.weaponName);
            if (ammoItem != null)
            {
                ammoItem.ammo += weaponOnGround.ammo; // soma os clips coletados
            }
            else
            {
                // Se não tiver munição dessa arma no inventário, adiciona um novo
                ammoInventory.Add(new AmmoInventory { weaponName = weaponOnGround.weaponName, ammo = weaponOnGround.ammo, bulletsPerClip = weaponOnGround.clipSize });
            }

            Destroy(weaponOnGround.gameObject);

        }
    }

    void PickupNewWeapon(Weapon weaponOnGround)
    {
        WeaponSlotType slot = weaponOnGround.slotType;
        Weapon existingWeapon = GetWeaponBySlot(slot);
        pickup = false;

        // Se já tem arma diferente no slot, dropa ela no chão
        if (existingWeapon != null)
        {
            DropWeapon(existingWeapon);
            if (slot.Equals(WeaponSlotType.Primary))
            {
                primaryWeapon = null;
            }
            if (slot.Equals(WeaponSlotType.Secondary))
            {
                secondaryWeapon = null;
            }
        }

        // Instancia a nova arma no inventário (invisível)
        Weapon weaponInstance = Instantiate(weaponOnGround);
        weaponInstance.name = weaponInstance.name.Replace("(Clone)", "");
        weaponInstance.gameObject.SetActive(false);

        SetWeaponBySlot(slot, weaponInstance);
        EquipWeapon(weaponInstance);

        ammoInventory.Add(new AmmoInventory { weaponName = weaponOnGround.weaponName, bulletsPerClip = weaponOnGround.clipSize });
        Destroy(weaponOnGround.gameObject);
    }

    void DropWeapon(Weapon weaponToDrop)
    {
        // Instancia uma cópia visível da arma no chão, na posição do player
        Vector3 dropPosition = transform.position + transform.right * 0.1f; // um pouco na frente do player
        Weapon droppedWeapon = Instantiate(weaponToDrop, dropPosition, Quaternion.identity);
        droppedWeapon.gameObject.SetActive(true);

        // Remove arma do inventário e destrói o objeto invisível guardado
        Destroy(weaponToDrop.gameObject);
    }

    Weapon GetWeaponBySlot(WeaponSlotType slot)
    {
        return slot switch
        {
            WeaponSlotType.Primary => primaryWeapon,
            WeaponSlotType.Secondary => secondaryWeapon,
            WeaponSlotType.Grenade => grenade,
            _ => null
        };
    }

    void SetWeaponBySlot(WeaponSlotType slot, Weapon weapon)
    {
        switch (slot)
        {
            case WeaponSlotType.Primary:
                primaryWeapon = weapon;
                break;
            case WeaponSlotType.Secondary:
                secondaryWeapon = weapon;
                break;
            case WeaponSlotType.Grenade:
                grenade = weapon;
                break;
        }
    }
}
