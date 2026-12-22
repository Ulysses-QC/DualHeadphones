using System;
using System.Threading;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Diagnostics;
using System.Linq;
using System.IO;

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
    void Store(int mode, out IntPtr store);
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

class Device
{
    public string id, name;
    public override string ToString()
    {
        return name;
    }

    public Device(Endpoint ep)
    {
        ep.Id(out id);
        using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\" + id.Substring(id.LastIndexOf('{')) + @"\Properties"))
        {
            if (k != null)
                name = Convert.ToString(k.GetValue("{a45c254e-df1c-4efd-8020-67d146a850e0},2")) + " · " + Convert.ToString(k.GetValue("{b3f8fa53-0004-438e-9003-51a46e139bfc},6"));
            else
                name = id;
        }
    }

    public static Devices List()
    {
        return (Devices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("bcde0395-e52f-467c-8e3d-c4579291692e")));
    }

    public static Policy Switch()
    {
        return (Policy)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")));
    }

    public static Device Current(int role)
    {
        Endpoint e;
        List().Default(0, role, out e);
        return new Device(e);
    }

    public static List<Device> Find()
    {
        Items it;
        List().All(0, 1, out it);
        int n;
        it.Count(out n);
        var result = new List<Device>();
        for (int i = 0; i < n; i++)
        {
            Endpoint e;
            it.Item(i, out e);
            result.Add(new Device(e));
        }

        return result;
    }

    public Client Open()
    {
        Endpoint e;
        List().Get(id, out e);
        object o;
        Guid g = typeof(Client).GUID;
        e.Activate(ref g, 23, IntPtr.Zero, out o);
        return (Client)o;
    }

    public static string[] roles = new string[3];
    public bool Primary
    {
        get
        {
            return id == roles[0];
        }
    }

    public bool Alternate
    {
        get
        {
            return id == roles[2];
        }
    }

    public bool Secondary
    {
        get
        {
            return id == roles[1];
        }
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

sealed class SecondaryVolume : IDisposable
{
    Level endpoint;
    public static readonly string PathName = System.IO.Path.Combine(Application.StartupPath, "AudioSwitch.volume");
    public static int ReadSaved()
    {
        int n;
        try
        {
            if (Int32.TryParse(System.IO.File.ReadAllText(PathName), out n) && n >= 0 && n <= 100)
                return n;
        }
        catch
        {
        }

        return 25;
    }

    public static void Save(int n)
    {
        if (n < 0 || n > 100)
            throw new ArgumentOutOfRangeException();
        string tmp = PathName + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            System.IO.File.WriteAllText(tmp, n.ToString());
            if (System.IO.File.Exists(PathName))
                System.IO.File.Replace(tmp, PathName, null);
            else
                System.IO.File.Move(tmp, PathName);
        }
        finally
        {
            if (System.IO.File.Exists(tmp))
                System.IO.File.Delete(tmp);
        }
    }

    public SecondaryVolume(Device d)
    {
        if (!d.Secondary)
            throw new Exception("无法确认副耳机音频设备。");
        Endpoint ep;
        Device.List().Get(d.id, out ep);
        Guid g = typeof(Level).GUID;
        object o;
        ep.Activate(ref g, 23, IntPtr.Zero, out o);
        endpoint = (Level)o;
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
            mask = ch == 2 ? 3 : ch == 8 ? 0x63f : ch == 6 ? 63 : 0;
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

class Mirror : IDisposable
{
    [DllImport("winmm.dll")]
    static extern uint timeBeginPeriod(uint n);
    [DllImport("winmm.dll")]
    static extern uint timeEndPeriod(uint n);
    readonly Device src, dst;
    readonly Thread worker;
    readonly ManualResetEvent cancel = new ManualResetEvent(false);
    public volatile bool ready, active;
    public volatile string error;
    public volatile int delay;
    public int rate, frameBytes, capacity, channels;
    public volatile bool running;
    public long written;
    public volatile int lastPacket;
    readonly bool test;
    public Mirror(Device a, Device b, int ms, bool testing)
    {
        if (a.id == b.id || !(a.Primary && b.Secondary || a.Secondary && b.Primary))
            throw new Exception("无法识别两副耳机。");
        src = a;
        dst = b;
        delay = ms;
        test = testing;
        worker = new Thread(Run);
        worker.IsBackground = true;
        worker.Priority = ThreadPriority.AboveNormal;
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
    }

    public void Dispose()
    {
        cancel.Set();
        if (worker.Join(1500))
            cancel.Dispose();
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
        if (o != null)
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
        bool clock = false;
        try
        {
            a = src.Open();
            b = dst.Open();
            a.Format(out fmt);
            rate = Marshal.ReadInt32(fmt, 4);
            frameBytes = Marshal.ReadInt16(fmt, 12);
            b.Format(out other);
            channels = Marshal.ReadInt16(fmt, 2);
            bool ext = (ushort)Marshal.ReadInt16(fmt, 0) == 0xfffe;
            int mask = ext ? Marshal.ReadInt32(fmt, 20) : 0;
            if ((src.Secondary ? channels : Marshal.ReadInt16(other, 2)) != 2)
                throw new Exception("副耳机不在立体声模式，请退出使用蓝牙麦克风的程序。");
            if ((ext ? Marshal.ReadInt32(fmt, 24) : Marshal.ReadInt16(fmt, 0)) != 3 || frameBytes != 4 * channels)
                throw new Exception("需要 Windows 浮点混音格式。");
            var fold = new Fold(channels, mask, rate);
            a.Init(0, 0x20000, 1500000, 0, fmt, IntPtr.Zero);
            // The capture client owns its copy of the original format. Render two float channels.
            Marshal.WriteInt16(fmt, 2, 2);
            Marshal.WriteInt32(fmt, 8, rate * 8);
            Marshal.WriteInt16(fmt, 12, 8);
            if (ext)
                Marshal.WriteInt32(fmt, 20, 3);
            b.Init(0, 0x88000000, src.Primary ? 1500000 : 5500000, 0, fmt, IntPtr.Zero);
            input = Service<Capture>(a);
            output = Service<Render>(b);
            b.Size(out capacity);
            float[] original = new float[channels * rate], buf = new float[2 * rate];
            // Start the destination with silence so Bluetooth volume negotiation precedes copying.
            IntPtr pre;
            int warm = Math.Min(capacity, rate / 20);
            output.Get(warm, out pre);
            output.Release(warm, 2);
            b.Start();
            ready = true;
            while (!active)
                if (cancel.WaitOne(10))
                    return;
            clock = timeBeginPeriod(1) == 0;
            a.Start();
            running = true;
            int priorDelay = -1;
            while (!cancel.WaitOne(4))
            {
                int n;
                input.Next(out n);
                while (n > 0 && !cancel.WaitOne(0))
                {
                    IntPtr p;
                    int flags;
                    input.Get(out p, out n, out flags, IntPtr.Zero, IntPtr.Zero);
                    bool silence = (flags & 2) != 0 || test;
                    try
                    {
                        if (!silence)
                            Marshal.Copy(p, original, 0, n * channels);
                    }
                    finally
                    {
                        input.Release(n);
                    }

                    if (!silence)
                        fold.Mix(original, buf, n);
                    int pad;
                    b.Padding(out pad);
                    int ms = delay;
                    int target = Math.Min((ms + 25) * rate / 1000, capacity - n);
                    if (priorDelay != ms || pad == 0 || pad < target - rate / 25)
                    {
                        int add = Math.Min(target - pad, capacity - pad - n);
                        if (add > 0)
                        {
                            output.Get(add, out p);
                            output.Release(add, 2);
                            pad += add;
                        }

                        priorDelay = ms;
                    }

                    if (pad + n <= capacity && pad <= target + rate / 22)
                    {
                        output.Get(n, out p);
                        if (!silence)
                            Marshal.Copy(buf, 0, p, n * 2);
                        output.Release(n, silence ? 2 : 0);
                        Interlocked.Add(ref written, n);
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
            if (clock)
                timeEndPeriod(1);
        }
    }
}

class AudioPanel : Form
{
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr h, int mode);
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr h);
    readonly Color navy = Color.FromArgb(28, 44, 65), teal = Color.FromArgb(0, 105, 100), muted = Color.FromArgb(73, 92, 112);
    Button dual, primary, alternate, setup;
    static readonly string config = Path.Combine(Application.StartupPath, "AudioSwitch.devices");
    bool Configure()
    {
        try
        {
            var devices = Device.Find();
            using (var dialog = new Form
            {
                Text = "选择输出设备",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                ClientSize = new Size(500, 245),
                MaximizeBox = false,
                MinimizeBox = false,
                Font = Font,
                AutoScaleMode = AutoScaleMode.None
            }

            )
            {
                var choices = new ComboBox[3];
                string[] labels =
                {
                    "主耳机",
                    "副耳机",
                    "备用输出"
                };
                for (int i = 0; i < 3; i++)
                {
                    var box = choices[i] = new ComboBox
                    {
                        DropDownStyle = ComboBoxStyle.DropDownList,
                        Location = new Point(112, 20 + 52 * i),
                        Width = 366,
                        AccessibleName = labels[i]
                    };
                    box.Items.Add(i == 2 ? "不使用" : "请选择设备");
                    box.SelectedIndex = 0;
                    foreach (var d in devices)
                    {
                        int index = box.Items.Add(d);
                        if (d.id == Device.roles[i])
                            box.SelectedIndex = index;
                    }

                    dialog.Controls.Add(new Label { Text = labels[i], Bounds = new Rectangle(18, 21 + 52 * i, 90, 26) });
                    dialog.Controls.Add(box);
                }

                dialog.Controls.Add(new Label { Text = "副耳机请选择立体声播放设备，避免使用免提通话模式。", Bounds = new Rectangle(18, 162, 465, 29) });
                var ok = new Button
                {
                    Text = "保存",
                    Bounds = new Rectangle(368, 199, 110, 33)
                };
                dialog.Controls.Add(ok);
                dialog.AcceptButton = ok;
                ok.Click += delegate
                {
                    var ids = choices.Select(box => box.SelectedItem is Device ? ((Device)box.SelectedItem).id : "").ToArray();
                    if (ids[0] == "" || ids[1] == "" || ids.Distinct().Count() != 3)
                    {
                        MessageBox.Show(dialog, "请为两副耳机选择不同的输出，备用输出可以留空。");
                        return;
                    }

                    try
                    {
                        if (Device.roles[1] != ids[1])
                        {
                            SecondaryVolume.Save(25);
                            saved = 25;
                            DisplayLevel(saved);
                        }

                        File.WriteAllLines(config, ids);
                        Device.roles = ids;
                        message = "";
                        dialog.DialogResult = DialogResult.OK;
                    }
                    catch
                    {
                        MessageBox.Show(dialog, "无法保存设置，请将程序放在可写目录中。");
                    }
                };
                using (var g = CreateGraphics())
                {
                    float scale = g.DpiX / 96f;
                    dialog.Scale(new SizeF(scale, scale));
                }

                return dialog.ShowDialog(this) == DialogResult.OK;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message);
            return false;
        }
    }

    Label title, status, info, delta;
    TrackBar slide, lag;
    CheckBox sync;
    Label lagText;
    SecondaryVolume volume;
    int saved = SecondaryVolume.ReadSaved(), cap, good;
    bool moving, updating, saveFailed;
    void DisplayLevel(int n)
    {
        updating = true;
        slide.Value = n;
        updating = false;
        delta.Text = n + "%" + (volume != null && volume.Muted ? "  ·  静音" : "");
    }

    void Remember(int n)
    {
        if (n == saved && !saveFailed)
            return;
        try
        {
            SecondaryVolume.Save(n);
            saved = n;
            saveFailed = false;
        }
        catch
        {
            saveFailed = true;
        }
    }

    void Observe()
    {
        if (volume == null || !playing || moving)
            return;
        int actual = volume.Value;
        DisplayLevel(actual);
        Remember(actual);
    }

    void ChangeLevel()
    {
        if (updating || volume == null || !playing)
            return;
        try
        {
            volume.Value = slide.Value;
            delta.Text = slide.Value + "%";
            Remember(slide.Value);
        }
        catch (Exception ex)
        {
            EndMirror();
            message = ex.Message;
            RefreshState();
        }
    }

    void Delay()
    {
        int ms = lag.Value * 10;
        lagText.Text = "主耳机额外延迟    " + ms + " ms";
        if (mirror != null && sync.Checked)
            mirror.delay = ms;
    }

    Mirror mirror;
    Device source, dest;
    string message = "";
    bool playing = false;
    int ticks = 0;
    System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    static Device Match(Func<Device, bool> f, string label)
    {
        var a = Device.Find().Where(f).ToList();
        if (a.Count == 0)
            throw new Exception("未连接" + label + "，请检查连接后重试。");
        if (a.Count > 1)
            throw new Exception("检测到多个" + label + "，请只保留一台连接。");
        return a[0];
    }

    static void SelectOutput(Device d)
    {
        var old = new[]
        {
            Device.Current(0),
            Device.Current(1)
        };
        if (old.All(o => o.id == d.id))
            return;
        var p = Device.Switch();
        try
        {
            for (int i = 0; i < 2; i++)
                if (Device.Current(i).id != d.id)
                    p.SetDefaultEndpoint(d.id, i);
            for (int i = 0; i < 10; i++)
            {
                if (Device.Current(0).id == d.id && Device.Current(1).id == d.id)
                    return;
                Thread.Sleep(35);
            }

            throw new Exception("系统没有切换输出，请按 Win + Ctrl + V 手动选择。");
        }
        catch
        {
            for (int i = 0; i < 2; i++)
                try
                {
                    if (Device.Current(i).id == d.id && old[i].id != d.id)
                        p.SetDefaultEndpoint(old[i].id, i);
                }
                catch
                {
                }

            throw;
        }
        finally
        {
            Mirror.Free(p);
        }
    }

    Label TextAt(string t, int x, int y, int w, int h, float size, bool bold)
    {
        var l = new Label
        {
            Text = t,
            Location = new Point(x, y),
            Size = new Size(w, h),
            Font = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = bold ? navy : muted,
            TextAlign = ContentAlignment.MiddleLeft
        };
        Controls.Add(l);
        return l;
    }

    Button Mode(string t, int x, int w, bool primary, Action click)
    {
        var b = new Button
        {
            Text = t,
            Location = new Point(x, 105),
            Size = new Size(w, 50),
            BackColor = primary ? teal : Color.FromArgb(231, 239, 245),
            ForeColor = primary ? Color.White : navy,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Font = new Font("Microsoft YaHei UI", 10, FontStyle.Bold)
        };
        b.FlatAppearance.BorderSize = 0;
        b.Click += delegate
        {
            click();
        };
        Controls.Add(b);
        return b;
    }

    AudioPanel(bool quick)
    {
        AutoScaleMode = AutoScaleMode.None;
        Text = "双耳机输出  ·  Audio Switch 2";
        Font = new Font("Microsoft YaHei UI", 9);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Color.White;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(500, 394);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        title = TextAt("选择播放设备", 22, 13, 338, 40, 14, true);
        setup = new Button
        {
            Text = "设备设置",
            Bounds = new Rectangle(363, 15, 112, 34),
            FlatStyle = FlatStyle.Flat,
            ForeColor = teal
        };
        setup.Click += delegate
        {
            Configure();
            RefreshState();
        };
        Controls.Add(setup);
        try
        {
            var ids = File.ReadAllLines(config);
            if (ids.Length == 3 && ids[0] != "" && ids[1] != "" && ids.Distinct().Count() == 3)
                Device.roles = ids;
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        status = TextAt("", 23, 53, 459, 44, 9.5f, false);
        alternate = Mode("备用输出", 24, 134, false, delegate
        {
            Single(false);
        });
        primary = Mode("仅主耳机", 168, 134, false, delegate
        {
            Single(true);
        });
        dual = Mode("双耳机", 312, 164, true, StartDual);
        TextAt("副耳机音量", 23, 171, 220, 28, 10, true);
        delta = TextAt("", 290, 171, 186, 28, 10, true);
        delta.TextAlign = ContentAlignment.MiddleRight;
        delta.ForeColor = teal;
        slide = new TrackBar
        {
            Location = new Point(15, 204),
            Width = 470,
            Minimum = 0,
            Maximum = 100,
            SmallChange = 1,
            LargeChange = 5,
            TickFrequency = 10,
            Value = saved,
            BackColor = Color.White,
            Enabled = false,
            AccessibleName = "副耳机音量"
        };
        Controls.Add(slide);
        slide.ValueChanged += delegate
        {
            ChangeLevel();
        };
        DisplayLevel(saved);
        slide.MouseDown += delegate
        {
            moving = true;
        };
        slide.MouseCaptureChanged += delegate
        {
            moving = false;
        };
        slide.MouseUp += delegate
        {
            moving = false;
        };
        TextAt("启动时只调低音量。双耳机使用中会记住副耳机的音量。", 23, 246, 455, 26, 9, false);
        sync = new CheckBox
        {
            Text = "同步优先（副耳机直出，可延迟主耳机）",
            Location = new Point(26, 282),
            Size = new Size(450, 29),
            ForeColor = navy,
            AutoSize = false
        };
        Controls.Add(sync);
        lagText = TextAt("", 23, 315, 430, 24, 9, true);
        lag = new TrackBar
        {
            Location = new Point(15, 342),
            Width = 470,
            Minimum = 0,
            Maximum = 30,
            TickFrequency = 5,
            LargeChange = 5,
            BackColor = Color.White,
            AccessibleName = "主耳机额外延迟"
        };
        Controls.Add(lag);
        lag.ValueChanged += delegate
        {
            Delay();
        };
        Delay();
        lag.Visible = lagText.Visible = false;
        info = TextAt("", 23, 319, 455, 64, 9, false);
        sync.CheckedChanged += delegate
        {
            lag.Visible = lagText.Visible = sync.Checked;
            int gap = (int)Math.Round(76.0 * ClientSize.Width / 500);
            int change = sync.Checked ? gap : -gap;
            ClientSize = new Size(ClientSize.Width, ClientSize.Height + change);
            info.Top += change;
            RefreshState();
        };
        using (var g = CreateGraphics())
        {
            float scale = g.DpiX / 96f;
            if (scale != 1f)
                Scale(new SizeF(scale, scale));
        }

        timer.Interval = 250;
        timer.Tick += delegate
        {
            RefreshState();
        };
        timer.Start();
        Shown += delegate
        {
            RefreshState();
            if (String.IsNullOrEmpty(Device.roles[0]) && !Configure())
                return;
            RefreshState();
            if (quick)
                StartDual();
        };
        FormClosing += delegate
        {
            timer.Stop();
            bool goPrimary = playing && sync.Checked;
            EndMirror();
            if (goPrimary)
                try
                {
                    if (Device.Current(0).id == source.id && Device.Current(1).id == source.id)
                        SelectOutput(Match(x => x.Primary, "主耳机"));
                }
                catch
                {
                    MessageBox.Show(this, "已停止转播。无法切回主耳机，请按 Win + Ctrl + V 选择输出。", "双耳机输出");
                }
        };
    }

    void EndMirror()
    {
        bool healthy = mirror != null && mirror.error == null;
        if (mirror != null)
        {
            mirror.Dispose();
            mirror = null;
        }

        if (volume != null)
        {
            try
            {
                if (healthy && playing && !moving)
                    Remember(volume.Value);
            }
            catch
            {
            }

            volume.Dispose();
            volume = null;
        }

        playing = moving = false;
        slide.Enabled = false;
        setup.Enabled = sync.Enabled = true;
        DisplayLevel(saved);
        dual.BackColor = teal;
        dual.Enabled = true;
        dual.Text = "双耳机";
    }

    void Single(bool isPrimary)
    {
        try
        {
            var d = isPrimary ? Match(x => x.Primary, "主耳机") : Match(x => x.Alternate, "备用输出");
            SelectOutput(d);
            EndMirror();
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "切换失败");
        }
    }

    void StartDual()
    {
        if (mirror != null)
            return;
        try
        {
            var secondary = Match(d => d.Secondary, "副耳机");
            var mainOutput = Match(d => d.Primary, "主耳机");
            source = sync.Checked ? secondary : mainOutput;
            dest = sync.Checked ? mainOutput : secondary;
            volume = new SecondaryVolume(secondary);
            cap = Math.Min(saved, volume.Value);
            volume.Guard(cap);
            good = 0;
            mirror = new Mirror(source, dest, sync.Checked ? lag.Value * 10 : 0, false);
            ticks = 0;
            message = "";
            setup.Enabled = sync.Enabled = false;
            dual.BackColor = Color.FromArgb(200, 238, 230);
            dual.Enabled = false;
            dual.Text = "连接中…";
            RefreshState();
        }
        catch (Exception ex)
        {
            EndMirror();
            message = ex.Message;
            RefreshState();
        }
    }

    void RefreshState()
    {
        try
        {
            alternate.Enabled = !String.IsNullOrEmpty(Device.roles[2]);
            primary.Enabled = !String.IsNullOrEmpty(Device.roles[0]);
            if (mirror == null)
                dual.Enabled = primary.Enabled;
            if (mirror != null)
            {
                if (mirror.error != null)
                    throw new Exception(mirror.error);
                if (!playing && ++ticks > 40)
                    throw new Exception("无法确认连接或副耳机音量，已停止。请重新连接耳机。");
                if (!playing && mirror.ready)
                {
                    cap = Math.Min(cap, volume.Value);
                    good = volume.Guard(cap) ? good + 1 : 0;
                    if (good >= 3)
                    {
                        SelectOutput(source);
                        if (!volume.Guard(cap))
                            throw new Exception("副耳机音量超出上次设置，已停止转播。");
                        mirror.active = true;
                        playing = true;
                        slide.Enabled = true;
                        dual.Text = "双耳机已开";
                    }
                }

                if (playing && (Device.Current(0).id != source.id || Device.Current(1).id != source.id))
                {
                    EndMirror();
                    Close();
                    return;
                }
            }

            if (playing)
            {
                bool signal = Interlocked.Read(ref mirror.written) > 0 && unchecked((uint)(Environment.TickCount - mirror.lastPacket)) < 1200;
                title.Text = signal ? "双耳机  ·  正在转播" : "双耳机  ·  等待音频";
                Observe();
                status.Text = source.name + "  ·  直出" + Environment.NewLine + dest.name + "  ·  立体声";
                info.Text = saveFailed ? "无法保存音量。请将程序放到可写目录。" : "最小化后继续播放。关闭窗口恢复仅主耳机。" + Environment.NewLine + (sync.Checked ? "同步优先已启用。主耳机声音偏早时，增加延迟。" : "主耳机直接播放，副耳机可能稍晚。");
            }
            else
            {
                title.Text = mirror == null ? "选择播放设备" : "正在连接两副耳机…";
                status.Text = mirror == null ? "当前输出   " + Device.Current(0).name : "正在检查副耳机启动音量（不超过 " + cap + "%）";
                info.Text = message != "" ? message : (sync.Checked ? "副耳机直接播放，主耳机接收立体声副本。" : "默认由主耳机 直接播放，副耳机接收立体声副本。") + Environment.NewLine + "需要调整同步方式时，请在开启双耳机前选择。";
            }
        }
        catch (Exception ex)
        {
            EndMirror();
            message = ex.Message;
            title.Text = "转播已停止";
            status.Text = "请检查 Windows 输出设备。";
            info.Text = message;
        }
    }

    [STAThread]
    static void Main(string[] args)
    {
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
                    f.RefreshState();
                    if (f.status.Text.Length == 0)
                        Environment.ExitCode = 1;
                    return;
                }

                Application.Run(f);
            }
        }
    }
}
