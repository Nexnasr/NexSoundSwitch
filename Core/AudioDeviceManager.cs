using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;

namespace NexSoundSwitch.Core;

internal sealed record AudioOutputDevice(string Id, string Name);

internal enum SwitchOutcome
{
    Switched,
    SingleDevice,
    NoDevices,
    Failed,
}

internal readonly record struct SwitchResult(SwitchOutcome Outcome, string? DeviceName = null);

internal sealed class AudioDeviceManager
{
    public IReadOnlyList<AudioOutputDevice> GetOutputDevices()
    {
        var devices = new List<AudioOutputDevice>();

        using var enumerator = new MMDeviceEnumerator();
        foreach (var device in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        {
            using (device)
            {
                try
                {
                    devices.Add(new AudioOutputDevice(device.ID, device.FriendlyName));
                }
                catch (COMException)
                {
                    // The device disappeared while we were enumerating it.
                }
            }
        }

        return devices;
    }

    public AudioOutputDevice? GetDefaultDevice()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            return new AudioOutputDevice(device.ID, device.FriendlyName);
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException)
        {
            return null;
        }
    }

    public SwitchResult SwitchToNext()
    {
        IReadOnlyList<AudioOutputDevice> devices;

        try
        {
            devices = GetOutputDevices();
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException)
        {
            return new SwitchResult(SwitchOutcome.Failed);
        }

        if (devices.Count == 0)
        {
            return new SwitchResult(SwitchOutcome.NoDevices);
        }

        if (devices.Count == 1)
        {
            return new SwitchResult(SwitchOutcome.SingleDevice, devices[0].Name);
        }

        var currentId = GetDefaultDevice()?.Id;
        var currentIndex = -1;

        for (var i = 0; i < devices.Count; i++)
        {
            if (string.Equals(devices[i].Id, currentId, StringComparison.OrdinalIgnoreCase))
            {
                currentIndex = i;
                break;
            }
        }

        var next = devices[(currentIndex + 1) % devices.Count];

        return PolicyConfig.SetDefaultEndpoint(next.Id)
            ? new SwitchResult(SwitchOutcome.Switched, next.Name)
            : new SwitchResult(SwitchOutcome.Failed, next.Name);
    }

    public bool SetDefault(AudioOutputDevice device) => PolicyConfig.SetDefaultEndpoint(device.Id);
}
