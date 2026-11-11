namespace SmartX.Shared.Dto;

public class AggregateResultDto
{
    public float Sum { get; set; }
    public float Delta { get; set; }
    public bool SensorAExceedsSensorB { get; set; }
    public string CombinedSensorId { get; set; } = string.Empty;
}
