using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class IceBlast : MonoBehaviour
{
    [SerializeField, ColorUsage(false)] Color tint = new Color(.46f, .88f, 1f);
    [SerializeField, Min(.05f)] float radius = 2f;
    [SerializeField, Min(.05f)] float crystalHeight = .9f;
    [SerializeField, Range(0f,.2f), Tooltip("Maximum distance of the main crystal feet from the impact, as a fraction of Radius.")]
    float footRadiusFraction = .14f;
    [SerializeField, Range(.45f,1f), Tooltip("Outward reach of the blades. Smaller values pull the tips inward while keeping the feet anchored.")]
    float fanSpread = 1f;
    [SerializeField] bool showSecondaryEffects = true;
    [SerializeField, Range(0, 24)] int shardCount = 12;
    [SerializeField, HideInInspector] Mesh solidMesh, frostMesh;
    [SerializeField, HideInInspector] Material solidMaterial, frostMaterial;

    static readonly int Age = Shader.PropertyToID("_BlastAge");
    static readonly int Shape = Shader.PropertyToID("_BlastShape");
    static readonly int Tint = Shader.PropertyToID("_BlastTint");
    static readonly int FootRadius = Shader.PropertyToID("_FootRadiusFraction");
    MaterialPropertyBlock properties;
    float started;

    // Calling on a prefab spawns an independent one-shot. Calling on a scene instance restarts it.
    public IceBlast Play(Vector3 position, Vector3 normal)
    {
        var rotation = Quaternion.FromToRotation(Vector3.up,
            normal.sqrMagnitude > .000001f ? normal.normalized : Vector3.up);
        if (!gameObject.scene.IsValid())
            return Instantiate(this, position, rotation);

        transform.SetPositionAndRotation(position, rotation);
        gameObject.SetActive(true);
        started = Time.time;
        return this;
    }

    void OnEnable()
    {
        properties ??= new MaterialPropertyBlock();
        started = Time.time;
    }

    void LateUpdate()
    {
        float age = Time.time - started;
        if (age >= 2f)
        {
            Destroy(gameObject);
            return;
        }

        properties.SetFloat(Age, age);
        properties.SetVector(Shape, new Vector4(radius, crystalHeight, showSecondaryEffects ? shardCount : 0, fanSpread));
        properties.SetFloat(FootRadius, footRadiusFraction);
        properties.SetColor(Tint, tint);
        // GPU animation moves vertices outside their baked bounds.
        float extent = radius * 1.35f + crystalHeight * 1.9f + .6f;
        var bounds = new Bounds(transform.position, Vector3.one * (2f * extent));
        var matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Draw(solidMesh, solidMaterial, bounds, matrix);
        if (showSecondaryEffects && age < 1.5f)
            Draw(frostMesh, frostMaterial, bounds, matrix);
    }

    void Draw(Mesh mesh, Material material, Bounds bounds, Matrix4x4 matrix)
    {
        var parameters = new RenderParams(material)
        {
            layer = gameObject.layer,
            worldBounds = bounds,
            matProps = properties,
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false,
            lightProbeUsage = LightProbeUsage.Off
        };
        Graphics.RenderMesh(parameters, mesh, 0, matrix);
    }
}
