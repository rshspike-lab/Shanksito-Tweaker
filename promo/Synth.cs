namespace ShanksitoPromo;

public enum Cue { Impact, Whoosh, Riser, Click, Ding, Glitch, Type, Down, Slam }

/// <summary>A sound effect placed on the timeline, in seconds.</summary>
public sealed record SoundCue(double Time, Cue Kind, double Gain = 1, double Length = 0.6);

/// <summary>What plays during one bar. Filter closes the melodic parts (0 muffled, 1 open).</summary>
public sealed record Part(bool Kick = false, bool Clap = false, bool Hats = false, bool OpenHats = false, bool Bass = false,
    bool Pad = false, bool Arp = false, bool Roll = false, double Filter = 1, double Level = 1);

/// <summary>
/// Small offline synthesizer: an original 128 BPM track in A minor (Am, F, C, G) with the effects of the edit.
/// Everything is computed, nothing is sampled, so the music is ours to publish.
/// </summary>
public sealed class Synth
{
    public const int Rate = 48000;
    public const double Bpm = 128;
    public static double Beat => 60.0 / Bpm;
    public static double Bar => Beat * 4;

    private static readonly int[] Roots = [45, 41, 48, 43];
    private static readonly int[][] Chords = [[57, 60, 64], [57, 60, 65], [55, 60, 64], [55, 59, 62]];

    private readonly int _n;
    private readonly double[] _drumL, _drumR, _musL, _musR, _fxL, _fxR;
    private readonly List<double> _kicks = [];
    private readonly Random _rng = new(1977);

    private Synth(double seconds)
    {
        _n = (int)(seconds * Rate);
        _drumL = new double[_n];
        _drumR = new double[_n];
        _musL = new double[_n];
        _musR = new double[_n];
        _fxL = new double[_n];
        _fxR = new double[_n];
    }

    private double Noise() => _rng.NextDouble() * 2 - 1;

    private static double Midi(double note) => 440 * Math.Pow(2, (note - 69) / 12);

    /// <summary>State-variable filter (Cytomic trapezoidal form): stable while the cutoff moves.</summary>
    private struct Svf
    {
        private double _ic1, _ic2;

        public (double Low, double Band, double High) Run(double x, double cutoff, double q)
        {
            var g = Math.Tan(Math.PI * Math.Clamp(cutoff, 20, Rate * 0.45) / Rate);
            var k = 1 / q;
            var a1 = 1 / (1 + g * (g + k));
            var a2 = g * a1;
            var a3 = g * a2;
            var v3 = x - _ic2;
            var v1 = a1 * _ic1 + a2 * v3;
            var v2 = _ic2 + a2 * _ic1 + a3 * v3;
            _ic1 = 2 * v1 - _ic1;
            _ic2 = 2 * v2 - _ic2;
            return (v2, v1, x - k * v1 - v2);
        }
    }

    private static void Put(double[] l, double[] r, int i, double left, double right)
    {
        if ((uint)i >= (uint)l.Length) return;
        l[i] += left;
        r[i] += right;
    }

    // ---------- drums ----------

    private void Kick(double at, double gain)
    {
        _kicks.Add(at);
        var start = (int)(at * Rate);
        double phase = 0;
        for (var i = 0; i < (int)(0.5 * Rate); i++)
        {
            var t = (double)i / Rate;
            phase += 2 * Math.PI * (44 + 120 * Math.Exp(-t * 30)) / Rate;
            var body = Math.Sin(phase) * Math.Exp(-t * 6.2);
            var click = t < 0.004 ? Noise() * 0.35 * (1 - t / 0.004) : 0;
            var s = Math.Tanh((body + click) * 1.6) * 0.82 * gain;
            Put(_drumL, _drumR, start + i, s, s);
        }
    }

    private void Clap(double at, double gain)
    {
        var start = (int)(at * Rate);
        var filter = new Svf();
        for (var i = 0; i < (int)(0.32 * Rate); i++)
        {
            var t = (double)i / Rate;
            double env = 0;
            foreach (var offset in new[] { 0.0, 0.011, 0.022 })
                if (t >= offset) env = Math.Max(env, Math.Exp(-(t - offset) * (offset < 0.02 ? 140 : 11)));
            var (_, band, _) = filter.Run(Noise(), 1400, 0.9);
            var tone = Math.Sin(2 * Math.PI * 190 * t) * Math.Exp(-t * 30) * 0.25;
            var s = (band * 1.7 + tone) * env * 0.42 * gain;
            Put(_drumL, _drumR, start + i, s * 0.92, s);
        }
    }

