using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class Heartbeat : MonoBehaviour
{
    [SerializeField] float calmInterval = 0.9f;
    [SerializeField] float slowInterval = 0.7f;
    [SerializeField] float fastInterval = 0.32f;
    [SerializeField] float minVolume = 0.4f;
    [SerializeField] float maxVolume = 1f;
    [SerializeField] float pulseFade = 3f;

    AudioSource source;
    AudioClip beat;
    float nextBeat;

    public float Threat { get; private set; }
    public float Pulse { get; private set; }
    public float LastBeat { get; private set; } = -10f;
    public float Interval { get; private set; }
    public int Bpm => Mathf.RoundToInt(60f / Interval);

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        beat = ProceduralAudio.Heartbeat();
        Interval = calmInterval;
    }

    void Update()
    {
        Threat = Stalker.Threat;
        Pulse = Mathf.MoveTowards(Pulse, 0f, pulseFade * Time.deltaTime);
        Interval = Threat > 0f ? Mathf.Lerp(slowInterval, fastInterval, Threat) : calmInterval;

        if (Time.time < nextBeat && !(Threat > 0f && nextBeat - Time.time > Interval)) return;

        LastBeat = Time.time;
        nextBeat = Time.time + Interval;

        if (Threat <= 0f) return;

        source.PlayOneShot(beat, Mathf.Lerp(minVolume, maxVolume, Threat));
        Pulse = Mathf.Lerp(0.35f, 1f, Threat);
    }
}
