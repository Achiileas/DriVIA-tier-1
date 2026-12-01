namespace DriVIABlazor.Dtos;

public class UpdateReservationDto
{
    public int VehicleId { get; set; }
    public DateTime PickupDate { get; set; }
    public DateTime ReturnDate { get; set; }
}