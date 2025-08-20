using UnityEngine;

public class Weapon : MonoBehaviour
{
    public string weaponName;
    public WeaponSlotType slotType;
    public int clipSize;
    public int ammo;
    public int maxExtraAmmo;
    public float range;
    public float spreadFire;
    public GameObject prefab;
    public float fireCadency;
}
