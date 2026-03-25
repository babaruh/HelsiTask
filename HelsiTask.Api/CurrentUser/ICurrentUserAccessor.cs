namespace HelsiTask.Api.CurrentUser;

public interface ICurrentUserAccessor
{
    Guid UserId { get; }
    bool IsAuthenticated { get; }
    void SetUserId(Guid userId);
}
