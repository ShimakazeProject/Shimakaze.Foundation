using System;
using System.Collections;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Windows.Win32.Foundation;
using Windows.Win32.Media.Audio;

namespace Shimakaze.Foundation.Audio.Wasapi;

/// <summary>
/// 基于 <see cref="ComWrappers"/> 与 <c>CsWin32</c> <c>PopulateVTable</c> 的零反射 <see cref="IMMNotificationClient"/> 实现，
/// 用于接收 Windows 音频设备插拔与默认设备切换通知。
/// </summary>
[SupportedOSPlatform("windows6.0.6000")]
internal sealed unsafe class WasapiDeviceNotificationClient(Action<AudioDeviceChangedEventArgs> onChanged)
    : IMMNotificationClient.Interface
{
    private readonly Action<AudioDeviceChangedEventArgs> _onChanged = onChanged;

    public HRESULT OnDeviceStateChanged(PCWSTR pwstrDeviceId, DEVICE_STATE dwNewState)
    {
        Raise(AudioDeviceChangeKind.StateChanged, pwstrDeviceId);
        return default;
    }

    public HRESULT OnDeviceAdded(PCWSTR pwstrDeviceId)
    {
        Raise(AudioDeviceChangeKind.Added, pwstrDeviceId);
        return default;
    }

    public HRESULT OnDeviceRemoved(PCWSTR pwstrDeviceId)
    {
        Raise(AudioDeviceChangeKind.Removed, pwstrDeviceId);
        return default;
    }

    public HRESULT OnDefaultDeviceChanged(EDataFlow flow, ERole role, PCWSTR pwstrDefaultDeviceId)
    {
        if (flow is EDataFlow.eRender && role is ERole.eConsole)
            Raise(AudioDeviceChangeKind.DefaultChanged, pwstrDefaultDeviceId);

        return default;
    }

    public HRESULT OnPropertyValueChanged(PCWSTR pwstrDeviceId, PROPERTYKEY key) => default;

    private void Raise(AudioDeviceChangeKind kind, PCWSTR deviceId)
    {
        string id = deviceId.Value is not null ? deviceId.ToString() : string.Empty;
        _onChanged(new(kind, id));
    }

    internal sealed class NotificationComWrappers : ComWrappers
    {
        public static readonly NotificationComWrappers Instance = new();

        private static readonly ComInterfaceEntry* InterfaceEntries = CreateInterfaceEntries();

        private static ComInterfaceEntry* CreateInterfaceEntries()
        {
            var vtbl = (IMMNotificationClient.Vtbl*)RuntimeHelpers.AllocateTypeAssociatedMemory(
                typeof(NotificationComWrappers),
                sizeof(IMMNotificationClient.Vtbl));
            IMMNotificationClient.PopulateVTable(vtbl);

            var entries = (ComInterfaceEntry*)RuntimeHelpers.AllocateTypeAssociatedMemory(
                typeof(NotificationComWrappers),
                sizeof(ComInterfaceEntry));
            entries[0] = new()
            {
                IID = IMMNotificationClient.IID_Guid,
                Vtable = (nint)vtbl,
            };
            return entries;
        }

        protected override ComInterfaceEntry* ComputeVtables(object obj, CreateComInterfaceFlags flags, out int count)
        {
            if (obj is WasapiDeviceNotificationClient)
            {
                count = 1;
                return InterfaceEntries;
            }

            count = 0;
            return null;
        }

        protected override object? CreateObject(nint externalComObject, CreateObjectFlags flags) => null;

        protected override void ReleaseObjects(IEnumerable objects)
        {
        }
    }
}