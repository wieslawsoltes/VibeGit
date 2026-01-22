using System;

namespace Ledger.App.ViewModels;

public enum ToastKind
{
    Info,
    Success,
    Warning,
    Error
}

public sealed record ToastMessage(Guid Id, string Message, ToastKind Kind);