    private void Hat(double at, double gain, bool open)
    {
        var start = (int)(at * Rate);
        var filter = new Svf();
        var decay = open ? 13 : 75;
        for (var i = 0; i < (int)((open ? 0.3 : 0.07) * Rate); i++)
        {
            var t = (double)i / Rate;
            var (_, _, high) = filter.Run(Noise(), 8200, 0.8);
            var s = high * Math.Exp(-t * decay) * 0.16 * gain;
            Put(_drumL, _drumR, start + i, s * 0.85, s);
        }
    }

    // ---------- music ----------

    private static double Saw(double phase) => 2 * (phase - Math.Floor(phase + 0.5));

    private void Bass(int note, double at, double length, double open)
    {
        var start = (int)(at * Rate);
        var filter = new Svf();
        var f = Midi(note);
        double p1 = 0, p2 = 0, sub = 0;
        var count = (int)(length * Rate);
        for (var i = 0; i < count; i++)
        {
            var t = (double)i / Rate;
            p1 += f / Rate;
            p2 += f * 1.006 / Rate;
            sub += 2 * Math.PI * f / 2 / Rate;
            var env = Math.Min(1, t / 0.004) * Math.Min(1, (length - t) / 0.02);
            var cutoff = 160 + (500 + 1500 * open) * Math.Exp(-t * 9);
            var (low, _, _) = filter.Run((Saw(p1) + Saw(p2)) * 0.5, cutoff, 1.3);
            var s = (low * 0.55 + Math.Sin(sub) * 0.5) * env * 0.5;
            Put(_musL, _musR, start + i, s, s);
        }
    }

    private void Pad(int[] chord, double at, double length, double open, double level)
    {
        var start = (int)(at * Rate);
        var filterL = new Svf();
        var filterR = new Svf();
        var phases = new double[chord.Length * 3];
        var count = (int)((length + 0.35) * Rate);
        for (var i = 0; i < count; i++)
        {
            var t = (double)i / Rate;
            double l = 0, r = 0;
            for (var n = 0; n < chord.Length; n++)
            {
                for (var d = 0; d < 3; d++)
                {
                    var detune = (d - 1) * 0.11;
                    ref var phase = ref phases[n * 3 + d];
                    phase += Midi(chord[n] + detune) / Rate;
                    var s = Saw(phase);
                    if (d == 0) l += s;
                    else if (d == 2) r += s;
                    else
                    {
                        l += s * 0.6;
                        r += s * 0.6;
                    }
                }
            }
            var attack = Math.Min(1, t / 0.28);
            var release = t > length ? Math.Max(0, 1 - (t - length) / 0.35) : 1;
            var cutoff = 500 + 2600 * open + 300 * Math.Sin(2 * Math.PI * 0.25 * (at + t));
            var env = attack * release * 0.075 * level;
            Put(_musL, _musR, start + i, filterL.Run(l, cutoff, 0.9).Low * env, filterR.Run(r, cutoff, 0.9).Low * env);
        }
    }

    private void Arp(int[] chord, double at, double open, double[] outL, double[] outR)
    {
        var step = Beat / 4;
        var pattern = new[] { 0, 1, 2, 1, 0, 2, 1, 2 };
        for (var k = 0; k < 16; k++)
        {
            var note = chord[pattern[k % pattern.Length]] + 12 + (k % 8 == 7 ? 12 : 0);
            var start = (int)((at + k * step) * Rate);
            var filter = new Svf();
            var f = Midi(note);
            double phase = 0;
            for (var i = 0; i < (int)(0.2 * Rate); i++)
            {
                var t = (double)i / Rate;
                phase += f / Rate;
                var square = phase - Math.Floor(phase) < 0.5 ? 1.0 : -1.0;
                var raw = square * 0.6 + Saw(phase) * 0.4;
                var (low, _, _) = filter.Run(raw, 700 + 3200 * open * Math.Exp(-t * 10), 1.1);
                var s = low * Math.Exp(-t * 17) * 0.09;
                var pan = k % 2 == 0 ? 0.8 : 1.0;
                Put(outL, outR, start + i, s * pan, s * (1.8 - pan));
            }
        }
    }

    // ---------- effects ----------

