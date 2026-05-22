namespace SmartPremises.API.DTOs;

public class DeviceResponseDto
{
    public int Id { get; set; }
    public string DeviceHash { get; set; } = string.Empty;
    public string DeviceType { get; set; } = string.Empty;
    public string Zone { get; set; } = string.Empty;
    public DateTime FirstSeen { get; set; }
    public DateTime LastSeen { get; set; }
    public List<DeviceMovementDto> Movements { get; set; } = new();
}