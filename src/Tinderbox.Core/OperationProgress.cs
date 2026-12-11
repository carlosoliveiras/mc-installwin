namespace Tinderbox.Core;

/// <param name="Message">Plain English for a status line.</param>
/// <param name="Completed">Units of work done (bytes or files).</param>
/// <param name="Total">Units of work in total; null when unknown (indeterminate bar).</param>
public sealed record OperationProgress(string Message, long Completed = 0, long? Total = null);
