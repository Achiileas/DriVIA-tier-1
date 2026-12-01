namespace DriVIABlazor.Dtos;

public class UpdateVehicleDto
{
    public string RegistrationNo { get; set; } = "";
    public string Model { get; set; } = "";
    public DateOnly ProductionDate { get; set; }
    public int Horsepower { get; set; }
    public string Category { get; set; } = "";
    public string Gearbox { get; set; } = "";
    public int PricePerDay { get; set; }
    public int LocationId { get; set; }
}