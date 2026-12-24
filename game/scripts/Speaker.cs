using System.Runtime.InteropServices;
namespace SousBois;

/// <summary>Windows retient, pour chaque programme, s'il a été coupé dans le mélangeur de volume. Le jeu peut alors sembler muet sans raison : le menu le dit et propose de rétablir le son.</summary>
public static class Speaker
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] sealed class Devices { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDevices { [PreserveSig] int Enum(int flow, int mask, out IntPtr all); [PreserveSig] int Default(int flow, int role, out IDevice d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDevice { [PreserveSig] int Activate(ref Guid id, int context, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IManager { [PreserveSig] int A(); [PreserveSig] int B(); [PreserveSig] int Sessions(out ISessions l); }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISessions { [PreserveSig] int Count(out int n); [PreserveSig] int Get(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s); }
    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISession { [PreserveSig] int A(); [PreserveSig] int B(); [PreserveSig] int C(); [PreserveSig] int D(); [PreserveSig] int E(); [PreserveSig] int F(); [PreserveSig] int G(); [PreserveSig] int H(); [PreserveSig] int I(); [PreserveSig] int J(); [PreserveSig] int K(); [PreserveSig] int Process(out int id); }
    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IVolume { [PreserveSig] int Set(float v, IntPtr g); [PreserveSig] int Get(out float v); [PreserveSig] int Mute([MarshalAs(UnmanagedType.Bool)] bool m, IntPtr g); [PreserveSig] int Muted([MarshalAs(UnmanagedType.Bool)] out bool m); }

    static IEnumerable<IVolume> Mine()
    {
        var l = new List<IVolume>(); if (!OperatingSystem.IsWindows()) return l;
        try
        {
            var id = new Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"); if (((IDevices)(object)new Devices()).Default(0, 1, out var d) != 0 || d.Activate(ref id, 23, IntPtr.Zero, out var o) != 0 || ((IManager)o).Sessions(out var all) != 0) return l; all.Count(out int n);
            for (int i = 0; i < n; i++) if (all.Get(i, out var s) == 0 && ((ISession)s).Process(out int pid) >= 0 && pid == Environment.ProcessId) l.Add((IVolume)s);
        }
        catch (Exception e) when (e is COMException or InvalidCastException or NotSupportedException) { }
        return l;
    }
    /// <summary>Vrai si Windows a coupé ce programme, ou mis son volume à zéro.</summary>
    public static bool Cut { get { foreach (var v in Mine()) { v.Muted(out bool m); v.Get(out float x); if (m || x < .02f) return true; } return false; } }
    /// <summary>Seulement sur demande, par le bouton du menu.</summary>
    public static void Restore() { foreach (var v in Mine()) { v.Mute(false, IntPtr.Zero); v.Get(out float x); if (x < .02f) v.Set(1, IntPtr.Zero); } }
}
