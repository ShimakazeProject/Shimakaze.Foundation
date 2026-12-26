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
Console.WriteLine($"Shimakaze.Foundation.Audio MVP · Backend: {engine.BackendKind}");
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

using var stream = engine.OpenOutput(
    new()
    {
        Format = outputFormat,
        BufferDurationMs = 20,
    },
    mixer.Render);

// 创建三路纯数学合成正弦波测试音轨（零文件解码）
SineWaveSource leftTone = new(outputFormat.SampleRate, 440.0);
SineWaveSource rightTone = new(outputFormat.SampleRate, 554.37);
SineWaveSource panTone = new(outputFormat.SampleRate, 329.63);

var leftTrack = mixer.AddSource(leftTone, AudioChannelRoute.SoloOutputChannel(1, outputFormat.Channels, 0));
var rightTrack = mixer.AddSource(rightTone, AudioChannelRoute.SoloOutputChannel(1, outputFormat.Channels, 1));
var panTrack = mixer.AddSource(panTone);

leftTrack.IsMuted = true;
rightTrack.IsMuted = true;
panTrack.IsMuted = false;

stream.Play();

Console.WriteLine();
Console.WriteLine("交互控制（按对应键切换）：");
Console.WriteLine("  [1] 仅左声道 440 Hz（SoloOutputChannel -> Left）");
Console.WriteLine("  [2] 仅右声道 554 Hz（SoloOutputChannel -> Right）");
Console.WriteLine("  [3] 立体声声像左右自动摆动 330 Hz（Pan Sweep）");
Console.WriteLine("  [4] 独立静音/恢复 左声道主输出（MasterChannelGain[0]）");
Console.WriteLine("  [5] 独立静音/恢复 右声道主输出（MasterChannelGain[1]）");
Console.WriteLine("  [+]/[-] 调节主音量   [Space] 暂停/恢复   [Q]/[Esc] 退出");
Console.WriteLine();

bool panSweepEnabled = true;
double panPhase = 0;

void PrintStatus()
{
    string leftMaster = mixer.GetMasterChannelGain(0) > 0 ? "开" : "静音";
    string rightMaster = mixer.GetMasterChannelGain(1) > 0 ? "开" : "静音";
    string mode = !leftTrack.IsMuted
        ? "仅左声道"
        : !rightTrack.IsMuted
            ? "仅右声道"
            : "立体声声像摆动";
    string playState = stream.IsRunning ? "播放中" : "已暂停";
    Console.Write($"\r状态: {playState} | 模式: {mode} | 主音量: {mixer.MasterVolume:P0} | 左声道: {leftMaster} | 右声道: {rightMaster}     ");
}

PrintStatus();

while (true)
{
    if (panSweepEnabled && !panTrack.IsMuted)
    {
        panPhase += 0.06;
        panTrack.Pan = MathF.Sin((float)panPhase);
    }

    if (!Console.KeyAvailable)
    {
        Thread.Sleep(25);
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

    PrintStatus();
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