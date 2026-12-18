
using BookingService.Soap;
using TicketCapacityService;

namespace BookingService.Services;

public class AvailabilitySoapService : IAvailabilitySoapService
{
    private readonly TicketCapacity.TicketCapacityClient _client;

    public AvailabilitySoapService(
        TicketCapacity.TicketCapacityClient client)
    {
        _client = client;
    }

    public async Task<AvailabilitySoapResponse> GetAvailabilityAsync(
        AvailabilitySoapRequest request)
    {
        var result = await _client.GetAvailabilityAsync(
            new AvailabilityRequest
            {
                ResourceId = request.ResourceId
            });

        return new AvailabilitySoapResponse
        {
            ResourceId = result.ResourceId,
            TotalCapacity = result.TotalCapacity,
            AvailableSeats = result.AvailableSeats
        };
    }
}
