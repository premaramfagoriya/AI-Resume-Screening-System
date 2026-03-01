using Microsoft.AspNetCore.Mvc;
using Dapper;

[ApiController]
[Route("api/[controller]")]
public class CandidateController : ControllerBase
{
    private readonly DbHelper _db;
    private readonly OpenRouterService _openRouter;

    public CandidateController(
        DbHelper db,
        OpenRouterService openRouter)
    {
        _db = db;
        _openRouter = openRouter;
    }



    // ======================================================
    // Get Candidate Full Profile
    // ======================================================
    [HttpGet("{candidateId}")]
    public async Task<IActionResult> GetCandidateProfile(int candidateId)
    {
        try
        {
            using var connection =
                _db.CreateConnection();


            // Candidate basic info
            var candidate =
                await connection.QueryFirstOrDefaultAsync<dynamic>(
                @"SELECT
                    Id,
                    Name,
                    Email,
                    ResumeFilePath
                  FROM Candidates
                  WHERE Id=@Id",
                new { Id = candidateId });


            if (candidate == null)
                return NotFound("Candidate not found");



            // Applied jobs with ATS score
            var jobs =
                await connection.QueryAsync<dynamic>(
                @"SELECT
                    j.Id AS JobId,
                    j.Title,
                    rs.MatchPercentage,
                    rs.MissingKeywords,
                    rs.Suggestions
                FROM ResumeScores rs
                INNER JOIN JobDescriptions j
                    ON rs.JobId = j.Id
                WHERE rs.CandidateId=@CandidateId
                ORDER BY rs.MatchPercentage DESC",
                new { CandidateId = candidateId });



            return Ok(new
            {
                candidate,
                appliedJobs = jobs
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                message = "Failed to load profile",
                error = ex.Message
            });
        }
    }



    // ======================================================
    // AI Resume Feedback
    // ======================================================
    [HttpGet("feedback/{candidateId}")]
    public async Task<IActionResult> GetResumeFeedback(int candidateId)
    {
        try
        {
            using var connection =
                _db.CreateConnection();


            var resumeText =
                await connection.QueryFirstOrDefaultAsync<string>(
                @"SELECT ExtractedText
                  FROM Candidates
                  WHERE Id=@Id",
                new { Id = candidateId });


            if (string.IsNullOrWhiteSpace(resumeText))
                return NotFound("Resume not found");


            var feedback =
                await _openRouter
                .GetResumeFeedback(resumeText);


            return Ok(new
            {
                candidateId,
                feedback
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                message = "Feedback generation failed",
                error = ex.Message
            });
        }
    }



    // ======================================================
    // AI Interview Questions
    // ======================================================
    [HttpGet("questions/{candidateId}")]
    public async Task<IActionResult> GetInterviewQuestions(int candidateId)
    {
        try
        {
            using var connection =
                _db.CreateConnection();


            var resumeText =
                await connection.QueryFirstOrDefaultAsync<string>(
                @"SELECT ExtractedText
                  FROM Candidates
                  WHERE Id=@Id",
                new { Id = candidateId });


            if (string.IsNullOrWhiteSpace(resumeText))
                return NotFound("Resume not found");


            var questions =
                await _openRouter
                .GenerateInterviewQuestions(resumeText);


            return Ok(new
            {
                candidateId,
                questions
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                message = "Question generation failed",
                error = ex.Message
            });
        }
    }



    // ======================================================
    // Resume PDF Viewer
    // ======================================================
    [HttpGet("resume/{candidateId}")]
    public async Task<IActionResult> GetResumeFile(int candidateId)
    {
        try
        {
            using var connection =
                _db.CreateConnection();


            var path =
                await connection.QueryFirstOrDefaultAsync<string>(
                @"SELECT ResumeFilePath
                  FROM Candidates
                  WHERE Id=@Id",
                new { Id = candidateId });


            if (string.IsNullOrWhiteSpace(path) ||
                !System.IO.File.Exists(path))
                return NotFound("Resume file not found");


            var bytes =
                await System.IO.File
                .ReadAllBytesAsync(path);


            Response.Headers.Add(
               "Content-Disposition",
               "inline; filename=resume.pdf");

            return File(
                bytes,
                "application/pdf");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                message = "Failed to load resume",
                error = ex.Message
            });
        }
    }

}