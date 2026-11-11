namespace SmartX.Shared.Dto;

public class DeviceImportResult
{
    public int Imported { get; set; }

    public int Skipped { get; set; }

    public int Rejected { get; set; }

    public List<string> Errors { get; set; } = new();
}
