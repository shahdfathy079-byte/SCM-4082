
using Grpc.Core;
using TicketCapacityService.Data;

namespace TicketCapacityService.Services;

public class TicketCapacityGrpcService : TicketCapacity.TicketCapacityBase
{
    public override Task<AvailabilityResponse> GetAvailability(
        AvailabilityRequest request,
        ServerCallContext context)
    
    {
        lock (ResourceStore.LockObject)
        {
            if (!ResourceStore.Resources.TryGetValue(
                request.ResourceId, out var resource))
            {
                throw new RpcException(
                    new Status(StatusCode.NotFound, "Resource not found."));
            }

            var response = new AvailabilityResponse
            {
                ResourceId = resource.ResourceId,
                TotalCapacity = resource.TotalCapacity,
                AvailableSeats = resource.AvailableSeats
            };

            return Task.FromResult(response);
        }
    }
    
public override Task<ReservationResponse> ReserveSeats(
    ReserveSeatsRequest request,
    ServerCallContext context)
{
    lock (ResourceStore.LockObject)
    {
        if (string.IsNullOrWhiteSpace(request.TransactionId))
            return Task.FromResult(new ReservationResponse
            {
                Success = false,
                Message = "Transaction ID is required."
            });

        if (request.Seats <= 0 || request.Seats > 3)
            return Task.FromResult(new ReservationResponse
            {
                Success = false,
                Message = "Seats must be between 1 and 3."
            });

        if (ResourceStore.Reservations.ContainsKey(request.TransactionId))
            return Task.FromResult(new ReservationResponse
            {
                Success = false,
                Message = "Transaction already has a reservation."
            });

        if (!ResourceStore.Resources.TryGetValue(
            request.ResourceId, out var resource))
            return Task.FromResult(new ReservationResponse
            {
                Success = false,
                Message = "Resource not found."
            });

        if (resource.AvailableSeats < request.Seats)
            return Task.FromResult(new ReservationResponse
            {
                Success = false,
                Message = "Not enough available seats.",
                AvailableSeats = resource.AvailableSeats
            });

        resource.AvailableSeats -= request.Seats;

        ResourceStore.Reservations[request.TransactionId] =
            new TicketCapacityService.Models.ReservationRecord
            {
                TransactionId = request.TransactionId,
                ResourceId = request.ResourceId,
                Seats = request.Seats,
                IsReleased = false
            };

        return Task.FromResult(new ReservationResponse
        {
            Success = true,
            Message = "Seats reserved successfully.",
            TransactionId = request.TransactionId,
            ResourceId = request.ResourceId,
            AvailableSeats = resource.AvailableSeats
        });
    }
}

public override Task<ReservationResponse> AdjustReservation(
    AdjustReservationRequest request,
    ServerCallContext context)
{
    lock (ResourceStore.LockObject)
    {
        if (!ResourceStore.Reservations.TryGetValue(
            request.TransactionId, out var reservation))
            return Task.FromResult(new ReservationResponse
            {
                Success = false,
                Message = "Reservation not found."
            });

        if (reservation.IsReleased)
            return Task.FromResult(new ReservationResponse
            {
                Success = false,
                Message = "Cannot adjust a released reservation."
            });

        if (reservation.ResourceId != request.ResourceId)
            return Task.FromResult(new ReservationResponse
            {
                Success = false,
                Message = "Resource ID does not match the reservation."
            });

        if (request.NewSeats <= 0 || request.NewSeats > 3)
            return Task.FromResult(new ReservationResponse
            {
                Success = false,
                Message = "Seats must be between 1 and 3."
            });

        var difference = request.NewSeats - reservation.Seats;

        if (!ResourceStore.Resources.TryGetValue(
            request.ResourceId, out var resource))
            return Task.FromResult(new ReservationResponse
            {
                Success = false,
                Message = "Resource not found."
            });

        if (difference > 0 && resource.AvailableSeats < difference)
            return Task.FromResult(new ReservationResponse
            {
                Success = false,
                Message = "Not enough available seats.",
                AvailableSeats = resource.AvailableSeats
            });

        resource.AvailableSeats -= difference;
        reservation.Seats = request.NewSeats;

        return Task.FromResult(new ReservationResponse
        {
            Success = true,
            Message = "Reservation adjusted successfully.",
            TransactionId = request.TransactionId,
            ResourceId = request.ResourceId,
            AvailableSeats = resource.AvailableSeats
        });
    }
}

public override Task<ReservationResponse> ReleaseSeats(
    ReleaseSeatsRequest request,
    ServerCallContext context)
{
    lock (ResourceStore.LockObject)
    {
        if (!ResourceStore.Reservations.TryGetValue(
            request.TransactionId, out var reservation))
            return Task.FromResult(new ReservationResponse
            {
                Success = false,
                Message = "Reservation not found."
            });

        if (reservation.IsReleased)
            return Task.FromResult(new ReservationResponse
            {
                Success = false,
                Message = "Reservation already released."
            });

        if (reservation.ResourceId != request.ResourceId)
            return Task.FromResult(new ReservationResponse
            {
                Success = false,
                Message = "Resource ID does not match."
            });

        if (!ResourceStore.Resources.TryGetValue(
            request.ResourceId, out var resource))
            return Task.FromResult(new ReservationResponse
            {
                Success = false,
                Message = "Resource not found."
            });

        resource.AvailableSeats += reservation.Seats;
        reservation.IsReleased = true;

        return Task.FromResult(new ReservationResponse
        {
            Success = true,
            Message = "Reservation released successfully.",
            TransactionId = request.TransactionId,
            ResourceId = request.ResourceId,
            AvailableSeats = resource.AvailableSeats
        });
    }
}

}
