using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Enumeration;

static class Config
{
    public const string DefaultName = "Air75 V3-1";
    public const int DefaultTimeoutSeconds = 60;

    static readonly Dictionary<string, string> DotEnv = LoadDotEnv(Path.Combine(AppContext.BaseDirectory, ".env"));

    public static string Get(string key, string fallback)
    {
        var v = Environment.GetEnvironmentVariable(key);
        if (string.IsNullOrWhiteSpace(v)) DotEnv.TryGetValue(key, out v);
        return string.IsNullOrWhiteSpace(v) ? fallback : v.Trim();
    }

    public static string? Arg(string[] args, string flag)
    {
        var i = Array.IndexOf(args, flag);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    static Dictionary<string, string> LoadDotEnv(string path)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (!File.Exists(path)) return d;
            foreach (var raw in File.ReadAllLines(path))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith('#')) continue;
                var eq = line.IndexOf('=');
                if (eq <= 0) continue;
                var val = line[(eq + 1)..].Trim();
                if (val.Length >= 2 && (val[0] == '"' || val[0] == '\'') && val[^1] == val[0]) val = val[1..^1];
                d[line[..eq].Trim()] = val;
            }
        }
        catch { }
        return d;
    }
}

static class Program
{
    public static string Name { get; private set; } = Config.DefaultName;

    static int Main(string[] args)
    {
        Name = Config.Arg(args, "--name") ?? Config.Get("AIR75_DEVICE_NAME", Config.DefaultName);
        var timeoutArg = Config.Arg(args, "--timeout") ?? Config.Get("AIR75_TIMEOUT_SECONDS", "");
        var timeout = TimeSpan.FromSeconds(int.TryParse(timeoutArg, out var t) && t > 0 ? t : Config.DefaultTimeoutSeconds);

        if (args.Contains("--help") || args.Contains("-h"))
        {
            Console.WriteLine("""
                Usage: Air75Reconnect [--name "<bluetooth name>"] [--timeout <seconds>]
                Env:   AIR75_DEVICE_NAME, AIR75_TIMEOUT_SECONDS (or a .env file next to the exe)
                """);
            return 0;
        }
        var bare = args.Select(a => int.TryParse(a, out var s) ? s : 0).FirstOrDefault(s => s > 0);
        if (bare > 0 && Config.Arg(args, "--timeout") is null) timeout = TimeSpan.FromSeconds(bare);
        int code;
        try { code = Reconnect(Console.WriteLine, timeout).GetAwaiter().GetResult(); }
        catch (Exception e) { Console.WriteLine($"Error: {e.Message}"); code = 1; }
        if (code != 0) Pause();
        return code;
    }

    public static async Task<int> Reconnect(Action<string> log, TimeSpan timeout)
    {
        var selectors = new[] {
            BluetoothLEDevice.GetDeviceSelectorFromPairingState(true),
            BluetoothDevice.GetDeviceSelectorFromPairingState(true)
        };
        foreach (var sel in selectors)
        foreach (var di in await DeviceInformation.FindAllAsync(sel))
        {
            if (di.Name != Name) continue;
            var r = await di.Pairing.UnpairAsync();
            log($"Removed {di.Name}: {r.Status}");
        }

        log($"Scanning for \"{Name}\" - put the keyboard in pairing mode...");
        var found = new TaskCompletionSource<ulong>(TaskCreationOptions.RunContinuationsAsynchronously);
        var watcher = new BluetoothLEAdvertisementWatcher { ScanningMode = BluetoothLEScanningMode.Active };
        watcher.Received += (_, e) => { if (e.Advertisement.LocalName == Name) found.TrySetResult(e.BluetoothAddress); };
        watcher.Stopped += (_, e) => { if (e.Error != BluetoothError.Success) log($"Scanner stopped: {e.Error}"); };
        watcher.Start();
        var done = await Task.WhenAny(found.Task, Task.Delay(timeout));
        watcher.Stop();
        if (done != found.Task) { log("Not found (timed out)."); return 2; }

        var addr = found.Task.Result;
        log($"Found {addr:X12}. Pairing...");

        using var dev = await BluetoothLEDevice.FromBluetoothAddressAsync(addr)
            ?? throw new Exception("Could not open device.");
        var custom = dev.DeviceInformation.Pairing.Custom;
        custom.PairingRequested += (_, a) =>
        {
            if (a.PairingKind == DevicePairingKinds.DisplayPin)
                log($"Type this PIN on the keyboard, then Enter: {a.Pin}");
            a.Accept();
        };
        var kinds = DevicePairingKinds.ConfirmOnly | DevicePairingKinds.DisplayPin | DevicePairingKinds.ConfirmPinMatch;
        var res = await custom.PairAsync(kinds, DevicePairingProtectionLevel.Default);
        log($"Pairing result: {res.Status}");
        return res.Status is DevicePairingResultStatus.Paired or DevicePairingResultStatus.AlreadyPaired ? 0 : 3;
    }

    static void Pause()
    {
        if (Console.IsInputRedirected) return;
        Console.WriteLine("Press any key to exit.");
        try { Console.ReadKey(true); } catch { }
    }
}
