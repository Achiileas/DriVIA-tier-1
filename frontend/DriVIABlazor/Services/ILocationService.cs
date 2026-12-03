using DriVIABlazor.Dtos;

namespace DriVIABlazor.Services;

// Matches the location endpoints in Tier 2.
public interface ILocationService
{
    Task<List<LocationDto>> GetAllAsync();
    Task<LocationDto> GetByIdAsync(int id);
    Task<LocationDto> AddAsync(LocationRequestDto dto);
    Task<LocationDto> UpdateAsync(int id, LocationRequestDto dto);
    Task RemoveAsync(int id);
}