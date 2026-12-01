namespace DriVIABlazor.Dtos;

public class ReservationDto
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int VehicleId { get; set; }
    public string VehicleModel { get; set; } = "";
    public int LocationId { get; set; }
    public string LocationName { get; set; } = "";
    public DateTime PickupDate { get; set; }
    public DateTime ReturnDate { get; set; }
    public string Status { get; set; } = "";       // here we have those statuses: PENDING, APPROVED, ACTIVE, COMPLETED, CANCELLED
    public int TotalPrice { get; set; }
}