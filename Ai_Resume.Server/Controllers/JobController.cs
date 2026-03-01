using Microsoft.AspNetCore.Mvc;
using Dapper;
using System.Data;

[ApiController]
[Route("api/[controller]")]
public class JobController : ControllerBase
{
    private readonly DbHelper _db;
    private readonly ATSService _atsService;
    private readonly OpenRouterService _openRouter;

    public JobController(
        DbHelper db,
        ATSService atsService,
        OpenRouterService openRouter)
    {
        _db = db;
        _atsService = atsService;
        _openRouter = openRouter;
    }


    // ======================================================
    // CREATE JOB + AUTO SCORE ALL CANDIDATES
    // POST: api/job/create
    // ======================================================
    [HttpPost("create")]
    public async Task<IActionResult> CreateJob([FromBody] JobDescriptions job)
    {
        if (job == null)
            return BadRequest(new { success = false, message = "Invalid job data" });

        if (string.IsNullOrWhiteSpace(job.Title))
            return BadRequest(new { success = false, message = "Job title is required" });

        if (string.IsNullOrWhiteSpace(job.RequiredSkills))
            return BadRequest(new { success = false, message = "Required skills are required" });

        try
        {
            using var connection = _db.CreateConnection();
            connection.Open();

            using var transaction = connection.BeginTransaction();

            // Insert Job
            var jobId = await connection.ExecuteScalarAsync<int>(
                @"INSERT INTO JobDescriptions
                  (Title, Description, RequiredSkills, ExperienceRequired)
                  OUTPUT INSERTED.Id
                  VALUES
                  (@Title, @Description, @RequiredSkills, @ExperienceRequired)",
                new
                {
                    job.Title,
                    job.Description,
                    job.RequiredSkills,
                    job.ExperienceRequired
                },
                transaction);


            // Get Candidates
            var candidates = await connection.QueryAsync<dynamic>(
                @"SELECT Id, ExtractedText FROM Candidates",
                transaction: transaction);


            // Score each candidate
            foreach (var candidate in candidates)
            {
                string resumeText = Convert.ToString(candidate.ExtractedText) ?? "";

                var atsResult = _atsService.CalculateScore(
                    resumeText,
                    job.RequiredSkills);

                double atsScore = atsResult.Item1;
                string missing = atsResult.Item2;
                string suggestions = atsResult.Item3;

                double aiScore =
                    await _openRouter.CalculateAIScore(
                        resumeText,
                        job.RequiredSkills);

                double finalScore =
                    (atsScore * 0.7) +
                    (aiScore * 0.3);

                await connection.ExecuteAsync(
                    @"INSERT INTO ResumeScores
                    (
                        CandidateId,
                        JobId,
                        MatchPercentage,
                        MissingKeywords,
                        Suggestions,
                        AIScore,
                        FinalScore,
                        Status,
                        CreatedAt
                    )
                    VALUES
                    (
                        @CandidateId,
                        @JobId,
                        @MatchPercentage,
                        @MissingKeywords,
                        @Suggestions,
                        @AIScore,
                        @FinalScore,
                        'Pending',
                        GETDATE()
                    )",
                    new
                    {
                        CandidateId = candidate.Id,
                        JobId = jobId,
                        MatchPercentage = atsScore,
                        MissingKeywords = missing,
                        Suggestions = suggestions,
                        AIScore = aiScore,
                        FinalScore = finalScore
                    },
                    transaction);
            }

            transaction.Commit();

            return Ok(new
            {
                success = true,
                message = "Job created and candidates scored successfully",
                jobId
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                success = false,
                message = "Job creation failed",
                error = ex.Message
            });
        }
    }


    // ======================================================
    // GET ALL JOBS
    // GET: api/job/all
    // ======================================================
    [HttpGet("all")]
    public async Task<IActionResult> GetAllJobs()
    {
        try
        {
            using var connection = _db.CreateConnection();

            var jobs = await connection.QueryAsync<JobDescriptions>(
                @"SELECT
                    Id,
                    Title,
                    Description,
                    RequiredSkills,
                    ExperienceRequired
                  FROM JobDescriptions
                  ORDER BY Id DESC");

            return Ok(jobs);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                success = false,
                message = "Failed to fetch jobs",
                error = ex.Message
            });
        }
    }


    // ======================================================
    // GET JOB BY ID
    // GET: api/job/{id}
    // ======================================================
    [HttpGet("{id}")]
    public async Task<IActionResult> GetJob(int id)
    {
        try
        {
            using var connection = _db.CreateConnection();

            var job = await connection.QueryFirstOrDefaultAsync<JobDescriptions>(
                @"SELECT
                    Id,
                    Title,
                    Description,
                    RequiredSkills,
                    ExperienceRequired
                  FROM JobDescriptions
                  WHERE Id=@Id",
                new { Id = id });

            if (job == null)
                return NotFound(new
                {
                    success = false,
                    message = "Job not found"
                });

            return Ok(job);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                success = false,
                message = "Failed to fetch job",
                error = ex.Message
            });
        }
    }


    // ======================================================
    // UPDATE JOB
    // PUT: api/job/update/{id}
    // ======================================================
    [HttpPut("update/{id}")]
    public async Task<IActionResult> UpdateJob(int id, [FromBody] JobDescriptions job)
    {
        if (job == null)
            return BadRequest(new { success = false, message = "Invalid job data" });

        try
        {
            using var connection = _db.CreateConnection();

            var rows = await connection.ExecuteAsync(
                @"UPDATE JobDescriptions
                  SET
                    Title=@Title,
                    Description=@Description,
                    RequiredSkills=@RequiredSkills,
                    ExperienceRequired=@ExperienceRequired
                  WHERE Id=@Id",
                new
                {
                    Id = id,
                    job.Title,
                    job.Description,
                    job.RequiredSkills,
                    job.ExperienceRequired
                });

            if (rows == 0)
                return NotFound(new
                {
                    success = false,
                    message = "Job not found"
                });

            return Ok(new
            {
                success = true,
                message = "Job updated successfully"
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                success = false,
                message = "Update failed",
                error = ex.Message
            });
        }
    }


    // ======================================================
    // DELETE JOB (FULLY FIXED)
    // DELETE: api/job/delete/{id}
    // ======================================================
    [HttpDelete("delete/{id}")]
    public async Task<IActionResult> DeleteJob(int id)
    {
        try
        {
            using var connection = _db.CreateConnection();
            connection.Open();

            using var transaction = connection.BeginTransaction();

            // Delete ResumeScores first (FK fix)
            await connection.ExecuteAsync(
                @"DELETE FROM ResumeScores WHERE JobId=@JobId",
                new { JobId = id },
                transaction);


            // Delete Job
            var rows = await connection.ExecuteAsync(
                @"DELETE FROM JobDescriptions WHERE Id=@Id",
                new { Id = id },
                transaction);


            if (rows == 0)
            {
                transaction.Rollback();

                return NotFound(new
                {
                    success = false,
                    message = "Job not found"
                });
            }

            transaction.Commit();

            return Ok(new
            {
                success = true,
                message = "Job deleted successfully"
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                success = false,
                message = "Delete failed",
                error = ex.Message
            });
        }
    }
}