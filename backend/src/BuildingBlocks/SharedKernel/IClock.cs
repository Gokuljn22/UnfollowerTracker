namespace Unfollowers.SharedKernel;

/// <summary>Time source; never call DateTime.UtcNow in domain/application code.</summary>
public interface IClock { DateTimeOffset UtcNow { get; } }

public sealed class SystemClock : IClock { public DateTimeOffset UtcNow => DateTimeOffset.UtcNow; }
