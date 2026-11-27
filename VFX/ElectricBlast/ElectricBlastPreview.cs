using UnityEngine;

public sealed class ElectricBlastPreview : MonoBehaviour
{
    [SerializeField] ElectricBlast prefab;
    [SerializeField] Transform[] targets;
    [SerializeField, Range(.1f,1f)] float playbackSpeed = 1;
    float next;

    void Update()
    {
        if(Time.time<next) return;
        foreach(var target in targets)
            prefab.Play(target.position,target.up).PlaybackRate=playbackSpeed;
        next=Time.time+.45f/playbackSpeed+.8f;
    }
}