    private void Effect(SoundCue cue)
    {
        var start = (int)(cue.Time * Rate);
        var filter = new Svf();
        var g = cue.Gain;
        switch (cue.Kind)
        {
            case Cue.Impact:
            case Cue.Slam:
            {
                double phase = 0;
                var big = cue.Kind == Cue.Impact;
                var length = big ? 1.8 : 0.6;
                for (var i = 0; i < (int)(length * Rate); i++)
                {
                    var t = (double)i / Rate;
                    phase += 2 * Math.PI * (32 + (big ? 70 : 110) * Math.Exp(-t * (big ? 9 : 20))) / Rate;
                    var boom = Math.Sin(phase) * Math.Exp(-t * (big ? 2.2 : 7));
                    var (low, _, _) = filter.Run(Noise(), big ? 2600 * Math.Exp(-t * 3) + 200 : 5000, 0.7);
                    var crash = low * Math.Exp(-t * (big ? 4 : 18)) * (big ? 0.5 : 0.35);
                    var s = Math.Tanh((boom * 0.9 + crash) * 1.3) * 0.7 * g;
                    Put(_fxL, _fxR, start + i, s, s);
                }
                break;
            }
            case Cue.Riser:
            {
                double phase = 0;
                var length = cue.Length;
                for (var i = 0; i < (int)(length * Rate); i++)
                {
                    var t = (double)i / Rate;
                    var x = t / length;
                    var (_, band, _) = filter.Run(Noise(), 300 * Math.Pow(30, x), 1.4);
                    phase += 2 * Math.PI * (180 + 1400 * x * x) / Rate;
                    var s = (band * 0.9 + Math.Sin(phase) * 0.12) * x * x * 0.45 * g;
                    Put(_fxL, _fxR, start + i, s * (1 - 0.3 * Math.Sin(t * 7)), s * (1 + 0.3 * Math.Sin(t * 7)));
                }
                break;
            }
            case Cue.Whoosh:
            {
                var length = cue.Length;
                for (var i = 0; i < (int)(length * Rate); i++)
                {
                    var t = (double)i / Rate;
                    var x = t / length;
                    var (_, band, _) = filter.Run(Noise(), 350 + 4200 * Math.Sin(Math.PI * x), 1.6);
                    var s = band * Math.Sin(Math.PI * x) * 0.5 * g;
                    Put(_fxL, _fxR, start + i, s * (1 - x), s * x);
                }
                break;
            }
            case Cue.Down:
            {
                double phase = 0;
                var length = cue.Length;
                for (var i = 0; i < (int)(length * Rate); i++)
                {
                    var t = (double)i / Rate;
                    var x = t / length;
                    phase += 2 * Math.PI * (900 * Math.Pow(0.09, x)) / Rate;
                    var s = Math.Sin(phase) * (1 - x) * 0.2 * g;
                    Put(_fxL, _fxR, start + i, s, s);
                }
                break;
            }
            case Cue.Click:
            {
                for (var i = 0; i < (int)(0.05 * Rate); i++)
                {
                    var t = (double)i / Rate;
                    var s = (Math.Sin(2 * Math.PI * 2300 * t) * 0.6 + Noise() * 0.2) * Math.Exp(-t * 110) * 0.32 * g;
                    Put(_fxL, _fxR, start + i, s, s);
                }
                break;
            }
            case Cue.Ding:
            {
                for (var i = 0; i < (int)(0.7 * Rate); i++)
                {
                    var t = (double)i / Rate;
                    var s = (Math.Sin(2 * Math.PI * 1318.5 * t) + 0.5 * Math.Sin(2 * Math.PI * 1975.5 * t)) * Math.Exp(-t * 6) * 0.14 * g;
                    Put(_fxL, _fxR, start + i, s, s);
                }
                break;
            }
            case Cue.Type:
            {
                for (var i = 0; i < (int)(0.02 * Rate); i++)
                {
                    var t = (double)i / Rate;
                    var (_, _, high) = filter.Run(Noise(), 3000, 0.7);
                    var s = high * Math.Exp(-t * 300) * 0.25 * g;
                    Put(_fxL, _fxR, start + i, s * 0.9, s);
                }
                break;
            }
            case Cue.Glitch:
            {
                var length = cue.Length;
                for (var i = 0; i < (int)(length * Rate); i++)
                {
                    var t = (double)i / Rate;
                    var gate = Math.Sin(2 * Math.PI * 28 * t) > 0 ? 1 : 0.15;
                    var crushed = Math.Round(Noise() * 4) / 4;
                    var s = crushed * gate * 0.16 * g * (1 - t / length);
                    Put(_fxL, _fxR, start + i, s, -s);
                }
                break;
            }
        }
    }

