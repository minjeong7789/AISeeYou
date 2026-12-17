using UnityEngine;

internal sealed class ExamAudio
{
    private const int SampleRate = 24000;
    private readonly AudioSource source;
    private readonly AudioClip footsteps;
    private readonly AudioClip magnifier;
    private readonly AudioClip correct;
    private readonly AudioClip falseAlarm;
    private readonly AudioClip start;
    private readonly AudioClip cleared;
    private readonly AudioClip finished;
    private bool alternateFoot;

    internal ExamAudio(GameObject owner)
    {
        source = owner.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0.7f;
        footsteps = MakeFootstep();
        magnifier = MakeChime("Magnifier", 0.085f, 420f, 660f);
        correct = MakeChime("Correct accusation", 0.13f, 587.33f, 783.99f, 987.77f);
        falseAlarm = MakeChime("False accusation", 0.17f, 349.23f, 246.94f);
        start = MakeChime("Exam start", 0.14f, 440f, 659.25f);
        cleared = MakeChime("Exam cleared", 0.18f, 523.25f, 659.25f, 783.99f);
        finished = MakeChime("Exam ended", 0.21f, 440f, 293.66f);
    }

    internal void PlayFootstep()
    {
        alternateFoot = !alternateFoot;
        source.PlayOneShot(footsteps, alternateFoot ? 0.48f : 0.37f);
    }

    internal void OpenMagnifier() => source.PlayOneShot(magnifier, 0.5f);
    internal void BeginExam() => source.PlayOneShot(start, 0.6f);
    internal void Accusation(bool wasCorrect) => source.PlayOneShot(wasCorrect ? correct : falseAlarm, 0.85f);
    internal void EndExam(bool passed) => source.PlayOneShot(passed ? cleared : finished, 0.8f);

    private static AudioClip MakeFootstep()
    {
        var samples = new float[Mathf.CeilToInt(0.17f * SampleRate)];
        var noise = new System.Random(107);
        float filtered = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / SampleRate;
            float raw = (float)(noise.NextDouble() * 2.0 - 1.0);
            filtered += (raw - filtered) * 0.19f;
            float heel = Mathf.Sin(2f * Mathf.PI * t * (115f - t * 210f));
            float envelope = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 35f);
            samples[i] = envelope * (0.44f * filtered + 0.22f * heel);
        }
        return MakeClip("Footstep", samples);
    }

    private static AudioClip MakeChime(string name, float noteLength, params float[] notes)
    {
        int noteSamples = Mathf.CeilToInt(noteLength * SampleRate);
        var samples = new float[noteSamples * notes.Length];
        for (int note = 0; note < notes.Length; note++)
        {
            for (int i = 0; i < noteSamples; i++)
            {
                float t = (float)i / SampleRate;
                float phase = 2f * Mathf.PI * t * notes[note];
                float attack = Mathf.Clamp01(t / 0.009f);
                float release = Mathf.Clamp01((noteLength - t) / 0.028f);
                float envelope = attack * release * Mathf.Exp(-t * 12f);
                samples[note * noteSamples + i] = envelope * (0.31f * Mathf.Sin(phase) + 0.08f * Mathf.Sin(phase * 2f));
            }
        }
        return MakeClip(name, samples);
    }

    private static AudioClip MakeClip(string name, float[] samples)
    {
        var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    internal void Dispose()
    {
        Object.Destroy(footsteps);
        Object.Destroy(magnifier);
        Object.Destroy(correct);
        Object.Destroy(falseAlarm);
        Object.Destroy(start);
        Object.Destroy(cleared);
        Object.Destroy(finished);
    }
}

