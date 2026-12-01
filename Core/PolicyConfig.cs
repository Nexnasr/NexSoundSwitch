using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;

namespace NexSoundSwitch.Core;

/// <summary>
/// Windows has no public API for changing the default playback device, so we use the
/// same undocumented IPolicyConfig interface that the Sound control panel uses.
/// </summary>
internal static class PolicyConfig
{
    private static readonly Guid PolicyConfigVistaClassId = new("294935CE-F637-4E7C-A41B-AB255460B862");
    private static readonly Guid PolicyConfigClassId = new("870af99c-171d-4f9e-af0d-e63df40c2bc9");

    private const int SOk = 0;

    public static bool SetDefaultEndpoint(string deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return false;
        }

        foreach (var classId in new[] { PolicyConfigVistaClassId, PolicyConfigClassId })
        {
            object? instance = null;

            try
            {
                var type = Type.GetTypeFromCLSID(classId);
                if (type is null)
                {
                    continue;
                }

                instance = Activator.CreateInstance(type);
                if (instance is not IPolicyConfig policy)
                {
                    continue;
                }

                var success =
                    policy.SetDefaultEndpoint(deviceId, (int)Role.Console) == SOk &&
                    policy.SetDefaultEndpoint(deviceId, (int)Role.Multimedia) == SOk &&
                    policy.SetDefaultEndpoint(deviceId, (int)Role.Communications) == SOk;

                if (success)
                {
                    return true;
                }
            }
            catch (Exception ex) when (ex is COMException or InvalidCastException or NotSupportedException or FileNotFoundException)
            {
                // Fall through to the next class id.
            }
            finally
            {
                if (instance is not null)
                {
                    Marshal.FinalReleaseComObject(instance);
                }
            }
        }

        return false;
    }

    [ComImport]
    [Guid("f8679f50-850a-41cf-9c72-430f290290c8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        [PreserveSig]
        int GetMixFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceName, IntPtr format);

        [PreserveSig]
        int GetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceName, [MarshalAs(UnmanagedType.Bool)] bool isDefault, IntPtr format);

        [PreserveSig]
        int ResetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceName);

        [PreserveSig]
        int SetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceName, IntPtr endpointFormat, IntPtr mixFormat);

        [PreserveSig]
        int GetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string deviceName, [MarshalAs(UnmanagedType.Bool)] bool isDefault, IntPtr defaultPeriod, IntPtr minimumPeriod);

        [PreserveSig]
        int SetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string deviceName, IntPtr period);

        [PreserveSig]
        int GetShareMode([MarshalAs(UnmanagedType.LPWStr)] string deviceName, IntPtr mode);

        [PreserveSig]
        int SetShareMode([MarshalAs(UnmanagedType.LPWStr)] string deviceName, IntPtr mode);

        [PreserveSig]
        int GetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string deviceName, IntPtr key, out IntPtr value);

        [PreserveSig]
        int SetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string deviceName, IntPtr key, IntPtr value);

        [PreserveSig]
        int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string deviceName, int role);

        [PreserveSig]
        int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string deviceName, [MarshalAs(UnmanagedType.Bool)] bool isVisible);
    }
}
