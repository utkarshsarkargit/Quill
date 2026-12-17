using System.Buffers.Binary;
using System.Diagnostics;
using System.Security.Cryptography;

namespace SafeSaveSpike;

public static class Program
{
    private const int BodySize = 10 * 1024 * 1024; // 10 MB
    private const int HeaderSize = 4 + 4 + 32; // version (int) + bodyLength (int) + SHA-256 (32 bytes)
    private const int ChunkSize = 64 * 1024;

    public static int Main(string[] args)
    {
        if (args.Length >= 3 && args[0] == "child")
        {
            int startVersion = args.Length >= 4 && int.TryParse(args[3], out var sv) ? sv : 1;
            RunChild(args[1], args[2], startVersion);
            return 0;
        }

        var outDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "output", "safe-save"));
        Directory.CreateDirectory(outDir);

        var target = Path.Combine(outDir, "target.bin");

        Console.WriteLine("Running SafeSave spike...");
        var replaceStats = RunHarness("replace", target, 200, deleteTargetEachTime: false, seedInitial: true);
        var firstSaveStats = RunHarness("first", target, 100, deleteTargetEachTime: true, seedInitial: false);
        var controlStats = RunHarness("control", target, 50, deleteTargetEachTime: false, seedInitial: true);

        PrintStats("Replace (200 kills)", replaceStats);
        PrintStats("First save (100 kills)", firstSaveStats);
        PrintStats("Control (50 kills)", controlStats);

        bool pass = replaceStats.Partial == 0 && replaceStats.Missing == 0 && replaceStats.Backwards == 0
                    && firstSaveStats.Partial == 0 && firstSaveStats.Backwards == 0
                    && controlStats.Partial > 0;

        Console.WriteLine($"Overall: {(pass ? "PASS" : "FAIL")}");
        return pass ? 0 : 1;
    }

    private static void RunChild(string mode, string target, int startVersion)
    {
        var body = new byte[BodySize];
        new Random(42).NextBytes(body);
        var payload = new byte[HeaderSize + BodySize];
        Buffer.BlockCopy(body, 0, payload, HeaderSize, BodySize);
        var hash = SHA256.HashData(body);
        BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(4, 4), BodySize);
        hash.CopyTo(payload.AsSpan(8, 32));

        Console.WriteLine("ready");
        Console.Out.Flush();

        int version = startVersion;
        while (true)
        {
            BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(0, 4), version);
            if (mode == "control")
            {
                DirectWrite(target, payload);
            }
            else
            {
                SafeSave(target, payload);
            }
            version++;
        }
    }

    public static void SafeSave(string target, byte[] bytes)
    {
        var temp = $"{target}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var fs = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, ChunkSize))
            {
                for (int offset = 0; offset < bytes.Length; offset += ChunkSize)
                {
                    int count = Math.Min(ChunkSize, bytes.Length - offset);
                    fs.Write(bytes, offset, count);
                }
                fs.Flush(flushToDisk: true);
            }

            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    if (File.Exists(target))
                        File.Replace(temp, target, target + ".bak");
                    else
                        File.Move(temp, target);
                    return;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    if (attempt >= 5) throw;
                    Thread.Sleep(15);
                }
            }
        }
        catch
        {
            try { if (File.Exists(temp)) File.Delete(temp); } catch { }
            throw;
        }
    }

    private static void DirectWrite(string target, byte[] bytes)
    {
        using var fs = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None, ChunkSize);
        for (int offset = 0; offset < bytes.Length; offset += ChunkSize)
        {
            int count = Math.Min(ChunkSize, bytes.Length - offset);
            fs.Write(bytes, offset, count);
        }
        fs.Flush(flushToDisk: true);
    }

    private record Stats(int Complete, int Partial, int Missing, int Backwards, int LeftoverTmp);

    private static Stats RunHarness(string mode, string target, int iterations, bool deleteTargetEachTime, bool seedInitial)
    {
        var dir = Path.GetDirectoryName(target)!;
        CleanDir(dir);

        if (seedInitial)
        {
            var body = new byte[BodySize];
            new Random(42).NextBytes(body);
            var payload = new byte[HeaderSize + BodySize];
            Buffer.BlockCopy(body, 0, payload, HeaderSize, BodySize);
            BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(0, 4), 0);
            BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(4, 4), BodySize);
            SHA256.HashData(body).CopyTo(payload.AsSpan(8, 32));
            SafeSave(target, payload);
        }

        int complete = 0, partial = 0, missing = 0, backwards = 0, leftoverTmp = 0;
        var rng = new Random(12345);
        var exe = Environment.ProcessPath!;

        for (int i = 0; i < iterations; i++)
        {
            if (deleteTargetEachTime && File.Exists(target))
                File.Delete(target);

            int prevVersion = ReadVersion(target);
            int startVersion = Math.Max(1, prevVersion + 1);

            using var proc = new Process();
            proc.StartInfo = new ProcessStartInfo(exe, $"child {mode} \"{target}\" {startVersion}")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            proc.Start();
            proc.StandardOutput.ReadLine(); // wait for "ready"

            Thread.Sleep(rng.Next(0, 501));
            try { proc.Kill(entireProcessTree: true); } catch { }
            proc.WaitForExit();

            var status = CheckFile(target, out int newVersion);
            switch (status)
            {
                case FileStatus.Missing: missing++; break;
                case FileStatus.Partial: partial++; break;
                case FileStatus.Complete:
                    complete++;
                    if (prevVersion >= 0 && newVersion < prevVersion) backwards++;
                    break;
            }

            foreach (var tmp in Directory.GetFiles(dir, "*.tmp"))
            {
                leftoverTmp++;
                try { File.Delete(tmp); } catch { }
            }
        }

        return new Stats(complete, partial, missing, backwards, leftoverTmp);
    }

    private enum FileStatus { Missing, Partial, Complete }

    private static int ReadVersion(string path)
    {
        if (!File.Exists(path)) return -1;
        try
        {
            var data = File.ReadAllBytes(path);
            if (data.Length < HeaderSize) return -1;
            return BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(0, 4));
        }
        catch { return -1; }
    }

    private static FileStatus CheckFile(string path, out int version)
    {
        version = -1;
        var loadPath = File.Exists(path) ? path : (File.Exists(path + ".bak") ? path + ".bak" : null);
        if (loadPath is null) return FileStatus.Missing;
        byte[] data;
        try { data = File.ReadAllBytes(loadPath); }
        catch { return FileStatus.Partial; }

        if (data.Length < HeaderSize) return FileStatus.Partial;
        version = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(0, 4));
        int len = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(4, 4));
        if (len != BodySize || data.Length != HeaderSize + len) return FileStatus.Partial;

        var expectedHash = data.AsSpan(8, 32);
        var actualHash = SHA256.HashData(data.AsSpan(HeaderSize, len));
        return expectedHash.SequenceEqual(actualHash) ? FileStatus.Complete : FileStatus.Partial;
    }

    private static void CleanDir(string dir)
    {
        if (!Directory.Exists(dir)) return;
        foreach (var f in Directory.GetFiles(dir))
            File.Delete(f);
    }

    private static void PrintStats(string label, Stats s) =>
        Console.WriteLine($"{label}: complete={s.Complete}, partial={s.Partial}, missing={s.Missing}, backwards={s.Backwards}, leftoverTmp={s.LeftoverTmp}");
}
