using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class MarketStall : MonoBehaviour
{
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private const float FlashEmissionIntensity = 2f;

    public string stallName = "Stall";
    [Tooltip("How far (in local units) the interaction trigger reaches outside the solid box.")]
    [SerializeField] private float interactionPadding = 0.3f;
    private bool playerNearby = false;
    private Renderer stallRenderer;
    private Material currentCycleMaterial;
    private bool flashingWhite;

    private void Awake()
    {
        // The scene's BoxCollider is a trigger: keep it (enlarged) for interaction and add a solid one for collisions.
        BoxCollider trigger = GetComponent<BoxCollider>();
        if (trigger != null && trigger.isTrigger)
        {
            BoxCollider solid = gameObject.AddComponent<BoxCollider>();
            solid.center = trigger.center;
            solid.size = trigger.size;
            trigger.size += Vector3.one * interactionPadding;
        }

        // Kinematic so stalls stay put; the hints depend on their positions.
        Rigidbody body = GetComponent<Rigidbody>();
        if (body == null)
        {
            body = gameObject.AddComponent<Rigidbody>();
        }
        body.isKinematic = true;
    }

    private void Start()
    {
        Renderer[] renderers = FindObjectsByType<Renderer>();
        float nearestDistance = float.PositiveInfinity;

        foreach (Renderer candidate in renderers)
        {
            if (!candidate.gameObject.name.StartsWith("SM_Bld_Stall_"))
            {
                continue;
            }

            float distance = (candidate.transform.position - transform.position).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                stallRenderer = candidate;
            }
        }

        if (stallRenderer == null)
        {
            Debug.LogError("Could not find a visible stall model for " + stallName + ".", this);
            return;
        }

        currentCycleMaterial = stallRenderer.sharedMaterial;
    }

    public void SetCycleMaterial(Material material)
    {
        if (material == null)
        {
            Debug.LogError("A stall color material is missing.", this);
            return;
        }

        currentCycleMaterial = material;
        if (stallRenderer != null && !flashingWhite)
        {
            stallRenderer.sharedMaterial = currentCycleMaterial;
        }
    }

    public IEnumerator FlashWhite(Material whiteMaterial, float duration)
    {
        if (stallRenderer == null)
        {
            yield break;
        }

        if (whiteMaterial == null)
        {
            Debug.LogError("The white stall highlight material is missing.", this);
            yield break;
        }

        MaterialPropertyBlock previousPropertyBlock = new MaterialPropertyBlock();
        stallRenderer.GetPropertyBlock(previousPropertyBlock);
        flashingWhite = true;
        stallRenderer.sharedMaterial = whiteMaterial;
        MaterialPropertyBlock flashPropertyBlock = new MaterialPropertyBlock();
        stallRenderer.GetPropertyBlock(flashPropertyBlock);
        flashPropertyBlock.SetColor(EmissionColorId, Color.white * FlashEmissionIntensity);
        stallRenderer.SetPropertyBlock(flashPropertyBlock);
        yield return new WaitForSeconds(duration);
        flashingWhite = false;
        stallRenderer.sharedMaterial = currentCycleMaterial;
        stallRenderer.SetPropertyBlock(previousPropertyBlock);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = true;
            if (GameUI.Instance != null) GameUI.Instance.ShowPrompt("Press <b>SPACE</b> to check this stall");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = false;
            if (GameUI.Instance != null) GameUI.Instance.HidePrompt();
        }
    }

    private void Update()
    {
        if (playerNearby &&
            GameUI.IsPlaying &&
            Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.YritaValitaKoju(stallName);
            }
        }
    }
}