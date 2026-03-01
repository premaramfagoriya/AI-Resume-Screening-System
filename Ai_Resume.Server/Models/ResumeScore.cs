namespace Ai_Resume.Server.Models
{
    public class ResumeScore
    {
        public int Id { get; set; }

        public int CandidateId { get; set; }

        public int JobId { get; set; }

        public double MatchPercentage { get; set; }

        public string MissingKeywords { get; set; }

        public string Suggestions { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
