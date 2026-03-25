namespace HelsiTask.Api.CurrentUser;

public class CurrentUserAccessor : ICurrentUserAccessor
{
    private Guid? _userId;

    public Guid UserId => _userId ?? throw new InvalidOperationException("Current user has not been initialized.");
    public bool IsAuthenticated => _userId.HasValue;

    public void SetUserId(Guid userId)
    {
        _userId = userId;
    }
}
