using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WeaponUIManager : MonoBehaviour
{
    public Image primaryIcon;
    public Image secondaryIcon;
    public Image meleeIcon;
    public Image equippedIcon;

    private Dictionary<string, Sprite> weaponIcons;

    public Sprite mp40_icon;
    public Sprite pistol_icon;
    public Sprite revolver_icon;
    public Sprite shotgun_icon;
    public Sprite thompson_icon;
    public Sprite spring_icon;
    public Sprite knife_icon;
    public GameObject player;
    private PlayerInventory inventory;

    public TextMeshProUGUI extraAmmo;
    public TextMeshProUGUI ammo;


    // Esses sprites podem ser carregados dinamicamente ou referenciados direto no Inspector
    //public Sprite defaultPlaceholder;
    private void Start()
    {
        inventory = player.GetComponent<PlayerInventory>();
        UpdateMeleeIcon(knife_icon);
        weaponIcons = new Dictionary<string, Sprite>()
    {
        {"Mp40", mp40_icon},
        {"Shotgun", shotgun_icon},
        {"Springfield", spring_icon},
        {"Thompson", thompson_icon},
        {"Pistol", pistol_icon},
        {"Revolver", revolver_icon},
        {"Knife", knife_icon}
    };
    }

    private void FixedUpdate()
    {

        if (inventory != null && inventory.currentEquippedWeapon != null)
        {
            extraAmmo.enabled = true;
            ammo.enabled = true;
            extraAmmo.text = inventory.ammoInventory.Find(w => w.weaponName.Contains(inventory.currentEquippedWeapon.weaponName)).ammo.ToString();
            ammo.text = inventory.currentEquippedWeapon.ammo.ToString();
        }
        else
        {
            extraAmmo.enabled = false;
            ammo.enabled = false;
        }
        
        if (inventory != null && inventory.currentEquippedWeapon != null)
        {
            equippedIcon.GetComponent<Image>().enabled = true;
            weaponIcons.TryGetValue(inventory.currentEquippedWeapon.weaponName, out Sprite icon);
            UpdateEquippedIcon(icon);
        }
        else if (equippedIcon != null)
        {
            UpdateEquippedIcon(knife_icon);
        }
        if (inventory != null && inventory.primaryWeapon != null)
        {
            primaryIcon.GetComponent<Image>().enabled = true;
            weaponIcons.TryGetValue(inventory.primaryWeapon.weaponName, out Sprite icon);
            UpdatePrimaryIcon(icon);
        }
        else if (primaryIcon != null)
        {
            primaryIcon.GetComponent<Image>().enabled = false;
        }
        if (inventory != null && inventory.secondaryWeapon != null)
        {
            secondaryIcon.GetComponent<Image>().enabled = true;
            weaponIcons.TryGetValue(inventory.secondaryWeapon.weaponName, out Sprite icon);
            UpdateSecondaryIcon(icon);
        }
        else if(secondaryIcon != null)
        {
            secondaryIcon.GetComponent<Image>().enabled = false;
        }
    }

    public void UpdatePrimaryIcon(Sprite newIcon)
    {
        if(newIcon != null)
        {
            primaryIcon.sprite = newIcon;
        }
    }

    public void UpdateSecondaryIcon(Sprite newIcon)
    {
        if (newIcon != null)
        {
            secondaryIcon.sprite = newIcon;
        }
    }

    public void UpdateMeleeIcon(Sprite newIcon)
    {
        if (newIcon != null)
        {
            meleeIcon.sprite = newIcon;
        }
    }

    public void UpdateEquippedIcon(Sprite newIcon)
    {
        if (newIcon != null)
        {
            equippedIcon.sprite = newIcon;
        }
    }
}