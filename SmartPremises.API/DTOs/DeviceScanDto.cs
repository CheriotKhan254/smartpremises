namespace SmartPremises.API.DTOs;

public class DeviceScanDto
{
    public string DeviceHash { get; set; } = string.Empty;
    public string DeviceType { get; set; } = string.Empty;
    public int RSSI { get; set; }
    public string Zone { get; set; } = string.Empty;
}