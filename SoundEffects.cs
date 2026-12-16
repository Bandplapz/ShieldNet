using System.Media;

namespace ShieldNet;

public static class SoundEffects
{
    public static bool Enabled { get; set; } = true;

    private static readonly Lazy<byte[]> ConnectWav = new(() => BuildChime((523.25, 0.085), (659.25, 0.135)), true);
    private static readonly Lazy<byte[]> DisconnectWav = new(() => BuildChime((493.88, 0.075), (392.00, 0.125)), true);
    private static readonly Lazy<byte[]> GiftWav = new(() => BuildChime((880.00, 0.055), (1318.51, 0.110)), true);
    private static readonly Lazy<byte[]> ReconnectWav = new(() => BuildChime((587.33, 0.065), (587.33, 0.095)), true);

    public static void PlayConnect() => PlayAsync(ConnectWav);
    public static void PlayDisconnect() => PlayAsync(DisconnectWav);
    public static void PlayGiftCatch() => PlayAsync(GiftWav);
    public static void PlayReconnect() => PlayAsync(ReconnectWav);

    private static void PlayAsync(Lazy<byte[]> wavData)
    {
        if (!Enabled) return;
        _ = Task.Run(() =>
        {
            try
            {
                using var ms = new MemoryStream(wavData.Value, writable: false);
                using var player = new SoundPlayer(ms);
                player.PlaySync();
            }
            catch { }
        });
    }

    private static byte[] BuildChime(params (double Freq, double DurSec)[] notes)
    {
        const int sampleRate = 22050;
        var samples = new List<short>();

        foreach (var (freq, dur) in notes)
        {
            int count = (int)(sampleRate * dur);
            for (int i = 0; i < count; i++)
            {
                double t = i / (double)sampleRate;
                double env = Math.Min(1.0, i / (sampleRate * 0.012)) * Math.Pow(1.0 - (i / (double)count), 1.6);
                double wave = Math.Sin(2.0 * Math.PI * freq * t) * 0.75 + Math.Sin(4.0 * Math.PI * freq * t) * 0.18;
                short val = (short)(wave * env * 5200);
                samples.Add(val);
            }
        }

        int dataBytes = samples.Count * 2;
        using var ms = new MemoryStream(44 + dataBytes);
        using var bw = new BinaryWriter(ms);
        bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        bw.Write(36 + dataBytes);
        bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
        bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
        bw.Write(16);
        bw.Write((short)1); // PCM
        bw.Write((short)1); // Mono
        bw.Write(sampleRate);
        bw.Write(sampleRate * 2);
        bw.Write((short)2);
        bw.Write((short)16);
        bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        bw.Write(dataBytes);
        foreach (short s in samples) bw.Write(s);
        return ms.ToArray();
    }
}
