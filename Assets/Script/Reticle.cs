using UnityEngine;

public class Reticle : MonoBehaviour
{
    [SerializeField] private Transform topPart;
    [SerializeField] private Transform bottomPart;
    [SerializeField] private Transform leftPart;
    [SerializeField] private Transform rightPart;

    [SerializeField] private float baseDistance = 2f; // distância em pixels/unidades no spread 0
    [SerializeField] private float spreadMultiplier = 1f; // quanto a distância aumenta por grau de spread

    public void UpdateReticle(float spread)
    {
        float offset = baseDistance + (spread * spreadMultiplier);

        // Move cada parte do retículo
        topPart.localPosition = new Vector3(0, offset, 0);
        bottomPart.localPosition = new Vector3(0, -offset, 0);
        leftPart.localPosition = new Vector3(-offset, 0, 0);
        rightPart.localPosition = new Vector3(offset, 0, 0);
    }
}
