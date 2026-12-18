
using TicketCapacityService.Models;

namespace TicketCapacityService.Data;

public static class ResourceStore
{
    public static readonly object LockObject = new();

    public static readonly Dictionary<string, ResourceCapacity> Resources = new();

    public static readonly Dictionary<string, ReservationRecord> Reservations = new();

    public static void Reset()
    {
        lock (LockObject)
        {
            Resources.Clear();
            Reservations.Clear();

            Resources["4082-R1"] = new ResourceCapacity
            {
                ResourceId = "4082-R1",
                TotalCapacity = 4102,
                AvailableSeats = 4102
            };

            Resources["4082-R2"] = new ResourceCapacity
            {
                ResourceId = "4082-R2",
                TotalCapacity = 4107,
                AvailableSeats = 4107
            };

            Resources["4082-R3"] = new ResourceCapacity
            {
                ResourceId = "4082-R3",
                TotalCapacity = 4112,
                AvailableSeats = 4112
            };
        }
    }
}
