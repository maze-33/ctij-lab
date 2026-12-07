using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class Heartbeat : MonoBehaviour
{
    [SerializeField] float slowInterval = 1.1f;
    [SerializeField] float fastInterval = 0.32f;
    [SerializeField] float minVolume = 0.4f;
    [SerializeField] float maxVolume = 1f;
    [SerializeField] float pulseFade = 3f;

    AudioSource source;
    AudioClip beat;
    float nextBeat;

    public float Threat { get; private set; }
    public float Pulse { get; private set; }

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        beat = ProceduralAudio.Heartbeat();
    }

    void Update()
    {
        Threat = Stalker.Threat;
        Pulse = Mathf.MoveTowards(Pulse, 0f, pulseFade * Time.deltaTime);

        if (Threat <= 0f)
        {
            nextBeat = 0f;
            return;
        }

        if (Time.time < nextBeat) return;

        source.PlayOneShot(beat, Mathf.Lerp(minVolume, maxVolume, Threat));
        Pulse = Mathf.Lerp(0.35f, 1f, Threat);
        nextBeat = Time.time + Mathf.Lerp(slowInterval, fastInterval, Threat);
    }
}
