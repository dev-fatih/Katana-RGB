using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace KatanaRGB;

public enum LightingMode : byte
{
    Off = 0,
    Steady = 1,
    Breath = 2,
    ColorCycle = 3,
    Wave = 4,
    Customize = 5 // Software-level 4-zone individual Steady mode
}

public enum LightSpeed
{
    Slow = 0,
    Medium = 1,
    Fast = 2
}

public enum WaveDirection : byte
{
    Left = 0,   // Right-to-Left (<)
    Right = 1   // Left-to-Right (>)
}

public readonly record struct RgbColor(byte R, byte G, byte B)
{
    public RgbColor Scale(double brightness01)
    {
        double f = Math.Clamp(brightness01, 0.0, 1.0);
        return new RgbColor(
            (byte)Math.Round(R * f),
            (byte)Math.Round(G * f),
            (byte)Math.Round(B * f));
    }

    public string ToHex() => $"#{R:X2}{G:X2}{B:X2}";

    public static RgbColor FromHex(string hex)
    {
        hex = hex.Trim().TrimStart('#');
        if (hex.Length == 6 &&
            byte.TryParse(hex.AsSpan(0, 2), System.Globalization.NumberStyles.HexNumber, null, out byte r) &&
            byte.TryParse(hex.AsSpan(2, 2), System.Globalization.NumberStyles.HexNumber, null, out byte g) &&
            byte.TryParse(hex.AsSpan(4, 2), System.Globalization.NumberStyles.HexNumber, null, out byte b))
        {
            return new RgbColor(r, g, b);
        }
        return new RgbColor(229, 37, 63);
    }
}

/// <summary>
/// Direct USB HID Feature Report driver for MSI MysticLight MS-1565 (VID 0x1462, PID 0x1601).
/// Zero background services required; supports hardware flash persistence (0xA0).
/// </summary>
public sealed class Msi1565HidController
{
    private const string TargetVidPid = "vid_1462&pid_1601";
    private const int PacketSize = 64;
    private const byte ReportIdWrite = 0x02;
    private const byte ReportIdRead = 0x01;
    private const byte PacketSelectZones = 0x01;
    private const byte PacketSetEffect = 0x02;
    private const byte PacketSaveFlash = 0xA0;

    private const byte Zone1 = 0x01;
    private const byte Zone2 = 0x02;
    private const byte Zone3 = 0x04;
    private const byte Zone4 = 0x08;
    private const byte ZoneAll = 0x0F;

