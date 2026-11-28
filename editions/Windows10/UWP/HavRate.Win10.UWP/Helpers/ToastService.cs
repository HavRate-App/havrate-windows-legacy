using System;

namespace HavRate.Win10.UWP.Helpers
{
    public enum ToastKind
    {
        Success,
        Informational
    }

    public sealed class ToastMessageEventArgs : EventArgs
    {
        public string Message { get; private set; }
        public ToastKind Kind { get; private set; }

        public ToastMessageEventArgs(string message, ToastKind kind)
        {
            Message = message;
            Kind = kind;
        }
    }

    public sealed class ToastService
    {
        public event EventHandler<ToastMessageEventArgs> MessageRequested;

        public void Show(string message, ToastKind kind = ToastKind.Success)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            EventHandler<ToastMessageEventArgs> handler = MessageRequested;
            if (handler != null) handler(this, new ToastMessageEventArgs(message, kind));
        }
    }
}
