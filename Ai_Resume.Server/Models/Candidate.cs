namespace Ai_Resume.Server.Models
{
    public class Candidate
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string Email { get; set; }

        public string ResumeFilePath { get; set; }

        public string ExtractedText { get; set; }
    }
}
