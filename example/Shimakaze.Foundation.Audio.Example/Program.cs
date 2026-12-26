using System;
using System.Threading;

using Shimakaze.Foundation.Audio;
using Shimakaze.Foundation.Audio.Mixing;

var preferredBackend = (args is { Length: > 0 } ? args[0].Trim().ToLowerInvariant() : null) switch
{
    "wasapi" => AudioBackendKind.Wasapi,
    "coreaudio" => AudioBackendKind.CoreAudio,
    "pulse" or "pulseaudio" => AudioBackendKind.PulseAudio,
    "alsa" => AudioBackendKind.Alsa,
    _ => AudioBackendKind.Auto,
};

using var engine = AudioEngine.Create(preferredBackend);
engine.DeviceChanged += (_, e) => Console.WriteLine($"\n[设备通知] {e.Kind}: {e.DeviceId}");

Console.WriteLine($"Shimakaze.Foundation.Audio · Backend: {engine.BackendKind}");
Console.WriteLine("可用音频输出设备：");

var devices = engine.EnumerateOutputDevices();
for (int i = 0; i < devices.Count; i++)
{
    var dev = devices[i];
    string defaultTag = dev.IsDefault ? " [默认]" : string.Empty;
    Console.WriteLine($"  [{i}] {dev.Name}{defaultTag} ({dev.DefaultFormat.SampleRate} Hz, {dev.DefaultFormat.Channels} ch, {dev.DefaultFormat.EffectiveChannelMask})");
}

var outputFormat = AudioFormat.Stereo48kFloat;
AudioMixer mixer = new(outputFormat) { MasterVolume = 0.35f };

// 挂载主输出 DSP 效果器（默认关闭，按键实时开关）
BiquadFilterEffect lowPassFilter = new()
{
    Mode = BiquadFilterMode.LowPass,
    CutoffHz = 520f,
    Q = 1.2f,
    IsEnabled = false,
};
DelayEffect delayEffect = new()
{
    DelayMs = 260f,
    Feedback = 0.42f,
    WetMix = 0.38f,
    IsEnabled = false,
};
mixer.AddMasterEffect(lowPassFilter);
mixer.AddMasterEffect(delayEffect);

using var stream = engine.OpenOutput(
    new()
    {
        Format = outputFormat,
        BufferDurationMs = 20,
    },
    mixer.Render);

// 左声道使用 44.1 kHz 源（由 AudioMixer 自动重采样至 48 kHz）
SineWaveSource leftTone = new(44_100, 440.0);
SineWaveSource rightTone = new(outputFormat.SampleRate, 554.37);
SineWaveSource panTone = new(outputFormat.SampleRate, 329.63);
AudioRingBufferSource pushChimeSource = new(AudioFormat.Mono48kFloat, capacityFrames: 48_000);

var leftTrack = mixer.AddSource(leftTone, AudioChannelRoute.SoloOutputChannel(1, outputFormat.Channels, 0));
var rightTrack = mixer.AddSource(rightTone, AudioChannelRoute.SoloOutputChannel(1, outputFormat.Channels, 1));
var panTrack = mixer.AddSource(panTone);
_ = mixer.AddSource(pushChimeSource);

leftTrack.IsMuted = true;
rightTrack.IsMuted = true;
panTrack.IsMuted = false;

stream.Play();

Console.WriteLine();
Console.WriteLine("交互控制（按对应键切换）：");
Console.WriteLine("  [1] 仅左声道 440 Hz（44.1kHz 自动重采样 -> Left）");
Console.WriteLine("  [2] 仅右声道 554 Hz（Solo -> Right）");
Console.WriteLine("  [3] 立体声声像左右自动摆动 330 Hz（Pan Sweep）");
Console.WriteLine("  [4]/[5] 独立静音/恢复 左/右主声道   [P] 推入环形缓冲提示音（Push）");
Console.WriteLine("  [F] 开关低通滤波（LowPass）         [E] 开关回声效果（Delay）");
Console.WriteLine("  [+]/[-] 调节主音量   [Space] 暂停/恢复   [Q]/[Esc] 退出");
Console.WriteLine();

bool panSweepEnabled = true;
double panPhase = 0;

string FormatMeter(float peak)
{
    int filled = Math.Clamp((int)MathF.Round(peak * 10f), 0, 10);
    return $"[{new string('#', filled)}{new string('-', 10 - filled)}]";
}

