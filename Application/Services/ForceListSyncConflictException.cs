namespace Application.Services;

public sealed class ForceListSyncConflictException : Exception
{
    public ForceListSyncConflictException(string message) : base(message) { }
}
