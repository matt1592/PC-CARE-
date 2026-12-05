using System;

namespace PCCare.Models
{
    public sealed class Issue
    {
        internal const string ResolvedStatus = "해결";

        public int Id { get; set; }
        public string Title { get; set; }
        public string Category { get; set; }
        public DateTime OccurredAt { get; set; }
        public string Symptoms { get; set; }
        public string RelatedEvent { get; set; }
        public string SuspectedCause { get; set; }
        public string Resolution { get; set; }
        public string Status { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; }
    }
}