void PrintStatus()
{
    string leftMeter = FormatMeter(mixer.GetMasterChannelPeak(0));
    string rightMeter = FormatMeter(mixer.GetMasterChannelPeak(1));
    string filterTag = lowPassFilter.IsEnabled ? "开" : "关";
    string delayTag = delayEffect.IsEnabled ? "开" : "关";
    string playState = stream.IsRunning ? "播放" : "暂停";
    Console.Write($"\r{playState} | L:{leftMeter} R:{rightMeter} | 音量:{mixer.MasterVolume:P0} | 滤波:{filterTag} | 回声:{delayTag}   ");
}

void PushChime(AudioRingBufferSource target)
{
    const int sampleRate = 48_000;
    const int frames = sampleRate / 4; // 250ms 提示音
    float[] samples = new float[frames];
    for (int i = 0; i < frames; i++)
    {
        double t = (double)i / sampleRate;
        double envelope = Math.Exp(-t * 14.0);
        double wave = Math.Sin(2.0 * Math.PI * 880.0 * t) + (0.5 * Math.Sin(2.0 * Math.PI * 1318.5 * t));
        samples[i] = (float)(wave * envelope * 0.6);
    }

    target.Write(samples);
}

while (true)
{
    if (panSweepEnabled && !panTrack.IsMuted)
    {
        panPhase += 0.06;
        panTrack.Pan = MathF.Sin((float)panPhase);
    }

    PrintStatus();

    if (!Console.KeyAvailable)
    {
        Thread.Sleep(30);
        continue;
    }

    var key = Console.ReadKey(intercept: true);
    if (key.Key is ConsoleKey.Q or ConsoleKey.Escape)
        break;

    switch (key.Key)
    {
        case ConsoleKey.D1:
            leftTrack.IsMuted = false;
            rightTrack.IsMuted = true;
            panTrack.IsMuted = true;
            panSweepEnabled = false;
            break;
        case ConsoleKey.D2:
            leftTrack.IsMuted = true;
            rightTrack.IsMuted = false;
            panTrack.IsMuted = true;
            panSweepEnabled = false;
            break;
        case ConsoleKey.D3:
            leftTrack.IsMuted = true;
            rightTrack.IsMuted = true;
            panTrack.IsMuted = false;
            panSweepEnabled = true;
            break;
        case ConsoleKey.D4:
            mixer.SetMasterChannelGain(0, mixer.GetMasterChannelGain(0) > 0 ? 0f : 1f);
            break;
        case ConsoleKey.D5:
            mixer.SetMasterChannelGain(1, mixer.GetMasterChannelGain(1) > 0 ? 0f : 1f);
            break;
        case ConsoleKey.P:
            PushChime(pushChimeSource);
            break;
        case ConsoleKey.F:
            lowPassFilter.IsEnabled = !lowPassFilter.IsEnabled;
            break;
        case ConsoleKey.E:
            delayEffect.IsEnabled = !delayEffect.IsEnabled;
            break;
        case ConsoleKey.OemPlus or ConsoleKey.Add:
            mixer.MasterVolume = Math.Min(1.0f, mixer.MasterVolume + 0.05f);
            break;
        case ConsoleKey.OemMinus or ConsoleKey.Subtract:
            mixer.MasterVolume = Math.Max(0.0f, mixer.MasterVolume - 0.05f);
            break;
        case ConsoleKey.Spacebar:
            if (stream.IsRunning)
                stream.Pause();
            else
                stream.Play();
            break;
    }
}

Console.WriteLine();
Console.WriteLine("正在关闭音频流...");
stream.Pause();

file sealed class SineWaveSource(int sampleRate, double frequencyHz) : IAudioSource
{
    private double _phase;

    public AudioFormat Format { get; } = new(sampleRate, 1, AudioSampleFormat.IeeeFloat32, AudioChannelMask.Mono);

    public int Read(Span<float> buffer)
    {
        double phaseStep = 2.0 * Math.PI * frequencyHz / sampleRate;
        for (int i = 0; i < buffer.Length; i++)
        {
            buffer[i] = MathF.Sin((float)_phase);
            _phase += phaseStep;
            if (_phase >= 2.0 * Math.PI)
                _phase -= 2.0 * Math.PI;
        }

        return buffer.Length;
    }
}