using UnityEngine;

[DisallowMultipleComponent]
public sealed class IceBlastPreviewLoop : MonoBehaviour
{
    [SerializeField] IceBlast prefab;
    [SerializeField, Min(2.1f)] float repeatInterval = 3f;
    Pose[] impacts;
    float nextBlast;

    void Awake()
    {
        // The scene examples play the first burst and destroy themselves.
        var examples = GetComponentsInChildren<IceBlast>();
        impacts = new Pose[examples.Length];
        for (int i = 0; i < examples.Length; i++)
        {
            var example = examples[i].transform;
            impacts[i] = new Pose(example.position, example.rotation);
        }
    }

    void OnEnable() => nextBlast = Time.time + repeatInterval;

    void Update()
    {
        if (Time.time < nextBlast) return;
        foreach (var impact in impacts)
            prefab.Play(impact.position, impact.up);
        nextBlast = Time.time + repeatInterval;
    }
}
