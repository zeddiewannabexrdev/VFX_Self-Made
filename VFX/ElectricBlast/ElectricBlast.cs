using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class ElectricBlast : MonoBehaviour
{
    [SerializeField, Min(.1f)] float sourceHeight = 4f;
    [SerializeField, Min(0)] float sourceSpread = 1.25f;
    [SerializeField, Min(.005f), Tooltip("Width of the bright central channel in metres.")] float mainThickness = .045f;
    [SerializeField, Range(0,3)] int secondaryBolts = 2;
    [SerializeField, Min(.05f)] float surfaceArcRadius = .9f;
    [SerializeField, ColorUsage(false)] Color electricColor = new Color(.33f,.42f,1f);
    [SerializeField, HideInInspector] Mesh channels;
    [SerializeField, HideInInspector] Material plasma;

    static readonly int Age = Shader.PropertyToID("_StrikeAge");
    static readonly int Shape = Shader.PropertyToID("_StrikeShape");
    static readonly int Contact = Shader.PropertyToID("_Contact");
    static readonly int Tint = Shader.PropertyToID("_ElectricColor");
    MaterialPropertyBlock properties;
    double started;
    float yaw;
    internal float PlaybackRate { get; set; } = 1;

    public ElectricBlast Play(Vector3 position, Vector3 normal)
    {
        var rotation = Quaternion.FromToRotation(Vector3.up,
            normal.sqrMagnitude > .000001f ? normal.normalized : Vector3.up);
        if (!gameObject.scene.IsValid())
            return Instantiate(this, position, rotation);

        transform.SetPositionAndRotation(position, rotation);
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        else Restart();
        return this;
    }

    void OnEnable()
    {
        properties ??= new MaterialPropertyBlock();
        Restart();
    }

    void Restart()
    {
        PlaybackRate = 1;
        started = Time.timeAsDouble;
        // Rotate the baked 3D pattern once per strike, without consuming gameplay RNG.
        yaw = Mathf.Repeat(GetInstanceID()*137.508f + (float)(started % 360)*31f,360);
    }

    void LateUpdate()
    {
        float t = (float)(Time.timeAsDouble-started)*PlaybackRate;
        if (t >= .45f)
        {
            Destroy(gameObject);
            return;
        }

        var spin = Quaternion.AngleAxis(yaw,Vector3.up);
        properties.SetFloat(Age,t);
        properties.SetVector(Shape,new Vector4(sourceSpread,sourceHeight,mainThickness,secondaryBolts));
        properties.SetFloat(Contact,surfaceArcRadius);
        properties.SetColor(Tint,electricColor);
        var origin = transform.position;
        float extent = Mathf.Max(sourceHeight+sourceSpread*1.6f,surfaceArcRadius)+mainThickness*5+.2f;
        var parameters = new RenderParams(plasma) {
            worldBounds = new Bounds(origin,Vector3.one*(2*extent)),
            layer = gameObject.layer, matProps = properties,
            shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false,
            lightProbeUsage = LightProbeUsage.Off
        };
        if (t < .31f)
            Graphics.RenderMesh(parameters,channels,0,Matrix4x4.TRS(origin,spin,Vector3.one));
        if (t >= .06f)
            Graphics.RenderMesh(parameters,channels,1,Matrix4x4.TRS(origin,transform.rotation*spin,Vector3.one));
    }
}
