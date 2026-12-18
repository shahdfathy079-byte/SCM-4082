
using System.Runtime.Serialization;
using System.ServiceModel;

namespace BookingService.Soap;

[ServiceContract]
public interface IAvailabilitySoapService
{
    [OperationContract]
    Task<AvailabilitySoapResponse> GetAvailabilityAsync(
        AvailabilitySoapRequest request);
}

[DataContract]
public class AvailabilitySoapRequest
{
    [DataMember]
    public string ResourceId { get; set; } = "";
}

[DataContract]
public class AvailabilitySoapResponse
{
    [DataMember]
    public string ResourceId { get; set; } = "";

    [DataMember]
    public int TotalCapacity { get; set; }

    [DataMember]
    public int AvailableSeats { get; set; }
}
