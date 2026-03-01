using Dapper;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/smart-resume")]
public class SmartResumeController : ControllerBase
{
    private readonly DbHelper _db;
    private readonly ATSService _atsService;
    private readonly OpenRouterService _openRouter;

    public SmartResumeController(
        DbHelper db,
        ATSService atsService,
        OpenRouterService openRouter)
    {
        _db = db;
        _atsService = atsService;
        _openRouter = openRouter;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> SmartUpload(
        [FromForm] UploadResumeRequest request)
    {
        try
        {
            if (request.File == null || request.File.Length == 0)
                return BadRequest("Resume file is required");

            if (string.IsNullOrWhiteSpace(request.Name) ||
                string.IsNullOrWhiteSpace(request.Email))
                return BadRequest("Name and Email required");

            var extension =
                Path.GetExtension(request.File.FileName)
                .ToLower();

            if (extension != ".pdf" && extension != ".docx")
                return BadRequest("Only PDF or DOCX allowed");

            var folder = Path.Combine(
                Directory.GetCurrentDirectory(),
                "Resumes");

            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            var fileName =
                $"{Guid.NewGuid()}{extension}";

            var filePath =
                Path.Combine(folder, fileName);

            using (var stream =
                new FileStream(filePath, FileMode.Create))
            {
                await request.File.CopyToAsync(stream);
            }

            // Extract Text
            var extractedText =
                ExtractText(filePath, extension);

            using var connection =
                _db.CreateConnection();

            // Save Candidate
            var candidateId =
                await connection.ExecuteScalarAsync<int>(
                @"INSERT INTO Candidates
                  (Name, Email, ResumeFilePath, ExtractedText)
                  OUTPUT INSERTED.Id
                  VALUES (@Name, @Email, @Path, @Text)",
                new
                {
                    request.Name,
                    request.Email,
                    Path = filePath,
                    Text = extractedText
                });

            // ============================
            // Existing ATS Scoring (like old)
            // ============================
            var jobs =
                await connection.QueryAsync<dynamic>(
                @"SELECT Id, Title, RequiredSkills
                  FROM JobDescriptions");

            double bestScore = 0;
            string bestJob = "No matching job";

            foreach (var job in jobs)
            {
                var result =
                    _atsService.CalculateScore(
                        extractedText,
                        Convert.ToString(job.RequiredSkills) ?? "");

                double score = result.Item1;
                string missing = result.Item2;
                string suggestions = result.Item3;

                // Delete old (safety)
                await connection.ExecuteAsync(
                    @"DELETE FROM ResumeScores
          WHERE CandidateId=@CandidateId
          AND JobId=@JobId",
                    new { CandidateId = candidateId, JobId = job.Id });

                // Insert score
                await connection.ExecuteAsync(
                    @"INSERT INTO ResumeScores
          (CandidateId, JobId, MatchPercentage, MissingKeywords, Suggestions)
          VALUES
          (@CandidateId, @JobId, @Score, @Missing, @Suggestions)",
                    new
                    {
                        CandidateId = candidateId,
                        JobId = job.Id,
                        Score = score,
                        Missing = missing,
                        Suggestions = suggestions
                    });

                if (score > bestScore)
                {
                    bestScore = score;
                    bestJob = job.Title;
                }
            }
            // ============================
            // AI Smart Features
            // ============================

            string suggestedRole =
                await _openRouter.SuggestBestRole(extractedText);

            double aiScore =
                await _openRouter.CalculateAIScore(
                    extractedText,
                    "General professional job market requirements");

            string feedback =
                await _openRouter.GetResumeFeedback(extractedText);

            string questions =
                await _openRouter.GenerateInterviewQuestions(extractedText);

            return Ok(new
            {
                message = "Smart ATS Analysis Complete",
                candidateId,

                // Old logic result
                bestMatch = bestJob,
                matchScore = Math.Round(bestScore, 2),

                // New AI features
                suggestedRole,
                aiScore = Math.Round(aiScore, 2),
                feedback,
                interviewQuestions = questions
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                message = "Smart upload failed",
                error = ex.Message
            });
        }
    }

    private string ExtractText(string filePath, string extension)
    {
        try
        {
            string text = "";

            if (extension == ".pdf")
            {
                using var pdf =
                    UglyToad.PdfPig.PdfDocument.Open(filePath);

                foreach (var page in pdf.GetPages())
                    text += page.Text + " ";
            }
            else if (extension == ".docx")
            {
                using var doc =
                    DocumentFormat.OpenXml.Packaging
                    .WordprocessingDocument
                    .Open(filePath, false);

                text =
                    doc.MainDocumentPart?
                    .Document?
                    .Body?
                    .InnerText ?? "";
            }

            return text;
        }
        catch
        {
            return "";
        }
    }
}