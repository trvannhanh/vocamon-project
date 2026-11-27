using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WordSoul.Application.DTOs.SRS
{
    public class SRSUpdateResult
    {
        public bool Success { get; set; }
        public int PolicyVersion { get; set; }
        public double NewEaseFactor { get; set; }
        public int NewInterval { get; set; }
        public DateTime NextReviewDate { get; set; }
        public string MemoryState { get; set; } = string.Empty;
        public decimal RetentionScore { get; set; }
        public string Message { get; set; } = string.Empty; // Encouragement message

        public double OldEaseFactor { get; set; }
        public int OldInterval { get; set; }
        public int OldRepetition { get; set; }
        public DateTime OldNextReviewDate { get; set; }

        public DateTime? LastReviewedAt { get; set; }
        public FsrsShadowResult? FsrsShadow { get; set; }
    }
}
