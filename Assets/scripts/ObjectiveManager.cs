using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ObjectiveManager : MonoBehaviour
{
    public static ObjectiveManager Instance;

    public string currentTarget;
    public int score = 0;

    public TMP_Text objectiveText;
    [SerializeField] private Material[] roofCycleMaterials;
    [SerializeField] private Material whiteRoofMaterial;

    [Header("Automatic camera rotation")]
    [SerializeField] private Player player;
    [SerializeField] private Transform stallLookTarget;
    private string destinationTarget;
    private bool routeActive;
    private bool firstStallVisited;
    private bool colorCyclesStarted;
    private bool tickingStarted = false;
    private int lives = StartingLives;
    private float currentRouteFlashDuration = InitialRouteFlashDuration;
    private MarketStall[] stalls;

    private const float RouteFlashDelay = 2f;
    private const float InitialRouteFlashDuration = 3f;
    private const float MinimumRouteFlashDuration = 0.35f;
    private const float InitialColorInterval = 10f;
    private const float MinimumColorInterval = 0.35f;
    private const float ColorIntervalMultiplier = 0.9f;
    private const float FastRouteSeconds = 10f;
    private const float SlowRouteSeconds = 60f;
    private const float TickingStartSeconds = 30f;
    private const int MinimumRoutePoints = 1;
    private const int MaximumRoutePoints = 10;
    private const int StartingLives = 3;

    private float routeStartTime;

    private static readonly string[] stallNames =
    {
        "koju1",
        "koju2",
        "koju3",
        "koju4",
        "koju5",
        "koju6",
        "koju7",
        "koju8",
        "koju9",
        "koju10"
    };
    private readonly List<string> messageHistory = new List<string>();
    private const int MaxVisibleMessages = 5;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        currentTarget = "";
        objectiveText.text = "";
        stalls = FindObjectsByType<MarketStall>();

        if (roofCycleMaterials == null || roofCycleMaterials.Length < 2 || whiteRoofMaterial == null)
        {
            Debug.LogError("Assign at least two stall color materials and a white highlight material to ObjectiveManager.", this);
        }

        UpdateUI();
    }

    public void AloitaReitti()
    {
        if (routeActive)
        {
            ShowMessage("Finish the current route first.");
            Toast("Finish the current route first!", GameUI.InfoColor);
            return;
        }

        if (stallNames.Length < 2)
        {
            Debug.LogError("A route requires at least two stalls.");
            return;
        }

        int firstIndex = Random.Range(0, stallNames.Length);
        int destinationIndex = Random.Range(0, stallNames.Length - 1);
        if (destinationIndex >= firstIndex)
        {
            destinationIndex++;
        }

        string firstStall = stallNames[firstIndex];
        string destinationStall = stallNames[destinationIndex];
        currentTarget = firstStall;
        destinationTarget = destinationStall;
        firstStallVisited = false;
        routeActive = true;
        routeStartTime = Time.time;
        tickingStarted = false;

        // Turn the player towards the stalls before flashing
        if (player != null && stallLookTarget != null)
        {
            player.LookTowardsStalls(stallLookTarget);
        }

        if (HasRoofMaterials())
        {
            if (!colorCyclesStarted)
            {
                colorCyclesStarted = true;
                foreach (MarketStall stall in stalls)
                {
                    StartCoroutine(CycleStallColors(stall));
                }
            }

            float flashDuration = currentRouteFlashDuration;
            currentRouteFlashDuration = Mathf.Max(
                MinimumRouteFlashDuration,
                currentRouteFlashDuration * ColorIntervalMultiplier);
            StartCoroutine(FlashRouteStalls(firstStall, destinationStall, flashDuration));
        }

        ShowMessage("Follow the flashing stalls in order.");
        UpdateUI();
        Toast("Get ready! Watch the stalls.", GameUI.InfoColor);
        if (AudioManager.Instance != null)
        AudioManager.Instance.PlayRouteStarted();
    }

    public void YritaValitaKoju(string stallName)
    {
        if (!routeActive)
        {
            ShowMessage("Flash the stall order at the Home Base first.");
            Toast("Flash the stall order at the Home Base first!", GameUI.InfoColor);
            return;
        }

        if (stallName != currentTarget)
        {
            lives--;
            if (AudioManager.Instance != null)
            AudioManager.Instance.PlayWrongStall();
            routeActive = false;
            currentTarget = "";
            destinationTarget = "";
            firstStallVisited = false;
            ShowMessage("Wrong stall! Return to the Home Base for a new route.");
            UpdateUI();

            if (lives == 0)
            {
                ShowMessage("No lives left. Game over.");
                if (GameUI.Instance != null) GameUI.Instance.ShowGameOver(score);
                if (AudioManager.Instance != null)
                AudioManager.Instance.PlayGameOver();
                return;
            }

            Toast(
                "Wrong stall! Lives remaining: " + lives + "/" + StartingLives + ". Return to the Home Base.",
                GameUI.BadColor);
            return;
        }

        if (!firstStallVisited)
        {
            firstStallVisited = true;
            if (AudioManager.Instance != null)
            AudioManager.Instance.PlayCorrectStall();
            currentTarget = destinationTarget;
            ShowMessage("First stall reached. Continue to the second stall.");
            UpdateUI();
            Toast("Correct! Keep going...", GameUI.GoodColor);
            return;
        }

        float routeDuration = Time.time - routeStartTime;
        float completionProgress = Mathf.InverseLerp(FastRouteSeconds, SlowRouteSeconds, routeDuration);
        int routePoints = Mathf.RoundToInt(
            Mathf.Lerp(MaximumRoutePoints, MinimumRoutePoints, completionProgress));
        score += routePoints;
        if (AudioManager.Instance != null)
        AudioManager.Instance.PlayRouteCompleted();
        routeActive = false;
        currentTarget = "";
        destinationTarget = "";
        firstStallVisited = false;

        ShowMessage("Route complete! +" + routePoints + " points. Return to the Home Base.");
        UpdateUI();
        Toast("Route complete!  +" + routePoints + " points", GameUI.GoodColor);
    }

    private void Update()
    {
        if (!routeActive || !GameUI.IsPlaying)
            return;

        float routeDuration = Time.time - routeStartTime;

        if (routeDuration >= TickingStartSeconds && !tickingStarted) {
            tickingStarted = true;

            if (AudioManager.Instance != null) {
                AudioManager.Instance.StartTicking();
            }
        }
    }

    private void UpdateUI()
    {
        if (GameUI.Instance == null) return;
        GameUI.Instance.SetScore(score, lives);
    }

    private static void Toast(string message, Color color)
    {
        if (GameUI.Instance != null) GameUI.Instance.ShowToast(message, color);
    }

    private bool HasRoofMaterials()
    {
        return roofCycleMaterials != null &&
            roofCycleMaterials.Length > 1 &&
            whiteRoofMaterial != null;
    }

    private IEnumerator CycleStallColors(MarketStall stall)
    {
        float interval = InitialColorInterval;
        float intervalMultiplier = Random.Range(0.98f, 0.99f);
        int colorIndex = Random.Range(0, roofCycleMaterials.Length);
        stall.SetCycleMaterial(roofCycleMaterials[colorIndex]);

        while (true)
        {
            yield return new WaitForSeconds(interval);
            colorIndex = RandomColorIndexExcept(colorIndex);
            stall.SetCycleMaterial(roofCycleMaterials[colorIndex]);
            interval = Mathf.Max(MinimumColorInterval, interval * intervalMultiplier);
        }
    }

    private int RandomColorIndexExcept(int previousIndex)
    {
        int nextIndex = Random.Range(0, roofCycleMaterials.Length - 1);
        return nextIndex >= previousIndex ? nextIndex + 1 : nextIndex;
    }

    private IEnumerator FlashRouteStalls(string firstStallName, string destinationStallName, float flashDuration)
    {
        yield return new WaitForSeconds(RouteFlashDelay);
        Toast("Flashing now! Look at the stalls!", GameUI.InfoColor);
        yield return StartCoroutine(FlashStall(firstStallName, flashDuration));
        yield return StartCoroutine(FlashStall(destinationStallName, flashDuration));
    }

    private IEnumerator FlashStall(string stallName, float flashDuration)
    {
        MarketStall stall = FindStall(stallName);
        if (stall == null)
        {
            Debug.LogError("Could not find the market stall named " + stallName + ".", this);
            yield break;
        }

        yield return StartCoroutine(stall.FlashWhite(whiteRoofMaterial, flashDuration));
    }

    private MarketStall FindStall(string stallName)
    {
        foreach (MarketStall stall in stalls)
        {
            if (stall.stallName == stallName)
            {
                return stall;
            }
        }

        return null;
    }

    private void ShowMessage(string message)
    {
        messageHistory.Add(message);

        if (messageHistory.Count > MaxVisibleMessages)
        {
            messageHistory.RemoveAt(0);
        }

        objectiveText.text = string.Join("\n", messageHistory);
    }
}