    // ---------- song ----------

    public static void Render(string path, double seconds, IReadOnlyList<Part> bars, IEnumerable<SoundCue> cues)
    {
        var song = new Synth(seconds);
        var arpL = new double[song._n];
        var arpR = new double[song._n];
        for (var b = 0; b < bars.Count; b++)
        {
            var part = bars[b];
            var at = b * Bar;
            var chord = b % 4;
            for (var beat = 0; beat < 4; beat++)
            {
                var t = at + beat * Beat;
                if (part.Kick) song.Kick(t, part.Level);
                if (part.Clap && beat % 2 == 1) song.Clap(t, part.Level);
                if (part.Hats)
                {
                    for (var s = 0; s < 4; s++) song.Hat(t + s * Beat / 4, (s == 2 ? 1 : 0.55) * part.Level, false);
                    if (part.OpenHats) song.Hat(t + Beat / 2, 0.7 * part.Level, true);
                }
            }
            if (part.Roll)
            {
                // Snare roll speeding up into the next bar.
                for (var k = 0; k < 16; k++)
                {
                    var t = k < 8 ? at + k * Beat / 2 : at + 2 * Beat + (k - 8) * Beat / 4;
                    song.Clap(t, (0.25 + 0.75 * k / 15) * part.Level);
                }
            }
            if (part.Bass)
            {
                for (var e = 0; e < 8; e++)
                {
                    if (e % 2 == 0) continue;
                    var note = Roots[chord] + (e == 7 ? 12 : 0);
                    song.Bass(note, at + e * Beat / 2, Beat / 2 * 0.92, part.Filter);
                }
            }
            if (part.Pad) song.Pad(Chords[chord], at, Bar, part.Filter, part.Level);
            if (part.Arp) song.Arp(Chords[chord], at, part.Filter, arpL, arpR);
        }

        // Ping-pong echo on the arp, a dotted eighth apart.
        var delay = (int)(Beat * 0.75 * Rate);
        for (var i = delay; i < song._n; i++)
        {
            arpL[i] += arpR[i - delay] * 0.38;
            arpR[i] += arpL[i - delay] * 0.38;
        }

        foreach (var cue in cues) song.Effect(cue);

        // Sidechain: the music ducks under every kick, the pump of the genre.
        var duck = new double[song._n];
        Array.Fill(duck, 1.0);
        foreach (var kick in song._kicks)
        {
            var start = (int)(kick * Rate);
            for (var i = 0; i < (int)(Beat * Rate); i++)
            {
                if (start + i >= song._n) break;
                var t = (double)i / Rate;
                duck[start + i] = Math.Min(duck[start + i], 1 - 0.65 * Math.Exp(-t * 9));
            }
        }

        var left = new double[song._n];
        var right = new double[song._n];
        double peak = 0;
        for (var i = 0; i < song._n; i++)
        {
            var l = song._drumL[i] + (song._musL[i] + arpL[i]) * duck[i] + song._fxL[i];
            var r = song._drumR[i] + (song._musR[i] + arpR[i]) * duck[i] + song._fxR[i];
            left[i] = Math.Tanh(l * 1.1);
            right[i] = Math.Tanh(r * 1.1);
            peak = Math.Max(peak, Math.Max(Math.Abs(left[i]), Math.Abs(right[i])));
        }

        var gain = peak > 0 ? 0.89 / peak : 1;
        var fadeOut = (int)(0.8 * Rate);
        using var writer = new BinaryWriter(File.Create(path));
        var bytes = song._n * 4;
        writer.Write("RIFF"u8);
        writer.Write(36 + bytes);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)2);
        writer.Write(Rate);
        writer.Write(Rate * 4);
        writer.Write((short)4);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(bytes);
        for (var i = 0; i < song._n; i++)
        {
            var fade = Math.Min(1, Math.Min(i / 240.0, (song._n - i) / (double)fadeOut));
            writer.Write((short)Math.Clamp(left[i] * gain * fade * 32767, -32767, 32767));
            writer.Write((short)Math.Clamp(right[i] * gain * fade * 32767, -32767, 32767));
        }
    }
}
