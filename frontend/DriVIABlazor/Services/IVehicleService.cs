using DriVIABlazor.Dtos;

namespace DriVIABlazor.Services;

//it's in order to match Tier 2: VehicleController, /api/vehicles
public interface IVehicleService
{
    Task<List<VehicleDto>> GetAllAsync();
    Task<VehicleDto> GetByIdAsync(int id);
    Task<List<VehicleDto>> GetAvailableAsync(int locationId, DateTime pickupDate, DateTime returnDate);
    Task<VehicleDto> AddAsync(CreateVehicleDto dto);
    Task<VehicleDto> UpdateAsync(int id, UpdateVehicleDto dto);
    Task<VehicleDto> UpdateStatusAsync(int id, string status);
    Task RemoveAsync(int id);
    Task<VehicleImageDto?> GetImageAsync(int id);
    // Upload a picture for a vehicle
    Task UploadImageAsync(int id, byte[] data, string contentType);
}