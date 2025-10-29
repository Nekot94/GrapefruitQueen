using UnityEngine;

public class SkyboxAnimator : MonoBehaviour
{
    [Header("Star Twinkle Animation")]
    [SerializeField] private bool animateStarTwinkle = true;
    [SerializeField] private float twinkleSpeedMin = 0.5f;
    [SerializeField] private float twinkleSpeedMax = 3f;
    [SerializeField] private float twinkleChangeSpeed = 0.5f;

    [Header("Nebula Scale Animation")]
    [SerializeField] private bool animateNebulaScale = true;
    [SerializeField] private float nebulaScaleMin = 1.5f;
    [SerializeField] private float nebulaScaleMax = 3f;
    [SerializeField] private float nebulaScaleSpeed = 0.3f;

    [Header("Star Brightness Animation")]
    [SerializeField] private bool animateStarBrightness = false;
    [SerializeField] private float starBrightnessMin = 0.8f;
    [SerializeField] private float starBrightnessMax = 1.2f;
    [SerializeField] private float brightnessChangeSpeed = 0.4f;

    private Material skyboxMaterial;
    private float twinkleSpeedTarget;
    private float currentTwinkleSpeed;
    private float nebulaScaleTime;
    private float brightnessTime;

    private void OnEnable()
    {
        // Get the current skybox material
        skyboxMaterial = RenderSettings.skybox;

        if (skyboxMaterial == null)
        {
            Debug.LogWarning("SkyboxAnimator: No skybox material found!");
            enabled = false;
            return;
        }

        // Initialize values
        if (animateStarTwinkle)
        {
            currentTwinkleSpeed = skyboxMaterial.GetFloat("_StarTwinkleSpeed");
            twinkleSpeedTarget = Random.Range(twinkleSpeedMin, twinkleSpeedMax);
        }
    }

    private void Update()
    {
        if (skyboxMaterial == null) return;

        // Animate star twinkle speed
        if (animateStarTwinkle)
        {
            AnimateStarTwinkle();
        }

        // Animate nebula scale
        if (animateNebulaScale)
        {
            AnimateNebulaScale();
        }

        // Animate star brightness
        if (animateStarBrightness)
        {
            AnimateStarBrightness();
        }
    }

    private void AnimateStarTwinkle()
    {
        // Smoothly interpolate to target speed
        currentTwinkleSpeed = Mathf.Lerp(currentTwinkleSpeed, twinkleSpeedTarget, Time.deltaTime * twinkleChangeSpeed);

        // When close to target, pick a new target
        if (Mathf.Abs(currentTwinkleSpeed - twinkleSpeedTarget) < 0.1f)
        {
            twinkleSpeedTarget = Random.Range(twinkleSpeedMin, twinkleSpeedMax);
        }

        skyboxMaterial.SetFloat("_StarTwinkleSpeed", currentTwinkleSpeed);
    }

    private void AnimateNebulaScale()
    {
        nebulaScaleTime += Time.deltaTime * nebulaScaleSpeed;

        // Use sine wave for smooth oscillation
        float t = (Mathf.Sin(nebulaScaleTime) + 1f) * 0.5f; // Convert from [-1,1] to [0,1]
        float nebulaScale = Mathf.Lerp(nebulaScaleMin, nebulaScaleMax, t);

        skyboxMaterial.SetFloat("_NebulaScale", nebulaScale);
    }

    private void AnimateStarBrightness()
    {
        brightnessTime += Time.deltaTime * brightnessChangeSpeed;

        // Use sine wave for smooth oscillation
        float t = (Mathf.Sin(brightnessTime) + 1f) * 0.5f;
        float brightness = Mathf.Lerp(starBrightnessMin, starBrightnessMax, t);

        skyboxMaterial.SetFloat("_StarBrightness", brightness);
    }

    private void OnDestroy()
    {
        // Reset skybox material to default values if needed
        // (Optional - comment out if you want changes to persist)
        /*
        if (skyboxMaterial != null)
        {
            skyboxMaterial.SetFloat("_StarTwinkleSpeed", 1f);
            skyboxMaterial.SetFloat("_NebulaScale", 2f);
            skyboxMaterial.SetFloat("_StarBrightness", 1f);
        }
        */
    }

    private void OnValidate()
    {
        // Ensure min/max values are correct
        if (twinkleSpeedMin > twinkleSpeedMax)
        {
            twinkleSpeedMax = twinkleSpeedMin;
        }

        if (nebulaScaleMin > nebulaScaleMax)
        {
            nebulaScaleMax = nebulaScaleMin;
        }

        if (starBrightnessMin > starBrightnessMax)
        {
            starBrightnessMax = starBrightnessMin;
        }
    }
}
