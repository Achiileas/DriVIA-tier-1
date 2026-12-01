using DriVIABlazor.Dtos;

namespace DriVIABlazor.Services;

//again, to macth Tier 2: LocationController, /api/locations
public interface ILocationService
{
    Task<List<LocationDto>> GetAllAsync();
}