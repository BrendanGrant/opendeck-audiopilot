using System.Runtime.InteropServices;
using static AudioPilot.NativeMethods;

namespace AudioPilot;

[System.Runtime.Versioning.SupportedOSPlatform("windows")]
internal static class AudioController
{
    private static readonly PropertyKey FriendlyName = new(new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), 14);
    private static readonly PropertyKey InterfaceFriendlyName = new(new Guid("026e516e-b814-414b-83cd-856d6fef4822"), 2);

    public static IReadOnlyList<AudioOutput> GetActiveOutputs()
    {
        EnsureWindows();

        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorClass();
        try
        {
            Marshal.ThrowExceptionForHR(enumerator.EnumAudioEndpoints(Render, Active, out var collection));
            try
            {
                Marshal.ThrowExceptionForHR(collection.GetCount(out var count));
                var devices = new List<AudioOutput>();

                for (uint index = 0; index < count; index++)
                {
                    Marshal.ThrowExceptionForHR(collection.Item(index, out var device));
                    try
                    {
                        Marshal.ThrowExceptionForHR(device.GetId(out var id));
                        Marshal.ThrowExceptionForHR(device.OpenPropertyStore(0, out var properties));
                        try
                        {
                            var name = GetString(properties, FriendlyName) ?? "(unnamed output)";
                            var adapter = GetString(properties, InterfaceFriendlyName) ?? "unknown adapter";
                            devices.Add(new AudioOutput(id, name, adapter));
                        }
                        finally { Marshal.ReleaseComObject(properties); }
                    }
                    finally { Marshal.ReleaseComObject(device); }
                }

                return devices;
            }
            finally { Marshal.ReleaseComObject(collection); }
        }
        finally { Marshal.ReleaseComObject(enumerator); }
    }

    public static IReadOnlyDictionary<AudioRole, string> GetDefaultOutputIds()
    {
        EnsureWindows();

        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorClass();
        try
        {
            var result = new Dictionary<AudioRole, string>();
            foreach (var role in Enum.GetValues<AudioRole>())
            {
                var code = enumerator.GetDefaultAudioEndpoint(Render, (int)role, out var device);
                if (code < 0)
                {
                    continue;
                }

                try
                {
                    Marshal.ThrowExceptionForHR(device.GetId(out var id));
                    result.Add(role, id);
                }
                finally { Marshal.ReleaseComObject(device); }
            }

            return result;
        }
        finally { Marshal.ReleaseComObject(enumerator); }
    }

    public static void SetDefaultOutput(string id, AudioRole? onlyRole = null)
    {
        EnsureWindows();

        var policyType = Type.GetTypeFromCLSID(PolicyConfigClassId)
            ?? throw new InvalidOperationException("Windows audio policy is unavailable.");
        var policy = (IPolicyConfig)(Activator.CreateInstance(policyType)
            ?? throw new InvalidOperationException("Windows audio policy could not be started."));
        try
        {
            var roles = onlyRole is null ? Enum.GetValues<AudioRole>() : new[] { onlyRole.Value };
            foreach (var role in roles)
            {
                Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(id, (int)role));
            }
        }
        finally { Marshal.ReleaseComObject(policy); }
    }

    private static string? GetString(IPropertyStore properties, PropertyKey key)
    {
        Marshal.ThrowExceptionForHR(properties.GetValue(ref key, out var value));
        try
        {
            return value.Type == 31 && value.StringValue != IntPtr.Zero
                ? Marshal.PtrToStringUni(value.StringValue)
                : null;
        }
        finally { PropVariantClear(ref value); }
    }

    private static void EnsureWindows()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows audio outputs require Windows.");
        }
    }
}
