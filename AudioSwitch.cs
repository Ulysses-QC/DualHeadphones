using System;
using System.Threading;
using System.IO;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;

[assembly: AssemblyVersion("3.0.0.0")]
[assembly: AssemblyFileVersion("3.0.0.0")]
[assembly: AssemblyProduct("DualHeadphones")]
[assembly: AssemblyTitle("双耳机 • DualHeadphones")]
[ComImport, Guid("a95664d2-9614-4f35-a746-de8db63617e6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Devices
{
    void All(int flow, int state, out Items items);
    void Default(int flow, int role, out Endpoint ep);
    void Get([MarshalAs(UnmanagedType.LPWStr)] string id, out Endpoint ep);
}

[ComImport, Guid("0bd7a1be-7a1a-44db-8397-cc5392387b5e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Items
{
    void Count(out int n);
    void Item(int i, out Endpoint ep);
}

[ComImport, Guid("d666063f-1587-4e43-81f1-b948e807363f"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Endpoint
{
    void Activate(ref Guid iid, int cls, IntPtr param, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    void Store(int mode, out IStore store);
    void Id([MarshalAs(UnmanagedType.LPWStr)] out string id);
    void State(out int s);
}

[ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Policy
{
    void a();
    void b();
    void c();
    void d();
    void e();
    void f();
    void g();
    void h();
    void i();
    void j();
    void SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
}

[ComImport, Guid("1cb9ad4c-dbfa-4c32-b178-c2f568a703b2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Client
{
    void Init(int share, uint flags, long duration, long period, IntPtr format, IntPtr session);
    void Size(out int n);
    void Latency(out long t);
    void Padding(out int n);
    void Supported();
    void Format(out IntPtr p);
    void Period(out long a, out long b);
    void Start();
    void Stop();
    void Reset();
    void Event(IntPtr h);
    void Service(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
}

[ComImport, Guid("c8adbd64-e71e-48a0-a4de-185c395cd317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Capture
{
    void Get(out IntPtr buf, out int n, out int flags, IntPtr pos, IntPtr time);
    void Release(int n);
    void Next(out int n);
}

[ComImport, Guid("f294acfc-3146-4483-a7bf-addca7c260e2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Render
{
    void Get(int n, out IntPtr buf);
    void Release(int n, int flags);
}

[StructLayout(LayoutKind.Sequential, Pack = 4)]
struct Key
{
    public Guid fmt;
    public uint pid;
    public Key(string f, uint id)
    {
        fmt = new Guid(f);
        pid = id;
    }
}

[StructLayout(LayoutKind.Sequential)]
struct Blob
{
    public uint count;
    public IntPtr ptr;
}

[StructLayout(LayoutKind.Explicit)]
struct Variant
{
    [FieldOffset(0)]
    public ushort type;
    [FieldOffset(8)]
    public Blob bytes;
    [FieldOffset(8)]
    public IntPtr str;
}

[ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IStore
{
    void Count(out int n);
    void KeyAt(int i, out Key k);
    void GetValue(ref Key k, out Variant v);
}

sealed class AudioFormat
{
    public int hz, bits, ch, valid, kind, bytes;
    public static AudioFormat Read(IntPtr p, int len)
    {
        if (len < 16 || p == IntPtr.Zero)
            return null;
        var f = new AudioFormat();
        f.kind = (ushort)Marshal.ReadInt16(p, 0);
        f.ch = (ushort)Marshal.ReadInt16(p, 2);
        f.hz = Marshal.ReadInt32(p, 4);
        f.bytes = Marshal.ReadInt32(p, 8);
        f.bits = (ushort)Marshal.ReadInt16(p, 14);
        f.valid = f.bits;
        if (f.kind == 65534 && len >= 40 && Marshal.ReadInt16(p, 16) >= 22)
        {
            f.kind = Marshal.ReadInt32(p, 24);
            int v = Marshal.ReadInt16(p, 18);
            if (v > 0 && v <= f.bits)
                f.valid = v;
        }

        if (f.ch < 1 || f.hz <= 0 || f.bytes <= 0)
            return null;
        return f;
    }

    public string Line
    {
        get
        {
            string fmt = kind == 1 ? "PCM" : kind == 3 ? "Float" : "格式 0x" + kind.ToString("X");
            string size = valid == bits ? bits.ToString() : valid + "/" + bits;
            return String.Format(CultureInfo.InvariantCulture, "{0:0.###} kHz   ·   {1} bit {2}   ·   {3} 声道   ·   {4:#,0.###} kb/s", hz / 1000.0, size, fmt, ch, bytes * .008);
        }
    }
}

class Device
{
    [DllImport("ole32.dll")]
    static extern int PropVariantClear(ref Variant v);
    public AudioFormat format;
    public string Caption
    {
        get
        {
            return format == null ? "Windows 未提供共享设备格式" : format.Line;
        }
    }

    public bool Call
    {
        get
        {
            return Regex.IsMatch(name, @"hands.free|AG Audio|免提|通话", RegexOptions.IgnoreCase);
        }
    }

    static string TextProp(IStore st, string fmt, uint pid)
    {
        var key = new Key(fmt, pid);
        Variant v;
        st.GetValue(ref key, out v);
        try
        {
            return v.type == 31 ? Marshal.PtrToStringUni(v.str) : null;
        }
        finally
        {
            PropVariantClear(ref v);
        }
    }

    static AudioFormat ReadFmt(IStore st)
    {
        var key = new Key("f19f064d-082c-4e27-bc73-6882a1bb8e4c", 0);
        Variant v;
        st.GetValue(ref key, out v);
        try
        {
            return v.type == 65 ? AudioFormat.Read(v.bytes.ptr, (int)v.bytes.count) : null;
        }
        finally
        {
            PropVariantClear(ref v);
        }
    }

    public string id, name;
    public override string ToString()
    {
        return name;
    }

    public Device(Endpoint ep)
    {
        ep.Id(out id);
        IStore props = null;
        try
        {
            ep.Store(0, out props);
            name = TextProp(props, "a45c254e-df1c-4efd-8020-67d146a850e0", 14);
            format = ReadFmt(props);
        }
        catch (COMException)
        {
        }
        finally
        {
            Mirror.Free(props);
        }

        if (String.IsNullOrWhiteSpace(name))
            name = "播放设备 " + id.Substring(id.Length - 7, 6);
    }

    public static Devices List()
    {
        return (Devices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("bcde0395-e52f-467c-8e3d-c4579291692e")));
    }

    public static Policy Switch()
    {
        return (Policy)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")));
    }

    public static string DefaultId(int role)
    {
        Devices list = List();
        Endpoint ep = null;
        try
        {
            string id;
            list.Default(0, role, out ep);
            ep.Id(out id);
            return id;
        }
        finally
        {
            Mirror.Free(ep);
            Mirror.Free(list);
        }
    }

    public static List<Device> Find()
    {
        Devices list = List();
        Items it = null;
        try
        {
            list.All(0, 1, out it);
            int n;
            it.Count(out n);
            var result = new List<Device>();
            for (int i = 0; i < n; i++)
            {
                Endpoint e = null;
                try
                {
                    it.Item(i, out e);
                    result.Add(new Device(e));
                }
                catch (COMException)
                {
                }
                finally
                {
                    Mirror.Free(e);
                }
            }

            return result;
        }
        finally
        {
            Mirror.Free(it);
            Mirror.Free(list);
        }
    }

    public object Activate(Guid g)
    {
        Devices list = List();
        Endpoint ep = null;
        try
        {
            object o;
            list.Get(id, out ep);
            ep.Activate(ref g, 23, IntPtr.Zero, out o);
            return o;
        }
        finally
        {
            Mirror.Free(ep);
            Mirror.Free(list);
        }
    }

    public Client Open()
    {
        return (Client)Activate(typeof(Client).GUID);
    }


}

[ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Level
{
    void a();
    void b();
    void c(out uint n);
    void d();
    void SetScalar(float value, ref Guid context);
    void Db(out float db);
    void Scalar(out float x);
    void f();
    void g();
    void h();
    void i();
    void j();
    void Mute(out int mute);
    void Step(out uint s, out uint n);
    void k();
    void l();
    void HW(out uint flags);
}

sealed class Preferences
{
    readonly string path = Path.Combine(Application.StartupPath, "AudioSwitch.settings");
    public string a, b, alternate, priority;
    public void SetOptions(string alt, string direct)
    {
        alternate = alt;
        priority = direct;
        dirty = true;
        Save();
    }

    void ImportLegacy()
    {
        var devices = Path.Combine(Application.StartupPath, "AudioSwitch.devices");
        if (!File.Exists(devices)) return;
        string[] ids = File.ReadAllLines(devices);
        if (ids.Length != 3 || ids[0] == "" || ids[1] == "" || ids.Distinct().Count() != 3) return;
        a = ids[0];
        b = ids[1];
        alternate = ids[2];
        dirty = true;
        int n;
        string volume = Path.Combine(Application.StartupPath, "AudioSwitch.volume");
        if (File.Exists(volume) && int.TryParse(File.ReadAllText(volume), out n) && n >= 0 && n <= 100)
            values[b] = n;
    }
    readonly Dictionary<string, int> values = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    bool dirty;
    public Preferences()
    {
        try
        {
            if (!File.Exists(path))
            {
                ImportLegacy();
                return;
            }
            var lines = File.ReadAllLines(path);
            if (lines.Length < 3 || lines[0] != "DH3")
                return;
            a = lines[1];
            b = lines[2];
            for (int i = 3; i < lines.Length; i++)
            {
                var pair = lines[i].Split('|');
                if (pair.Length == 2 && pair[0] == "alternate") { alternate = pair[1]; continue; }
                if (pair.Length == 2 && pair[0] == "priority") { priority = pair[1]; continue; }
                int n;
                if (pair.Length == 2 && Int32.TryParse(pair[1], out n) && n >= 0 && n <= 100)
                    values[pair[0]] = n;
            }
        }
        catch
        {
        }
    }

    public int Cap(Device d)
    {
        int n;
        if (values.TryGetValue(d.id, out n))
            return n;
        return 25;
    }

    public void Choose(Device first, Device second)
    {
        if (first == null || second == null || first.id == second.id)
            return;
        if (a != first.id || b != second.id)
        {
            a = first.id;
            b = second.id;
            dirty = true;
        }

        Save();
    }

    public void Remember(Device d, int n)
    {
        int prev;
        if (!values.TryGetValue(d.id, out prev) || prev != n)
        {
            values[d.id] = n;
            dirty = true;
        }

        Save();
    }

    public bool Failure { get; private set; }

    public void Save()
    {
        if (!dirty)
            return;
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var lines = new List<string>
            {
                "DH3",
                a ?? "",
                b ?? "",
                "alternate|" + (alternate ?? ""),
                "priority|" + (priority ?? "")
            };
            foreach (var item in values)
                lines.Add(item.Key + "|" + item.Value);
            File.WriteAllLines(temp, lines);
            if (File.Exists(path))
                File.Replace(temp, path, null);
            else
                File.Move(temp, path);
            dirty = Failure = false;
        }
        catch
        {
            Failure = true;
            try
            {
                if (File.Exists(temp))
                    File.Delete(temp);
            }
            catch
            {
            }
        }
    }
}

sealed class Volume : IDisposable
{
    Level endpoint;
    public Volume(Device d)
    {
        endpoint = (Level)d.Activate(typeof(Level).GUID);
    }

    public int Value
    {
        get
        {
            float x;
            endpoint.Scalar(out x);
            return (int)Math.Round(100 * x);
        }

        set
        {
            Guid g = Guid.Empty;
            endpoint.SetScalar(Math.Max(0, Math.Min(100, value)) / 100f, ref g);
        }
    }

    public bool Muted
    {
        get
        {
            int m;
            endpoint.Mute(out m);
            return m != 0;
        }
    }

    public bool Guard(int cap)
    {
        if (Value > cap)
            Value = cap;
        return Value <= cap;
    }

    public void Dispose()
    {
        Mirror.Free(endpoint);
        endpoint = null;
    }
}

// Map Windows speaker bits to stereo. Keep stereo untouched, include centre dialogue,
// LFE and surrounds. A linked peak limiter on the copy preserves stereo balance.
sealed class Fold
{
    readonly float[] l, r;
    readonly int channels;
    readonly float recovery;
    float gain = 1;
    public Fold(int ch, int mask, int rate)
    {
        channels = ch;
        l = new float[ch];
        r = new float[ch];
        recovery = 1f / (rate * .2f);
        if (mask == 0)
            mask = ch == 1 ? 4 : ch == 2 ? 3 : ch == 8 ? 0x63f : ch == 6 ? 63 : (1 << ch) - 1;
        if (ch == 1)
        {
            l[0] = r[0] = 1;
            return;
        }

        int c = 0;
        for (int bit = 1; bit > 0 && c < ch; bit <<= 1)
        {
            if ((mask & bit) == 0)
                continue;
            switch (bit)
            {
                case 1:
                    l[c] = 1;
                    break;
                case 2:
                    r[c] = 1;
                    break;
                case 4:
                    l[c] = r[c] = .70710678f;
                    break;
                case 8:
                    l[c] = r[c] = .25f;
                    break;
                case 16:
                case 64:
                case 512:
                case 4096:
                case 32768:
                    l[c] = .5f;
                    break;
                case 32:
                case 128:
                case 1024:
                case 16384:
                case 131072:
                    r[c] = .5f;
                    break;
                default:
                    l[c] = r[c] = .35f;
                    break;
            }

            c++;
        }

        if (c != ch)
            throw new Exception("无法识别音频声道配置。");
    }

    public void Mix(float[] input, float[] output, int n)
    {
        int k = 0;
        for (int i = 0; i < n; i++)
        {
            float x = 0, y = 0;
            for (int j = 0; j < channels; j++)
            {
                float s = input[k++];
                x += l[j] * s;
                y += r[j] * s;
            }

            float top = Math.Max(Math.Abs(x), Math.Abs(y));
            gain = Math.Min(1f, gain + recovery);
            if (top * gain > .999f)
                gain = .999f / top;
            output[2 * i] = x * gain;
            output[2 * i + 1] = y * gain;
        }
    }
}

sealed class Mirror : IDisposable
{
    readonly Device src, dst;
    readonly Thread worker;
    readonly ManualResetEvent cancel = new ManualResetEvent(false);
    readonly ManualResetEvent launch = new ManualResetEvent(false);
    public volatile bool ready, running;
    public volatile string error;
    public int rate, channels, outChannels;
    public long written, received;
    public volatile int lastPacket;
    readonly bool test;
    public Mirror(Device a, Device b, bool testing)
    {
        if (a.id == b.id)
            throw new Exception("请选择两个不同的播放设备。");
        src = a;
        dst = b;
        test = testing;
        worker = new Thread(Run);
        worker.IsBackground = true;
        worker.Priority = ThreadPriority.AboveNormal;
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
    }

    public void Start()
    {
        launch.Set();
    }

    public void Dispose()
    {
        cancel.Set();
        if (worker.Join(1800))
        {
            cancel.Dispose();
            launch.Dispose();
        }
    }

    public static T Service<T>(Client c)
    {
        Guid g = typeof(T).GUID;
        object o;
        c.Service(ref g, out o);
        return (T)o;
    }

    public static void Free(object o)
    {
        if (o != null && Marshal.IsComObject(o))
            Marshal.ReleaseComObject(o);
    }

    static void Stop(Client c)
    {
        if (c != null)
            try
            {
                c.Stop();
            }
            catch
            {
            }
    }

    void Run()
    {
        Client a = null, b = null;
        Capture input = null;
        Render output = null;
        IntPtr fmt = IntPtr.Zero, other = IntPtr.Zero;
        using (var signal = new AutoResetEvent(false))
        {
            try
            {
                a = src.Open();
                b = dst.Open();
                a.Format(out fmt);
                b.Format(out other);
                rate = Marshal.ReadInt32(fmt, 4);
                channels = Marshal.ReadInt16(fmt, 2);
                int frameBytes = Marshal.ReadInt16(fmt, 12);
                int bCh = Marshal.ReadInt16(other, 2);
                outChannels = Math.Min(bCh, 2);
                bool ext = (ushort)Marshal.ReadInt16(fmt, 0) == 0xfffe;
                int mask = ext ? Marshal.ReadInt32(fmt, 20) : 0;
                if (rate < 8000 || rate > 768000 || channels < 1 || channels > 32 || outChannels < 1 || (ext ? Marshal.ReadInt32(fmt, 24) : Marshal.ReadInt16(fmt, 0)) != 3 || frameBytes != 4 * channels)
                    throw new Exception("主设备未提供支持的 Windows 浮点混音格式。");
                var fold = new Fold(channels, mask, rate);
                // Event-driven WASAPI loopback. The primary path is left to Windows.
                a.Init(0, 0x60000, 1000000, 0, fmt, IntPtr.Zero);
                a.Event(signal.SafeWaitHandle.DangerousGetHandle());
                Marshal.WriteInt16(fmt, 2, (short)outChannels);
                Marshal.WriteInt32(fmt, 8, rate * 4 * outChannels);
                Marshal.WriteInt16(fmt, 12, (short)(4 * outChannels));
                if (ext)
                    Marshal.WriteInt32(fmt, 20, outChannels == 1 ? 4 : 3);
                b.Init(0, 0x88000000, 1000000, 0, fmt, IntPtr.Zero);
                input = Service<Capture>(a);
                output = Service<Render>(b);
                int capacity;
                b.Size(out capacity);
                int maxFrames;
                a.Size(out maxFrames);
                float[] original = new float[channels * maxFrames], buf = new float[2 * maxFrames];
                // No audio is forwarded before the UI verifies the secondary volume.
                b.Start();
                a.Start();
                ready = true;
                if (WaitHandle.WaitAny(new WaitHandle[] { cancel, launch }) == 0)
                    return;
                int n;
                for (int k = 0; k < 64; k++)
                {
                    input.Next(out n);
                    if (n == 0)
                        break;
                    IntPtr old;
                    int flags;
                    input.Get(out old, out n, out flags, IntPtr.Zero, IntPtr.Zero);
                    input.Release(n);
                }

                running = true;
                var wake = new WaitHandle[]
                {
                    cancel,
                    signal
                };
                while (WaitHandle.WaitAny(wake, 200) != 0)
                {
                    input.Next(out n);
                    while (n > 0 && !cancel.WaitOne(0))
                    {
                        IntPtr p;
                        int flags;
                        input.Get(out p, out n, out flags, IntPtr.Zero, IntPtr.Zero);
                        bool silent = (flags & 2) != 0 || test;
                        try
                        {
                            if (!silent)
                                Marshal.Copy(p, original, 0, n * channels);
                        }
                        finally
                        {
                            input.Release(n);
                        }

                        Interlocked.Add(ref received, n);
                        if (!silent)
                        {
                            fold.Mix(original, buf, n);
                            if (outChannels == 1)
                                for (int i = 0; i < n; i++)
                                    buf[i] = (buf[2 * i] + buf[2 * i + 1]) * .5f;
                        }

                        int offset = 0, stall = 0;
                        while (offset < n)
                        {
                            int pad;
                            b.Padding(out pad);
                            int count = Math.Min(n - offset, capacity - pad);
                            if (count <= 0)
                            {
                                if (cancel.WaitOne(2))
                                    return;
                                if (++stall > 400)
                                    throw new Exception("副设备没有消耗音频，请重新连接。");
                                continue;
                            }

                            stall = 0;
                            output.Get(count, out p);
                            try
                            {
                                if (!silent)
                                    Marshal.Copy(buf, offset * outChannels, p, count * outChannels);
                            }
                            finally
                            {
                                output.Release(count, silent ? 2 : 0);
                            }

                            offset += count;
                            Interlocked.Add(ref written, count);
                            lastPacket = Environment.TickCount;
                        }

                        input.Next(out n);
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex.Message + "  (0x" + ex.HResult.ToString("X8") + ")";
            }
            finally
            {
                running = false;
                Stop(a);
                Stop(b);
                Free(input);
                Free(output);
                Free(a);
                Free(b);
                if (fmt != IntPtr.Zero)
                    Marshal.FreeCoTaskMem(fmt);
                if (other != IntPtr.Zero)
                    Marshal.FreeCoTaskMem(other);
            }
        }
    }
}

sealed class OutputRoute
{
    public readonly Device main, copy;
    public OutputRoute(Device a, Device b, string priority)
    {
        if (a == null || b == null || a.id == b.id)
            throw new InvalidOperationException("请选择两个不同的已连接设备。");
        bool preferB = b.id == priority;
        main = preferB ? b : a;
        copy = preferB ? a : b;
    }
}

static class Defaults
{
    public static string[] Read()
    {
        return new[]
        {
            Device.DefaultId(0),
            Device.DefaultId(1)
        };
    }

    public static void Restore(string[] old, string ifCurrent)
    {
        if (old == null)
            return;
        Policy p = null;
        try
        {
            p = Device.Switch();
            for (int i = 0; i < 2; i++)
                try
                {
                    if (old[i] != ifCurrent && Device.DefaultId(i) == ifCurrent)
                        p.SetDefaultEndpoint(old[i], i);
                }
                catch
                {
                }
        }
        catch
        {
        }
        finally
        {
            Mirror.Free(p);
        }
    }

    public static string[] Set(Device d)
    {
        var old = Read();
        if (old.All(id => id == d.id))
            return old;
        var p = Device.Switch();
        try
        {
            for (int i = 0; i < 2; i++)
                if (Device.DefaultId(i) != d.id)
                    p.SetDefaultEndpoint(d.id, i);
            for (int i = 0; i < 12; i++)
            {
                if (Read().All(id => id == d.id))
                    return old;
                Thread.Sleep(25);
            }

            throw new Exception("切换失败，请按 Win + Ctrl + V 选择直出设备。");
        }
        catch
        {
            Restore(old, d.id);
            throw;
        }
        finally
        {
            Mirror.Free(p);
        }
    }
}

partial class AudioPanel : Form
{
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr h, int mode);
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr h);
    readonly Color ink = Color.FromArgb(20, 44, 61), accent = Color.FromArgb(0, 103, 100), muted = Color.FromArgb(68, 91, 107), light = Color.FromArgb(234, 242, 245);
    readonly Preferences prefs = new Preferences();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly Stopwatch meter = new Stopwatch();
    readonly ToolTip tips = new ToolTip();
    readonly ComboBox[] pick = new ComboBox[2];
    readonly Label[] tags = new Label[2], fmt = new Label[2], flow = new Label[2];
    Label title, status, copyTitle, percent, note, traffic;
    TrackBar volume;
    Button dual, only, optic, refresh;
    List<Device> all = new List<Device>();
    string[] wanted = new string[2];
    string fingerprint, notice = "", previousStatus = "";
    string[] restore;
    OutputRoute route;
    Volume level;
    Mirror mirror;
    bool drawing, sliding, busy, playing;
    int cap, checks, ticks, polls;
    long priorFrames;
    public static bool TestSilence;
    Label LabelAt(string t, int x, int y, int w, int h, float size, bool bold = false)
    {
        var l = new Label
        {
            Text = t,
            Bounds = new Rectangle(x, y, w, h),
            AutoEllipsis = true,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = bold ? ink : muted
        };
        Controls.Add(l);
        return l;
    }

    Button ActionAt(string text, int x, int y, int w, int h, bool main, Action fn)
    {
        var b = new Button
        {
            Text = text,
            Bounds = new Rectangle(x, y, w, h),
            FlatStyle = FlatStyle.Flat,
            BackColor = main ? accent : light,
            ForeColor = main ? Color.White : ink,
            Cursor = Cursors.Hand,
            Font = new Font("Microsoft YaHei UI", 10, FontStyle.Bold)
        };
        b.FlatAppearance.BorderSize = 0;
        b.Click += delegate
        {
            fn();
        };
        Controls.Add(b);
        return b;
    }

    Button options;
    void EditOptions()
    {
        if (mirror != null) return;
        Reload(true);
        using (var dialog = new Form
        {
            Text = "输出设置",
            Font = Font, FormBorderStyle = FormBorderStyle.FixedDialog, AutoScaleMode = AutoScaleMode.None,
            ClientSize = new Size(515, 241), StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false, MinimizeBox = false
        })
        {
            string[] captions = { "优先直出设备", "备用输出" };
            string[] ids = { prefs.priority, prefs.alternate };
            var boxes = new ComboBox[2];
            for (int i = 0; i < boxes.Length; i++)
            {
                int y = 20 + i * 65;
                dialog.Controls.Add(new Label { Text = captions[i], Bounds = new Rectangle(16, y + 3, 108, 27) });
                var box = boxes[i] = new ComboBox
                {
                    AccessibleName = captions[i], DropDownStyle = ComboBoxStyle.DropDownList,
                    Bounds = new Rectangle(128, y, 367, 32)
                };
                box.Items.Add(i == 0 ? "默认由 A 直出" : "不使用");
                box.SelectedIndex = 0;
                foreach (var item in all)
                {
                    int pos = box.Items.Add(item);
                    if (item.id == ids[i]) box.SelectedIndex = pos;
                }
                if (box.SelectedIndex == 0 && !String.IsNullOrEmpty(ids[i]))
                    box.SelectedIndex = box.Items.Add("已离线（保留原选择）");
                dialog.Controls.Add(box);
            }
            dialog.Controls.Add(new Label { Text = "优先设备选在 B 时也会直接播放。备用输出可用于一键切回音箱。", Bounds = new Rectangle(16, 137, 480, 48) });
            var save = new Button { Text = "保存", Bounds = new Rectangle(385, 187, 110, 36), DialogResult = DialogResult.OK };
            dialog.Controls.Add(save);
            dialog.AcceptButton = save;
            using (var g = CreateGraphics()) dialog.Scale(new SizeF(g.DpiX / 96f, g.DpiY / 96f));
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            for (int i = 0; i < boxes.Length; i++)
            {
                Device picked = boxes[i].SelectedItem as Device;
                if (picked != null) ids[i] = picked.id;
                else if (boxes[i].SelectedIndex == 0) ids[i] = "";
            }
            prefs.SetOptions(ids[1], ids[0]);
            notice = "";
            PaintState();
        }
    }

    AudioPanel(bool quick)
    {
        AutoScaleMode = AutoScaleMode.None;
        Font = new Font("Microsoft YaHei UI", 9);
        Text = "双耳机  ·  Audio Switch 3";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor = Color.White;
        DoubleBuffered = true;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(554, 544);
        title = LabelAt("双耳机输出", 22, 13, 278, 38, 16, true);
        status = LabelAt("", 23, 53, 512, 29, 9.4f);
        options = ActionAt("输出设置", 310, 19, 105, 33, false, EditOptions);
        refresh = ActionAt("刷新设备", 425, 19, 105, 33, false, delegate
        {
            Reload(true);
        });
        for (int i = 0; i < 2; i++)
        {
            int y = 94 + i * 104;
            int which = i;
            tags[i] = LabelAt((i == 0 ? "A" : "B"), 24, y, 43, 36, 13, true);
            tags[i].BackColor = light;
            tags[i].ForeColor = accent;
            tags[i].TextAlign = ContentAlignment.MiddleCenter;
            var box = pick[i] = new ComboBox
            {
                Bounds = new Rectangle(78, y + 5, 452, 32),
                Font = new Font("Microsoft YaHei UI", 11),
                DropDownStyle = ComboBoxStyle.DropDownList,
                AccessibleName = "设备 " + tags[i].Text,
                MaxDropDownItems = 10,
                IntegralHeight = true
            };
            box.SelectionChangeCommitted += delegate
            {
                Picked(which);
            };
            Controls.Add(box);
            flow[i] = LabelAt("", 21, y + 40, 52, 28, 9.2f, true);
            flow[i].TextAlign = ContentAlignment.MiddleCenter;
            fmt[i] = LabelAt("", 76, y + 40, 456, 28, 9.6f);
        }

        traffic = LabelAt("", 23, 280, 512, 26, 9.3f);
        var separator = LabelAt("", 24, 315, 506, 1, 8);
        separator.BackColor = light;
        copyTitle = LabelAt("副设备音量", 23, 327, 353, 31, 10.3f, true);
        percent = LabelAt("", 384, 327, 146, 31, 10.5f, true);
        percent.ForeColor = accent;
        percent.TextAlign = ContentAlignment.MiddleRight;
        volume = new TrackBar
        {
            Location = new Point(14, 363),
            Width = 527,
            Maximum = 100,
            SmallChange = 1,
            LargeChange = 5,
            TickFrequency = 10,
            BackColor = Color.White,
            Enabled = false,
            AccessibleName = "副设备音量"
        };
        Controls.Add(volume);
        volume.Scroll += delegate
        {
            ChangeLevel();
        };
        volume.MouseDown += delegate
        {
            sliding = true;
        };
        volume.MouseCaptureChanged += delegate
        {
            sliding = false;
        };
        volume.MouseUp += delegate
        {
            sliding = false;
        };
        note = LabelAt("", 23, 407, 510, 52, 9.2f);
        optic = ActionAt("备用输出", 24, 472, 132, 46, false, delegate
        {
            Single(true);
        });
        only = ActionAt("仅主设备", 166, 472, 160, 46, false, delegate
        {
            Single(false);
        });
        dual = ActionAt("开启双耳机", 336, 472, 194, 46, true, delegate
        {
            if (mirror != null)
            {
                End(false);
                notice = "已停止转播，可以重新选择 A 和 B。";
                Reload(true);
            }
            else
                Begin();
        });
        using (var g = CreateGraphics())
        {
            float scale = g.DpiX / 96f;
            if (scale != 1f)
                Scale(new SizeF(scale, scale));
        }

        timer.Interval = 250;
        timer.Tick += delegate
        {
            UpdateState();
        };
        wanted[0] = prefs.a;
        wanted[1] = prefs.b;
        Shown += delegate
        {
            Reload(true);
            if (quick && dual.Enabled && Choice(0) != null && Choice(1) != null && Choice(0).id == prefs.a && Choice(1).id == prefs.b)
                Begin();
            timer.Start();
        };
        FormClosing += delegate
        {
            timer.Stop();
            End(!playing);
            prefs.Save();
        };
        FormClosed += delegate
        {
            timer.Dispose();
            tips.Dispose();
        };
    }

    Device Choice(int i)
    {
        return pick[i].SelectedItem as Device;
    }

    static string Signature(List<Device> dev)
    {
        return String.Join("\n", dev.Select(d => d.id + d.name + d.Caption));
    }

    void Reload(bool force)
    {
        if (drawing || busy || pick.Any(x => x.DroppedDown))
            return;
        drawing = true;
        try
        {
            var list = Device.Find().OrderBy(d => d.Call ? 1 : 0).ThenBy(d => d.name).ToList();
            string sig = Signature(list);
            if (!force && sig == fingerprint)
                return;
            fingerprint = sig;
            all = list;
            for (int i = 0; i < 2; i++)
            {
                Device d = all.FirstOrDefault(x => x.id == wanted[i]);
                var box = pick[i];
                box.BeginUpdate();
                try
                {
                    box.Items.Clear();
                    box.Items.Add(String.IsNullOrEmpty(wanted[i]) ? "请选择播放设备" : "上次设备未连接，请重新选择");
                    foreach (var item in all)
                        box.Items.Add(item);
                    box.SelectedIndex = d == null ? 0 : all.IndexOf(d) + 1;
                }
                finally
                {
                    box.EndUpdate();
                }
            }

            if (mirror != null && (Choice(0) == null || Choice(1) == null))
            {
                End(!playing);
                notice = "设备已断开。重新连接后再开启双耳机。";
            }

            PaintState();
        }
        catch (Exception ex)
        {
            notice = ex.Message;
            note.Text = notice;
        }
        finally
        {
            drawing = false;
        }
    }

    void Picked(int i)
    {
        if (drawing || mirror != null)
            return;
        notice = "";
        var now = Choice(i);
        var old = wanted[i];
        wanted[i] = now == null ? null : now.id;
        if (now != null && now.id == wanted[1 - i])
        {
            wanted[1 - i] = old;
            var other = all.FirstOrDefault(d => d.id == old);
            pick[1 - i].SelectedIndex = other == null ? 0 : all.IndexOf(other) + 1;
        }

        prefs.Choose(Choice(0), Choice(1));
        PaintState();
    }

    void PaintState()
    {
        var a = Choice(0);
        var b = Choice(1);
        var sel = a != null && b != null && a.id != b.id ? new OutputRoute(a, b, prefs.priority) : null;
        var primary = sel == null ? a : sel.main;
        var secondary = sel == null ? null : sel.copy;
        for (int i = 0; i < 2; i++)
        {
            var d = Choice(i);
            bool main = d != null && d == primary;
            tags[i].ForeColor = main ? Color.White : accent;
            tags[i].BackColor = main ? accent : light;
            flow[i].Text = d == null ? "" : main ? "直出" : "转播";
            flow[i].ForeColor = main ? accent : muted;
            fmt[i].Text = d == null ? "等待设备连接" : d.Caption;
            tips.SetToolTip(pick[i], d == null ? "选择已连接的播放设备" : d.name);
            tips.SetToolTip(fmt[i], "Windows 共享模式设备格式，码率按每秒字节数计算。");
            pick[i].Enabled = mirror == null;
        }

        only.Text = primary == null ? "仅主设备" : "仅 " + (primary == a ? "A" : "B");
        only.Enabled = primary != null;
        optic.Enabled = all.Any(x => x.id == prefs.alternate);
        options.Enabled = mirror == null;
        dual.Enabled = sel != null || mirror != null;
        dual.Text = mirror == null ? "开启双耳机" : playing ? "停止并更换设备" : "取消连接";
        title.Text = mirror == null ? "双耳机输出" : playing ? "双耳机已开启" : "正在连接两副耳机";
        copyTitle.Text = secondary == null ? "副设备音量" : (secondary == a ? "A" : "B") + "  ·  " + secondary.name;
        volume.Enabled = playing;
        if (mirror == null)
        {
            percent.Text = secondary == null ? "—" : "启动上限 " + prefs.Cap(secondary) + "%";
            volume.Value = secondary == null ? 0 : prefs.Cap(secondary);
            traffic.Text = "Windows 设备格式与标称码率   ·   无线链路码率未报告";
        }
        else if (!playing)
            traffic.Text = "检查副设备音量，启动时只降低、不调高。";
        if (prefs.Failure)
            note.Text = "无法保存配置，请确认程序目录可写。";
        else if (notice != "")
            note.Text = notice;
        else if (sel == null)
            note.Text = "请分别选择两台已连接的设备。已保存的设备离线时不会自动改用音箱。";
        else if (primary.Call || secondary.Call)
            note.Text = "当前选择了免提通话通道，建议选择对应的立体声耳机。";
        else if (playing)
            note.Text = "最小化后继续播放。关闭窗口会停止转播，保留直出设备。";
        else
            note.Text = (primary == b ? "B 优先直出，A 接收音频副本。" : "A 直接播放，B 接收音频副本。") + "副设备按各自记录的音量启动，不会自动调高。";
        ShowDefault();
    }

    void ShowDefault()
    {
        try
        {
            string id = Device.DefaultId(0);
            Device active = all.FirstOrDefault(d => d.id == id);
            string s = "当前输出   " + (active == null ? "系统默认设备" : active.name);
            if (previousStatus != s)
            {
                status.Text = s;
                previousStatus = s;
            }
        }
        catch
        {
            status.Text = "当前没有默认输出设备";
            previousStatus = "";
        }
    }

    void DisplayVolume()
    {
        if (!playing || sliding || level == null)
            return;
        int current = level.Value;
        volume.Value = current;
        percent.Text = current + "%" + (level.Muted ? "  ·  静音" : "");
        prefs.Remember(route.copy, current);
        if (prefs.Failure)
            note.Text = "音量已调整，设置文件写入失败。";
    }

    void ChangeLevel()
    {
        if (level == null || !playing)
            return;
        try
        {
            level.Value = volume.Value;
            percent.Text = volume.Value + "%";
            prefs.Remember(route.copy, volume.Value);
        }
        catch (Exception ex)
        {
            Fail(ex.Message);
        }
    }

    void Single(bool optical)
    {
        try
        {
            Device d = optical ? all.Single(x => x.id == prefs.alternate) : (route != null ? route.main : (Choice(0) != null && Choice(1) != null && Choice(1).id == prefs.priority ? Choice(1) : Choice(0)));
            if (d == null)
                return;
            Defaults.Set(d);
            End(false);
            Close();
        }
        catch (Exception ex)
        {
            notice = "切换失败  " + ex.Message;
            PaintState();
        }
    }

    void Begin()
    {
        if (mirror != null)
            return;
        try
        {
            Reload(true);
            route = new OutputRoute(Choice(0), Choice(1), prefs.priority);
            if (route.main.Call || route.copy.Call)
                throw new Exception("请选择耳机的立体声输出，免提通道会影响播放。");
            level = new Volume(route.copy);
            cap = Math.Min(prefs.Cap(route.copy), level.Value);
            checks = 0;
            ticks = 0;
            notice = "";
            level.Guard(cap);
            mirror = new Mirror(route.main, route.copy, TestSilence);
            PaintState();
        }
        catch (Exception ex)
        {
            Fail(ex.Message);
        }
    }

    void End(bool undo)
    {
        bool ok = mirror != null && mirror.error == null;
        if (mirror != null)
        {
            mirror.Dispose();
            mirror = null;
        }

        if (level != null)
        {
            try
            {
                if (ok && playing && !sliding)
                    prefs.Remember(route.copy, level.Value);
            }
            catch
            {
            }

            level.Dispose();
            level = null;
        }

        if (!TestSilence && undo && route != null && restore != null)
            Defaults.Restore(restore, route.main.id);
        restore = null;
        route = null;
        sliding = playing = false;
        meter.Reset();
        priorFrames = 0;
    }

    void Fail(string reason)
    {
        End(!playing);
        notice = "未能继续转播  ·  " + reason;
        PaintState();
        fingerprint = null;
    }

    void UpdateState()
    {
        if (busy || IsDisposed)
            return;
        try
        {
            if (++polls % 8 == 0)
            {
                Reload(false);
                ShowDefault();
            }

            if (mirror == null)
                return;
            busy = true;
            if (mirror.error != null)
                throw new Exception(mirror.error);
            if (!playing)
            {
                if (++ticks > 40)
                    throw new Exception("音频启动超时，请检查耳机连接和音量。");
                if (!mirror.ready)
                    return;
                if (restore == null)
                {
                    cap = Math.Min(cap, level.Value);
                    checks = level.Guard(cap) ? checks + 1 : 0;
                    if (checks < 3)
                        return;
                    restore = TestSilence ? Defaults.Read() : Defaults.Set(route.main);
                    if (!level.Guard(cap))
                        throw new Exception("无法确认副设备音量。");
                    mirror.Start();
                    return;
                }

                if (!mirror.running)
                    return;
                playing = true;
                prefs.Choose(Choice(0), Choice(1));
                meter.Restart();
                priorFrames = Interlocked.Read(ref mirror.written);
                PaintState();
                traffic.Text = "转播已就绪   ·   无线编码及空口码率未报告";
            }

            if (!TestSilence && polls % 2 == 0 && Defaults.Read().Any(id => id != route.main.id))
            {
                End(false);
                Close();
                return;
            }

            DisplayVolume();
            long elapsed = meter.ElapsedMilliseconds;
            if (elapsed >= 1000)
            {
                long total = Interlocked.Read(ref mirror.written);
                double k = (total - priorFrames) * 32.0 * mirror.outChannels / elapsed;
                priorFrames = total;
                meter.Restart();
                traffic.Text = (k > 0 ? "软件转播 Float32  " + k.ToString("N0", CultureInfo.InvariantCulture) + " kb/s" : "等待音频数据") + "   ·   无线链路码率未报告";
            }
        }
        catch (Exception ex)
        {
            Fail(ex.Message);
        }
        finally
        {
            busy = false;
        }
    }

    [STAThread]
    static void Main(string[] args)
    {
        TestSilence = false;
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool first;
        using (var mutex = new Mutex(true, @"Local\DualHeadphones_Public_AudioSwitch", out first))
        {
            if (!first)
            {
                var me = Process.GetCurrentProcess();
                foreach (var p in Process.GetProcessesByName(me.ProcessName))
                    if (p.Id != me.Id && p.MainWindowHandle != IntPtr.Zero)
                    {
                        ShowWindow(p.MainWindowHandle, 9);
                        SetForegroundWindow(p.MainWindowHandle);
                        break;
                    }

                return;
            }

            using (var f = new AudioPanel(args.Contains("/dual")))
            {
                if (args.Contains("/check"))
                {
                    f.Reload(true);
                    if (f.status.Text.Length == 0)
                        Environment.ExitCode = 1;
                    return;
                }

                Application.Run(f);
            }
        }
    }
}
