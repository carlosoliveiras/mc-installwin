namespace Tinderbox.Core;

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
}
