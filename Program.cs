using System.Diagnostics;

class Program
{
    static async Task Main()
    {
        const string logFile = "cpu_log.txt";

        while (true)
        {
            try
            {
                var info = await GetCpuUsageAsync();
                await File.AppendAllTextAsync(logFile, info + Environment.NewLine + Environment.NewLine);
                Console.WriteLine($"[LOGGED] {DateTime.Now}");
            }
            catch (Exception ex)
            {
                await File.AppendAllTextAsync(logFile, $"Error: {ex}\n\n");
            }

            await Task.Delay(TimeSpan.FromMinutes(1));
        }
    }

    static async Task<string> GetCpuUsageAsync()
    {
        var firstSnapshot = Process.GetProcesses();
        var firstCpu = new Dictionary<int, double>();

        var t1 = DateTime.UtcNow;

        // Take first CPU snapshot
        foreach (var p in firstSnapshot)
        {
            firstCpu[p.Id] = GetCpuTime(p);
        }

        await Task.Delay(500); // sampling period

        var secondSnapshot = Process.GetProcesses();
        var t2 = DateTime.UtcNow;

        var dt = (t2 - t1).TotalSeconds;

        // List of results
        List<ProcessCpuInfo> usageList = new List<ProcessCpuInfo>();

        // Compare snapshots
        foreach (var p in secondSnapshot)
        {
            if (firstCpu.ContainsKey(p.Id))
            {
                double cpu1 = firstCpu[p.Id];
                double cpu2 = GetCpuTime(p);
                double cpuMsPerSec = (cpu2 - cpu1) / dt;

                ProcessCpuInfo info = new ProcessCpuInfo
                {
                    Id = p.Id,
                    Name = SafeGetName(p.Id),
                    CpuMsPerSec = cpuMsPerSec
                };

                usageList.Add(info);
            }
        }

        // Sort descending by CPU
        usageList.Sort((a, b) => b.CpuMsPerSec.CompareTo(a.CpuMsPerSec));

        // Take top 5
        int count = Math.Min(5, usageList.Count);

        string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        string result = "[" + timestamp + "] TOP PROCESSES:\n";

        for (int i = 0; i < count; i++)
        {
            var p = usageList[i];
            double percent = (p.CpuMsPerSec / Environment.ProcessorCount) / 10.0;

            result += $"{p.Name} (PID {p.Id}) CPU: {percent:F1}% -- {p.CpuMsPerSec:F0} ms/s\n";
        }

        return result;
    }

    static double GetCpuTime(Process p)
    {
        try { return p.TotalProcessorTime.TotalMilliseconds; }
        catch { return 0; }
    }

    static string SafeGetName(int pid)
    {
        try { return Process.GetProcessById(pid).ProcessName; }
        catch { return "Unknown"; }
    }
}

class ProcessCpuInfo
{
    public int Id;
    public string Name;
    public double CpuMsPerSec;
}