    private static readonly RgbColor[] RainbowPalette =
    [
        new(255, 0, 0),
        new(255, 128, 0),
        new(255, 255, 0),
        new(0, 255, 0),
        new(0, 255, 255),
        new(0, 0, 255),
        new(180, 0, 255),
        new(255, 0, 0)
    ];

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVICE_INTERFACE_DATA
    {
        public int cbSize;
        public Guid InterfaceClassGuid;
        public int Flags;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct SP_DEVICE_INTERFACE_DETAIL_DATA
    {
        public int cbSize;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 512)]
        public string DevicePath;
    }

    [DllImport("hid.dll")]
    private static extern void HidD_GetHidGuid(out Guid hidGuid);

    [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, IntPtr enumerator, IntPtr hwndParent, uint flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiEnumDeviceInterfaces(IntPtr deviceInfoSet, IntPtr deviceInfoData, ref Guid interfaceClassGuid, uint memberIndex, ref SP_DEVICE_INTERFACE_DATA deviceInterfaceData);

    [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr deviceInfoSet, ref SP_DEVICE_INTERFACE_DATA deviceInterfaceData, ref SP_DEVICE_INTERFACE_DETAIL_DATA deviceInterfaceDetailData, uint deviceInterfaceDetailDataSize, out uint requiredSize, IntPtr deviceInfoData);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

    [DllImport("hid.dll", SetLastError = true)]
    private static extern bool HidD_SetFeature(SafeFileHandle hidDeviceObject, byte[] lpReportBuffer, int reportBufferLength);

    [DllImport("hid.dll", SetLastError = true)]
    private static extern bool HidD_GetFeature(SafeFileHandle hidDeviceObject, byte[] lpReportBuffer, int reportBufferLength);

    [DllImport("hid.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool HidD_GetProductString(SafeFileHandle hidDeviceObject, byte[] buffer, int bufferLength);

    public (bool Connected, string ProductName, string? DevicePath) DetectDevice()
    {
        string? path = FindDevicePath();
        if (path == null)
            return (false, "Device not found (VID_1462&PID_1601)", null);

        using var handle = OpenHandle(path);
        if (handle.IsInvalid)
            return (false, $"Access error (Win32 {Marshal.GetLastWin32Error()})", path);

        byte[] prod = new byte[256];
        string name = HidD_GetProductString(handle, prod, prod.Length)
            ? Encoding.Unicode.GetString(prod).TrimEnd('\0')
            : "MysticLight MS-1565";

        return (true, name, path);
    }

    public void ApplyProfile(KeyboardProfile profile, bool saveToFlash = true)
    {
        string path = FindDevicePath()
            ?? throw new InvalidOperationException("MSI 4-zone RGB keyboard (VID_1462&PID_1601) not found.");

        using var handle = OpenHandle(path);
        if (handle.IsInvalid)
            throw new InvalidOperationException($"Failed to open keyboard HID device (Win32 error: {Marshal.GetLastWin32Error()}).");

        double brightness = Math.Clamp(profile.Brightness / 100.0, 0.0, 1.0);

        switch (profile.Mode)
        {
            case LightingMode.Off:
                SelectZones(handle, ZoneAll);
                SendEffect(handle, 0x00, [new RgbColor(0, 0, 0)], 600, profile.Direction);
                break;

            case LightingMode.Steady:
                SelectZones(handle, ZoneAll);
                var steadyColor = RgbColor.FromHex(profile.SteadyColorHex).Scale(brightness);
                // MSI Mystic Light sends 2 identical keyframes (0 and 100) with speed 600 for Steady
                SendEffect(handle, 0x01, [steadyColor, steadyColor], 600, profile.Direction);
                break;

            case LightingMode.Customize:
                byte[] zoneMasks = [Zone1, Zone2, Zone3, Zone4];
                for (int i = 0; i < 4; i++)
                {
                    var zColor = RgbColor.FromHex(profile.ZoneColorsHex[i]).Scale(brightness);
                    SelectZones(handle, zoneMasks[i]);
                    SendEffect(handle, 0x01, [zColor, zColor], 600, profile.Direction);
                }
                break;

            case LightingMode.Breath:
            case LightingMode.ColorCycle:
            case LightingMode.Wave:
                SelectZones(handle, ZoneAll);
                var colors = BuildAnimationPalette(profile, brightness);
                ushort speedValue = ComputeCycleDurationCs(profile.Mode, profile.Speed, colors.Count);
                byte hwMode = (byte)profile.Mode; // 2=Breath, 3=ColorCycle, 4=Wave
                SendEffect(handle, hwMode, colors, speedValue, profile.Direction);
                break;
        }

        if (saveToFlash)
        {
            SendPacket(handle, PacketSaveFlash, []);
        }
    }

    /// <summary>
    /// Computes the MS-1565 animation cycle duration in centiseconds (seconds * 100).
    /// On MS-1565 hardware, this register sets the duration of the ENTIRE keyframe cycle (0..100),
    /// so Breath and Color Cycle scale with the number of color transitions for consistent feel.
    /// </summary>
    private static ushort ComputeCycleDurationCs(LightingMode mode, LightSpeed speed, int keyframeCount)
    {
        int segments = Math.Max(1, keyframeCount - 1);
        double totalSeconds = mode switch
        {
            // Natural per-breath fade-in/out duration multiplied by number of color pulses
            LightingMode.Breath => segments * (speed switch
            {
                LightSpeed.Slow => 4.5,
                LightSpeed.Medium => 2.5,
                LightSpeed.Fast => 1.2,
                _ => 2.5
            }),
            // Smooth per-color transition duration
            LightingMode.ColorCycle => segments * (speed switch
            {
                LightSpeed.Slow => 3.5,
                LightSpeed.Medium => 1.8,
                LightSpeed.Fast => 0.8,
                _ => 1.8
            }),
            // Full keyboard wave sweep (Medium 5.0s = 0x01F4 matches official MSI Mystic Light)
            LightingMode.Wave => speed switch
            {
                LightSpeed.Slow => 10.0,
                LightSpeed.Medium => 5.0,
                LightSpeed.Fast => 2.5,
                _ => 5.0
            },
            _ => 6.0
        };

        int cs = (int)Math.Round(totalSeconds * 100.0);
        return (ushort)Math.Clamp(cs, 100, 30000);
    }

    private static List<RgbColor> BuildAnimationPalette(KeyboardProfile profile, double brightness)
    {
        var list = new List<RgbColor>();
        if (profile.UseRainbow)
        {
            foreach (var c in RainbowPalette)
                list.Add(c.Scale(brightness));
        }
        else
        {
            // Deduplicate consecutive identical colors so single-color breathing/cycling stays clean
            for (int i = 0; i < 4; i++)
            {
                var scaled = RgbColor.FromHex(profile.ZoneColorsHex[i]).Scale(brightness);
                if (list.Count == 0 || list[^1] != scaled)
                    list.Add(scaled);
            }

            // Loop back to first color for seamless transitions (at least 2 keyframes: 0 and 100)
            list.Add(list[0]);
        }
        return list;
    }

    private static void SelectZones(SafeFileHandle handle, byte zoneMask)
    {
        SendPacket(handle, PacketSelectZones, [zoneMask]);
    }

    private static void SendEffect(SafeFileHandle handle, byte hwMode, List<RgbColor> colors, ushort speedVal, WaveDirection direction)
    {
        var payload = new List<byte>(56)
        {
            hwMode,
            (byte)(speedVal & 0xFF),
            (byte)((speedVal >> 8) & 0xFF),
            0x00,
            0x00,
            0x0F,
            0x01,
            (byte)direction
        };

        int count = Math.Min(colors.Count, 10); // MAX_MS_1565_KEYFRAMES = 10
        for (int i = 0; i < count; i++)
        {
            byte timeVal;
            if (count == 1)
                timeVal = 0;
            else if (i == count - 1)
                timeVal = 100;
            else
                timeVal = (byte)((i * 100) / (count - 1));

            payload.Add(timeVal);
            payload.Add(colors[i].R);
            payload.Add(colors[i].G);
            payload.Add(colors[i].B);
        }

        SendPacket(handle, PacketSetEffect, payload.ToArray());
    }

    private static void SendPacket(SafeFileHandle handle, byte packetId, byte[] payload)
    {
        byte[] packet = new byte[PacketSize];
        packet[0] = ReportIdWrite;
        packet[1] = packetId;
        int copyLen = Math.Min(payload.Length, PacketSize - 2);
        if (copyLen > 0)
            Array.Copy(payload, 0, packet, 2, copyLen);

        if (!HidD_SetFeature(handle, packet, packet.Length))
            throw new InvalidOperationException($"HID write failed (Packet 0x{packetId:X2}, Win32 error: {Marshal.GetLastWin32Error()}).");

        // Some firmware ops expect a feature read ack
        byte[] ack = new byte[PacketSize];
        ack[0] = ReportIdRead;
        HidD_GetFeature(handle, ack, ack.Length);
    }

    private static string? FindDevicePath()
    {
        HidD_GetHidGuid(out Guid hidGuid);
        IntPtr devInfo = SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero, 0x12); // DIGCF_PRESENT | DIGCF_DEVICEINTERFACE
        if (devInfo == IntPtr.Zero || devInfo == new IntPtr(-1))
            return null;

        try
        {
            var ifData = new SP_DEVICE_INTERFACE_DATA { cbSize = Marshal.SizeOf<SP_DEVICE_INTERFACE_DATA>() };
            for (uint i = 0; SetupDiEnumDeviceInterfaces(devInfo, IntPtr.Zero, ref hidGuid, i, ref ifData); i++)
            {
                var detail = new SP_DEVICE_INTERFACE_DETAIL_DATA { cbSize = IntPtr.Size == 8 ? 8 : 6 };
                if (SetupDiGetDeviceInterfaceDetail(devInfo, ref ifData, ref detail, 1024, out _, IntPtr.Zero))
                {
                    if (detail.DevicePath.Contains(TargetVidPid, StringComparison.OrdinalIgnoreCase))
                        return detail.DevicePath;
                }
            }
            return null;
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(devInfo);
        }
    }

    private static SafeFileHandle OpenHandle(string path)
    {
        const uint GenericReadWrite = 0xC0000000;
        const uint FileShareReadWrite = 0x00000003;
        const uint OpenExisting = 3;
        return CreateFile(path, GenericReadWrite, FileShareReadWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
    }
}
