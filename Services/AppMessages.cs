using CommunityToolkit.Mvvm.Messaging.Messages;
using MotoManager.Models;

namespace MotoManager.Services;

public sealed class RideCapturedMessage : ValueChangedMessage<Ride>
{
    public RideCapturedMessage(Ride value) : base(value) { }
}

public sealed class ShiftUpdatedMessage : ValueChangedMessage<int>
{
    public ShiftUpdatedMessage(int shiftId) : base(shiftId) { }
}

public sealed class DataChangedMessage : ValueChangedMessage<string>
{
    public DataChangedMessage(string source) : base(source) { }
}
