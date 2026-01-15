namespace PersonalTaskManager.Core.Models;

public class ProcessInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;
    public string? Path { get; set; }
    public string? Description { get; set; }
    public long MemoryUsage { get; set; }
    public double CpuUsage { get; set; }
    public string? WindowTitle { get; set; }
    public DateTime StartTime { get; set; }
    public bool IsSystemProcess { get; set; }
    public bool IsCritical { get; set; }

    public string MemoryUsageFormatted => FormatBytes(MemoryUsage);

    private static string FormatBytes(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }
}
