using UnityEngine;

public class AudioPro : MonoBehaviour
{
    public enum Sfx { Pickup, Place, Flour, Dip, Bucket, Cash, Win, Notify, Arrive }

    public static AudioPro Instance { get; private set; }

    AudioSource sfxSource;
    AudioSource sizzleSource;

    AudioClip pickup, place, flour, dip, bucket, cash, win, notify, arrive, sizzle;

    void Awake()
    {
        Instance = this;
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        sizzleSource = gameObject.AddComponent<AudioSource>();
        sizzleSource.playOnAwake = false;
        sizzleSource.loop = true;
        sizzleSource.volume = 0.35f;
        sizzleSource.spatialBlend = 0f;

        pickup = MakeTone("pickup", 0.09f, 740f, 0.18f, true);
        place = MakeTone("place", 0.12f, 320f, 0.20f, false);
        flour = MakeNoise("flour", 0.35f, 0.18f);
        dip = MakeTone("dip", 0.28f, 220f, 0.20f, true);
        bucket = MakeTone("bucket", 0.18f, 500f, 0.22f, false);
        cash = MakeJingle("cash", new[] { 880f, 1320f, 1760f }, 0.09f, 0.18f);
        win = MakeJingle("win", new[] { 523f, 659f, 784f, 1046f, 1318f }, 0.16f, 0.25f);
        notify = MakeTone("notify", 0.12f, 980f, 0.14f, true);
        arrive = MakeTone("arrive", 0.30f, 440f, 0.16f, true);
        sizzle = MakeNoise("sizzle", 2f, 0.12f);
    }

    public static void Play(Sfx sfx)
    {
        if (Instance == null) return;
        AudioClip clip = sfx switch
        {
            Sfx.Pickup => Instance.pickup,
            Sfx.Place => Instance.place,
            Sfx.Flour => Instance.flour,
            Sfx.Dip => Instance.dip,
            Sfx.Bucket => Instance.bucket,
            Sfx.Cash => Instance.cash,
            Sfx.Win => Instance.win,
            Sfx.Notify => Instance.notify,
            Sfx.Arrive => Instance.arrive,
            _ => Instance.pickup
        };
        if (clip != null) Instance.sfxSource.PlayOneShot(clip);
    }

    public static void StartSizzle()
    {
        if (Instance == null) return;
        Instance.sizzleSource.clip = Instance.sizzle;
        Instance.sizzleSource.Play();
    }

    public static void StopSizzle()
    {
        if (Instance == null) return;
        Instance.sizzleSource.Stop();
    }

    AudioClip MakeTone(string name, float length, float freq, float volume, bool rise)
    {
        int rate = 44100;
        int count = Mathf.CeilToInt(length * rate);
        float[] data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float f = rise ? Mathf.Lerp(freq, freq * 1.5f, i / (float)count) : freq;
            float env = Mathf.Sin(Mathf.PI * i / count);
            data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env * volume;
        }
        AudioClip clip = AudioClip.Create(name, count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip MakeJingle(string name, float[] notes, float noteLength, float volume)
    {
        int rate = 44100;
        int per = Mathf.CeilToInt(noteLength * rate);
        int count = per * notes.Length;
        float[] data = new float[count];
        for (int n = 0; n < notes.Length; n++)
        {
            for (int i = 0; i < per; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Sin(Mathf.PI * i / per);
                data[n * per + i] = Mathf.Sin(2f * Mathf.PI * notes[n] * t) * env * volume;
            }
        }
        AudioClip clip = AudioClip.Create(name, count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip MakeNoise(string name, float length, float volume)
    {
        int rate = 44100;
        int count = Mathf.CeilToInt(length * rate);
        float[] data = new float[count];
        System.Random rng = new System.Random(12345);
        float smooth = 0f;
        for (int i = 0; i < count; i++)
        {
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            smooth = Mathf.Lerp(smooth, white, 0.15f);
            float env = Mathf.Clamp01(1f - i / (float)count * 0.5f);
            data[i] = smooth * env * volume;
        }
        AudioClip clip = AudioClip.Create(name, count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
