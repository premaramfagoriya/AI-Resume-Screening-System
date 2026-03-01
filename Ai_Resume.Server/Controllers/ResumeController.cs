using Microsoft.AspNetCore.Mvc;
using Dapper;
using UglyToad.PdfPig;
using DocumentFormat.OpenXml.Packaging;

[ApiController]
[Route("api/[controller]")]
public class ResumeController : ControllerBase
{
    private readonly DbHelper _db;
    private readonly ATSService _atsService;
    private readonly OpenRouterService _openRouter;

    public ResumeController(
        DbHelper db,
        ATSService atsService,
        OpenRouterService openRouter)
    {
        _db = db;
        _atsService = atsService;
        _openRouter = openRouter;
    }



    // ======================================================
    // 1. Upload Resume + Auto ATS Scoring + Best Match
    // ======================================================
    [HttpPost("upload")]
    public async Task<IActionResult> UploadResume(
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


            var folder =
                Path.Combine(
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


            // Extract Resume Text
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



            // ============================================
            // Automatic ATS scoring against all jobs
            // ============================================
            var jobs =
                await connection.QueryAsync<dynamic>(
                @"SELECT Id, Title, RequiredSkills
                  FROM JobDescriptions");


            double bestScore = 0;
            string bestJob = "No matching job found";


            foreach (var job in jobs)
            {
                var result =
                    _atsService.CalculateScore(
                        extractedText,
                        Convert.ToString(job.RequiredSkills) ?? "");


                double score = result.Item1;
                string missing = result.Item2;
                string suggestions = result.Item3;


                // Prevent duplicate
                await connection.ExecuteAsync(
                @"DELETE FROM ResumeScores
                  WHERE CandidateId=@CandidateId
                  AND JobId=@JobId",
                new
                {
                    CandidateId = candidateId,
                    JobId = job.Id
                });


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


                // Track best match
                if (score > bestScore)
                {
                    bestScore = score;
                    bestJob = job.Title;
                }
            }



            return Ok(new
            {
                message = "Resume uploaded and analyzed successfully",
                candidateId,
                bestMatch = bestJob,
                matchScore = Math.Round(bestScore, 2)
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                message = "Resume upload failed",
                error = ex.Message
            });
        }
    }



    // ======================================================
    // 2. Manual ATS Match
    // ======================================================
    [HttpPost("match")]
    public async Task<IActionResult> MatchResume(
        [FromForm] int candidateId,
        [FromForm] int jobId)
    {
        try
        {
            using var connection =
                _db.CreateConnection();


            var candidate =
                await connection.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT ExtractedText FROM Candidates WHERE Id=@Id",
                new { Id = candidateId });

            var job =
                await connection.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT RequiredSkills FROM JobDescriptions WHERE Id=@Id",
                new { Id = jobId });


            if (candidate == null || job == null)
                return BadRequest("Invalid candidate or job");


            var result =
                _atsService.CalculateScore(
                Convert.ToString(candidate.ExtractedText) ?? "",
                Convert.ToString(job.RequiredSkills) ?? "");


            await connection.ExecuteAsync(
            @"DELETE FROM ResumeScores
              WHERE CandidateId=@CandidateId
              AND JobId=@JobId",
            new { CandidateId = candidateId, JobId = jobId });


            await connection.ExecuteAsync(
            @"INSERT INTO ResumeScores
            (CandidateId, JobId, MatchPercentage, MissingKeywords, Suggestions)
            VALUES
            (@CandidateId, @JobId, @Score, @Missing, @Suggestions)",
            new
            {
                CandidateId = candidateId,
                JobId = jobId,
                Score = result.Item1,
                Missing = result.Item2,
                Suggestions = result.Item3
            });


            return Ok(new
            {
                candidateId,
                jobId,
                score = result.Item1,
                missing = result.Item2,
                suggestions = result.Item3
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }



    // ======================================================
    // 3. AI Score
    // ======================================================
    [HttpPost("openrouter-score")]
    public async Task<IActionResult> OpenRouterScore(
        [FromForm] int candidateId,
        [FromForm] int jobId)
    {
        try
        {
            using var connection =
                _db.CreateConnection();


            var candidate =
                await connection.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT ExtractedText FROM Candidates WHERE Id=@Id",
                new { Id = candidateId });

            var job =
                await connection.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT RequiredSkills FROM JobDescriptions WHERE Id=@Id",
                new { Id = jobId });


            if (candidate == null || job == null)
                return BadRequest("Invalid candidate or job");


            var aiScore =
                await _openRouter.CalculateAIScore(
                Convert.ToString(candidate.ExtractedText) ?? "",
                Convert.ToString(job.RequiredSkills) ?? "");


            return Ok(new
            {
                candidateId,
                jobId,
                aiScore
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }



    // ======================================================
    // Resume Text Extraction
    // ======================================================
    private string ExtractText(string filePath, string extension)
    {
        try
        {
            string text = "";

            if (extension == ".pdf")
            {
                using var pdf = PdfDocument.Open(filePath);

                foreach (var page in pdf.GetPages())
                    text += page.Text + " ";
            }
            else if (extension == ".docx")
            {
                using var doc =
                    WordprocessingDocument.Open(filePath, false);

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