namespace SmartPremises.API.DTOs;

public class DeviceMovementDto
{
    public int Id { get; set; }
    public int RSSI { get; set; }
    public string Zone { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}