using System;

namespace HavRate.Core.Models
{
    public sealed class HistoryEntry : IEquatable<HistoryEntry>
    {
        public long Id { get; private set; }
        public string TimestampText { get; private set; }
        public string RmbFormatted { get; private set; }
        public string Remark { get; private set; }

        public HistoryEntry(long id, string timestampText, string rmbFormatted, string remark)
        {
            Id = id;
            TimestampText = timestampText ?? string.Empty;
            RmbFormatted = rmbFormatted ?? string.Empty;
            Remark = remark ?? string.Empty;
        }

        public bool Equals(HistoryEntry other)
        {
            if (ReferenceEquals(null, other)) return false;
            if (ReferenceEquals(this, other)) return true;
            return Id == other.Id
                && string.Equals(TimestampText, other.TimestampText, StringComparison.Ordinal)
                && string.Equals(RmbFormatted, other.RmbFormatted, StringComparison.Ordinal)
                && string.Equals(Remark, other.Remark, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as HistoryEntry);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = Id.GetHashCode();
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(TimestampText);
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(RmbFormatted);
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(Remark);
                return hash;
            }
        }
    }

    public enum CalcStatus
    {
        Incomplete,
        Error,
        Valid
    }

    public sealed class CalcState : IEquatable<CalcState>
    {
        public CalcStatus Status { get; private set; }
        public string ErrorMessage { get; private set; }
        public string RmbFormatted { get; private set; }
        public string Remark { get; private set; }
        public string BreakdownText { get; private set; }

        public bool IsValid { get { return Status == CalcStatus.Valid; } }
        public bool IsError { get { return Status == CalcStatus.Error; } }
        public bool IsIncomplete { get { return Status == CalcStatus.Incomplete; } }

        private CalcState(
            CalcStatus status,
            string errorMessage,
            string rmbFormatted,
            string remark,
            string breakdownText)
        {
            Status = status;
            ErrorMessage = errorMessage;
            RmbFormatted = rmbFormatted;
            Remark = remark;
            BreakdownText = breakdownText;
        }

        public static CalcState Incomplete()
        {
            return new CalcState(CalcStatus.Incomplete, null, null, null, null);
        }

        public static CalcState Error(string message)
        {
            return new CalcState(CalcStatus.Error, message, null, null, null);
        }

        public static CalcState Valid(string rmbFormatted, string remark, string breakdownText = null)
        {
            return new CalcState(CalcStatus.Valid, null, rmbFormatted, remark, breakdownText);
        }

        public bool Equals(CalcState other)
        {
            if (ReferenceEquals(null, other)) return false;
            if (ReferenceEquals(this, other)) return true;
            return Status == other.Status
                && string.Equals(ErrorMessage, other.ErrorMessage, StringComparison.Ordinal)
                && string.Equals(RmbFormatted, other.RmbFormatted, StringComparison.Ordinal)
                && string.Equals(Remark, other.Remark, StringComparison.Ordinal)
                && string.Equals(BreakdownText, other.BreakdownText, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as CalcState);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)Status;
                hash = (hash * 397) ^ (ErrorMessage != null ? StringComparer.Ordinal.GetHashCode(ErrorMessage) : 0);
                hash = (hash * 397) ^ (RmbFormatted != null ? StringComparer.Ordinal.GetHashCode(RmbFormatted) : 0);
                hash = (hash * 397) ^ (Remark != null ? StringComparer.Ordinal.GetHashCode(Remark) : 0);
                hash = (hash * 397) ^ (BreakdownText != null ? StringComparer.Ordinal.GetHashCode(BreakdownText) : 0);
                return hash;
            }
        }
    }
}
