using System;

namespace BRIK.Common
{
    [Serializable]
    public sealed class FlashNotice
    {
        public FlashNotice(FlashType type, string message)
        {
            Type = type;
            Message = message ?? string.Empty;
        }

        public FlashType Type { get; }
        public string Message { get; }
    }
}
