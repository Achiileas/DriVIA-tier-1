using DriVIABlazor.Dtos;

namespace DriVIABlazor.Services;

// for Tier 2
public interface IReservationService
{
    // Customer
    Task<ReservationDto> CreateAsync(CreateReservationDto dto);
    Task<List<ReservationDto>> GetForCustomerAsync(int customerId);
    Task<ReservationDto> UpdateAsync(int id, UpdateReservationDto dto);
    Task<ReservationDto> CancelAsync(int id);

    // Employee
    Task<List<ReservationDto>> GetAllAsync();
    Task<ReservationDto> ApproveAsync(int id);
    Task<ReservationDto> PickupAsync(int id);
    Task<ReservationDto> ReturnAsync(int id);
}