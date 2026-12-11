namespace Tinderbox.Core;

/// <summary>Why a <see cref="TinderboxException"/> was thrown. The App uses it only for special UI.</summary>
public enum TinderboxErrorKind
{
    General,
    LauncherRunning,
    LauncherNotInstalled,
    ProfilesMissing,
    Network,
    RateLimited,
    InvalidData,
    HashMismatch,
    UnsafePath,
    NotSupported,
    DiskFull,
}

/// <summary>
/// An error that the user must see. The message is plain English and safe to show as is.
/// </summary>
public class TinderboxException : Exception
{
    public TinderboxException()
    {
    }

    public TinderboxException(string message)
        : base(message)
    {
    }

    public TinderboxException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public TinderboxException(TinderboxErrorKind kind, string message, Exception? innerException = null)
        : base(message, innerException) => Kind = kind;

    public TinderboxErrorKind Kind { get; } = TinderboxErrorKind.General;
}
