using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Media.Audio;
using Windows.Win32.System.Com;
using Windows.Win32.System.Com.StructuredStorage;
using Windows.Win32.UI.Shell.PropertiesSystem;

namespace Shimakaze.Foundation.Audio.Wasapi;

/// <summary>
/// 基于 Windows WASAPI 的原生低延迟多声道音频输出后端（零运行时封送、NativeAOT 兼容）。
/// </summary>
public sealed unsafe class WasapiAudioBackend : IAudioBackend
{
    private const uint RpcEChangedMode = 0x80010106;
    private static readonly Guid KsDataFormatSubtypeIeeeFloat = new(0x00000003, 0x0000, 0x0010, 0x80, 0x00, 0x00, 0xAA, 0x00, 0x38, 0x9B, 0x71);

    private readonly Lock _notificationLock = new();
    private IMMDeviceEnumerator* _notificationEnumerator;
    private IMMNotificationClient* _notificationClientPtr;
    private WasapiDeviceNotificationClient? _notificationClient;
    private EventHandler<AudioDeviceChangedEventArgs>? _deviceChanged;
    private bool _disposed;

    /// <inheritdoc />
    public event EventHandler<AudioDeviceChangedEventArgs>? DeviceChanged
    {
        add
        {
            using (_notificationLock.EnterScope())
            {
                _deviceChanged += value;
                if (OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000) && _notificationEnumerator is null)
                    EnsureNotificationRegistered();
            }
        }
        remove
        {
            using (_notificationLock.EnterScope())
            {
                _deviceChanged -= value;
                if (_deviceChanged is null && OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000))
                    UnregisterNotification();
            }
        }
    }

    /// <inheritdoc />
    public AudioBackendKind BackendKind => AudioBackendKind.Wasapi;

    /// <inheritdoc />
    public bool IsAvailable => OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000);

    /// <inheritdoc />
    public IReadOnlyList<AudioDeviceInfo> EnumerateOutputDevices()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000))
            return [];

        return EnumerateOutputDevicesCore();
    }

    /// <inheritdoc />
    public AudioDeviceInfo? GetDefaultOutputDevice()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000))
            return null;

        return GetDefaultOutputDeviceCore();
    }

    /// <inheritdoc />
    public IAudioOutput OpenOutput(AudioStreamOptions options, AudioRenderCallback callback)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000))
            throw new PlatformNotSupportedException("WASAPI 音频后端仅支持 Windows Vista 及更高版本。");

        return new WasapiOutputStream(options, callback);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        using (_notificationLock.EnterScope())
        {
            _deviceChanged = null;
            if (OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000))
                UnregisterNotification();
        }
    }

    [SupportedOSPlatform("windows6.0.6000")]
    private void EnsureNotificationRegistered()
    {
        if (_disposed || _notificationEnumerator is not null)
            return;

        using ComScope comScope = new();
        var enumerator = CreateDeviceEnumerator();
        if (enumerator is null)
            return;

        WasapiDeviceNotificationClient client = new(args => _deviceChanged?.Invoke(this, args));
        nint comPtr = WasapiDeviceNotificationClient.NotificationComWrappers.Instance
            .GetOrCreateComInterfaceForObject(client, CreateComInterfaceFlags.None);
        var clientPtr = (IMMNotificationClient*)comPtr;

        if (enumerator->RegisterEndpointNotificationCallback(clientPtr).Failed)
        {
            ((IUnknown*)clientPtr)->Release();
            enumerator->Release();
            return;
        }

        _notificationEnumerator = enumerator;
        _notificationClientPtr = clientPtr;
        _notificationClient = client;
    }

    [SupportedOSPlatform("windows6.0.6000")]
    private void UnregisterNotification()
    {
        if (_notificationEnumerator is not null && _notificationClientPtr is not null)
            _ = _notificationEnumerator->UnregisterEndpointNotificationCallback(_notificationClientPtr);

        if (_notificationClientPtr is not null)
        {
            ((IUnknown*)_notificationClientPtr)->Release();
            _notificationClientPtr = null;
        }

        if (_notificationEnumerator is not null)
        {
            _notificationEnumerator->Release();
            _notificationEnumerator = null;
        }

        _notificationClient = null;
    }

    [SupportedOSPlatform("windows6.0.6000")]
    private static List<AudioDeviceInfo> EnumerateOutputDevicesCore()
    {
        using ComScope comScope = new();
        var enumerator = CreateDeviceEnumerator();
        if (enumerator is null)
            return [];

        try
        {
            string? defaultId = GetDefaultDeviceId(enumerator);
            IMMDeviceCollection* collection = null;
            if (enumerator->EnumAudioEndpoints(EDataFlow.eRender, DEVICE_STATE.DEVICE_STATE_ACTIVE, &collection).Failed
                || collection is null)
            {
                return [];
            }

            try
            {
                uint count = 0;
                if (collection->GetCount(&count).Failed || count is 0)
                    return [];

                List<AudioDeviceInfo> devices = [];
                for (uint i = 0; i < count; i++)
                {
                    IMMDevice* device = null;
                    if (collection->Item(i, &device).Failed || device is null)
                        continue;

                    try
                    {
                        var info = ReadDeviceInfo(device, defaultId);
                        if (info is not null)
                            devices.Add(info);
                    }
                    finally
                    {
                        device->Release();
                    }
                }

                return devices;
            }
            finally
            {
                collection->Release();
            }
        }
        finally
        {
            enumerator->Release();
        }
    }

    [SupportedOSPlatform("windows6.0.6000")]
    private static AudioDeviceInfo? GetDefaultOutputDeviceCore()
    {
        using ComScope comScope = new();
        var enumerator = CreateDeviceEnumerator();
        if (enumerator is null)
            return null;

        try
        {
            IMMDevice* device = null;
            if (enumerator->GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eConsole, &device).Failed
                || device is null)
            {
                return null;
            }

            try
            {
                string? id = ReadDeviceId(device);
                return ReadDeviceInfo(device, id);
            }
            finally
            {
                device->Release();
            }
        }
        finally
        {
            enumerator->Release();
        }
    }

    [SupportedOSPlatform("windows6.0.6000")]
    internal static IMMDeviceEnumerator* CreateDeviceEnumerator()
    {
        var clsid = typeof(MMDeviceEnumerator).GUID;
        var iid = IMMDeviceEnumerator.IID_Guid;
        void* ppv = null;
        var hr = PInvoke.CoCreateInstance(&clsid, null, CLSCTX.CLSCTX_ALL, &iid, &ppv);
        return hr.Succeeded ? (IMMDeviceEnumerator*)ppv : null;
    }

    [SupportedOSPlatform("windows6.0.6000")]
    internal static string? ReadDeviceId(IMMDevice* device)
    {
        PWSTR idPtr = default;
        if (device->GetId(&idPtr).Failed || idPtr.Value is null)
            return null;

        try
        {
            return idPtr.ToString();
        }
        finally
        {
            PInvoke.CoTaskMemFree(idPtr.Value);
        }
    }

    [SupportedOSPlatform("windows6.0.6000")]
    internal static AudioDeviceInfo? ReadDeviceInfo(IMMDevice* device, string? defaultDeviceId)
    {
        string? id = ReadDeviceId(device);
        if (string.IsNullOrEmpty(id))
            return null;

        string name = ReadFriendlyName(device) ?? id;
        var defaultFormat = ReadMixFormat(device);
        bool isDefault = string.Equals(id, defaultDeviceId, StringComparison.OrdinalIgnoreCase);
        return new(id, name, isDefault, defaultFormat, AudioBackendKind.Wasapi);
    }

    [SupportedOSPlatform("windows6.0.6000")]
    private static string? GetDefaultDeviceId(IMMDeviceEnumerator* enumerator)
    {
        IMMDevice* device = null;
        if (enumerator->GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eConsole, &device).Failed
            || device is null)
        {
            return null;
        }

        try
        {
            return ReadDeviceId(device);
        }
        finally
        {
            device->Release();
        }
    }

    [SupportedOSPlatform("windows6.0.6000")]
    private static string? ReadFriendlyName(IMMDevice* device)
    {
        IPropertyStore* store = null;
        if (device->OpenPropertyStore(STGM.STGM_READ, &store).Failed || store is null)
            return null;

        try
        {
            PROPVARIANT value = default;
            var key = PInvoke.PKEY_Device_FriendlyName;
            if (store->GetValue(&key, &value).Failed)
                return null;

            try
            {
                if (value.Anonymous.Anonymous.vt == Windows.Win32.System.Variant.VARENUM.VT_LPWSTR)
                {
                    var pwsz = value.Anonymous.Anonymous.Anonymous.pwszVal;
                    return pwsz.Value is not null ? pwsz.ToString() : null;
                }

                return null;
            }
            finally
            {
                _ = PInvoke.PropVariantClear(&value);
            }
        }
        finally
        {
            store->Release();
        }
    }

    [SupportedOSPlatform("windows6.0.6000")]
    private static AudioFormat ReadMixFormat(IMMDevice* device)
    {
        var audioClientIid = IAudioClient.IID_Guid;
        void* clientPtr = null;
        if (device->Activate(&audioClientIid, CLSCTX.CLSCTX_ALL, null, &clientPtr).Failed
            || clientPtr is null)
        {
            return AudioFormat.Stereo48kFloat;
        }

        var client = (IAudioClient*)clientPtr;
        try
        {
            WAVEFORMATEX* mixFormat = null;
            if (client->GetMixFormat(&mixFormat).Failed || mixFormat is null)
                return AudioFormat.Stereo48kFloat;

            try
            {
                int sampleRate = (int)mixFormat->nSamplesPerSec;
                int channels = mixFormat->nChannels;
                var mask = AudioChannelMask.None;
                if (mixFormat->wFormatTag == (ushort)PInvoke.WAVE_FORMAT_EXTENSIBLE
                    && mixFormat->cbSize >= 22)
                {
                    var ext = (WAVEFORMATEXTENSIBLE*)mixFormat;
                    mask = (AudioChannelMask)ext->dwChannelMask;
                }

                return new(sampleRate, channels, AudioSampleFormat.IeeeFloat32, mask);
            }
            finally
            {
                PInvoke.CoTaskMemFree(mixFormat);
            }
        }
        finally
        {
            client->Release();
        }
    }

    internal static WAVEFORMATEXTENSIBLE BuildFloatWaveFormat(AudioFormat format)
    {
        int channels = Math.Max(1, format.Channels);
        int sampleRate = Math.Max(8_000, format.SampleRate);
        int blockAlign = channels * sizeof(float);

        WAVEFORMATEXTENSIBLE ext = default;
        ext.Format.wFormatTag = (ushort)PInvoke.WAVE_FORMAT_EXTENSIBLE;
        ext.Format.nChannels = (ushort)channels;
        ext.Format.nSamplesPerSec = (uint)sampleRate;
        ext.Format.wBitsPerSample = 32;
        ext.Format.nBlockAlign = (ushort)blockAlign;
        ext.Format.nAvgBytesPerSec = (uint)(sampleRate * blockAlign);
        ext.Format.cbSize = (ushort)(Unsafe.SizeOf<WAVEFORMATEXTENSIBLE>() - Unsafe.SizeOf<WAVEFORMATEX>());
        ext.Samples.wValidBitsPerSample = 32;
        ext.dwChannelMask = (uint)format.EffectiveChannelMask;
        ext.SubFormat = KsDataFormatSubtypeIeeeFloat;
        return ext;
    }

    [SupportedOSPlatform("windows6.0.6000")]
    internal readonly struct ComScope : IDisposable
    {
        private readonly bool _shouldUninitialize;

        public ComScope()
        {
            var hr = PInvoke.CoInitializeEx(null, COINIT.COINIT_MULTITHREADED);
            _shouldUninitialize = hr.Succeeded;
            if (hr.Failed && unchecked((uint)hr.Value) != RpcEChangedMode)
                hr.ThrowOnFailure();
        }

        public void Dispose()
        {
            if (_shouldUninitialize)
                PInvoke.CoUninitialize();
        }
    }
}