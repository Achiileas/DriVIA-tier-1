namespace DriVIABlazor.Dtos;

public class VehicleImageDto
{
    public byte[] Data { get; set; } = Array.Empty<byte>();
    public string ContentType { get; set; } = "image/jpeg";
}