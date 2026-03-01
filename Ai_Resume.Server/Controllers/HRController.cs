using Microsoft.AspNetCore.Mvc;
using Dapper;
using Microsoft.AspNetCore.Authorization;

[Authorize(Roles = "HR,Recruiter")]
[ApiController]
[Route("api/[controller]")]
public class HRController : ControllerBase
{
    private readonly DbHelper _db;
    private readonly ATSService _atsService;
    private readonly OpenRouterService _openRouter;

    public HRController(
        DbHelper db,
        ATSService atsService,
        OpenRouterService openRouter)
    {
        _db = db;
        _atsService = atsService;
        _openRouter = openRouter;
    }


    // ======================================================
    // GET HR Ranking (Fetch from DB OR Calculate if missing)
    // GET: api/hr/ranking/{jobId}
    // ======================================================
    [HttpGet("ranking/{jobId}")]
    public async Task<IActionResult> GetRanking(
        int jobId,
        string search = "",
        string status = "",
        int minScore = 0)
    {
        try
        {
            using var connection = _db.CreateConnection();
            connection.Open();

            // ==================================================
            // STEP 1: Check if scores already exist
            // ==================================================
            var scoreCount = await connection.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*)
                  FROM ResumeScores
                  WHERE JobId=@JobId",
                new { JobId = jobId });


            // ==================================================
            // STEP 2: If NOT exist → Calculate and Insert
            // ==================================================
            if (scoreCount == 0)
            {
                var job = await connection.QueryFirstOrDefaultAsync<dynamic>(
                    @"SELECT RequiredSkills
                      FROM JobDescriptions
                      WHERE Id=@Id",
                    new { Id = jobId });

                if (job == null)
                    return NotFound("Job not found");


                var candidates = await connection.QueryAsync<dynamic>(
                    @"SELECT Id, ExtractedText
                      FROM Candidates");


                foreach (var candidate in candidates)
                {
                    string resumeText =
                        Convert.ToString(candidate.ExtractedText) ?? "";

                    // ATS Score
                    var atsResult =
                        _atsService.CalculateScore(
                            resumeText,
                            job.RequiredSkills);

                    double atsScore = atsResult.Item1;
                    string missing = atsResult.Item2;
                    string suggestions = atsResult.Item3;

                    // AI Score
                    double aiScore =
                        await _openRouter.CalculateAIScore(
                            resumeText,
                            job.RequiredSkills);

                    // Final Score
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
                        });
                }
            }


            // ==================================================
            // STEP 3: Fetch Ranking from DB (FAST)
            // ==================================================
            var sql = @"
                SELECT
                    c.Id AS CandidateId,
                    c.Name,
                    c.Email,
                    rs.MatchPercentage,
                    rs.AIScore,
                    rs.FinalScore,
                    rs.Status
                FROM ResumeScores rs
                INNER JOIN Candidates c
                    ON rs.CandidateId = c.Id
                WHERE rs.JobId = @JobId
                AND (@Search='' OR c.Name LIKE '%' + @Search + '%')
                AND (@Status='' OR rs.Status=@Status)
                AND rs.MatchPercentage >= @MinScore
                ORDER BY rs.FinalScore DESC";


            var result = await connection.QueryAsync(
                sql,
                new
                {
                    JobId = jobId,
                    Search = search,
                    Status = status,
                    MinScore = minScore
                });

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                success = false,
                message = ex.Message
            });
        }
    }



    // ======================================================
    // UPDATE STATUS
    // PUT: api/hr/status
    // ======================================================
    [HttpPut("status")]
    public async Task<IActionResult> UpdateStatus(
        int candidateId,
        int jobId,
        string status)
    {
        try
        {
            using var connection = _db.CreateConnection();

            var rows = await connection.ExecuteAsync(
                @"UPDATE ResumeScores
                  SET Status=@Status
                  WHERE CandidateId=@CandidateId
                  AND JobId=@JobId",
                new
                {
                    CandidateId = candidateId,
                    JobId = jobId,
                    Status = status
                });

            if (rows == 0)
                return NotFound("Record not found");

            return Ok(new
            {
                success = true,
                message = "Status updated successfully"
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
}



// prevous working proper

//using Microsoft.AspNetCore.Mvc;
//using Dapper;

//[ApiController]
//[Route("api/[controller]")]
//public class HRController : ControllerBase
//{
//    private readonly DbHelper _db;

//    public HRController(DbHelper db)
//    {
//        _db = db;
//    }

//    // ======================================================
//    // GET Candidates with Search and Filter
//    // ======================================================
//    [HttpGet("ranking/{jobId}")]
//    public async Task<IActionResult> GetRanking(
//        int jobId,
//        string search = "",
//        string status = "",
//        int minScore = 0)
//    {
//        try
//        {
//            using var connection = _db.CreateConnection();

//            var sql = @"
//            SELECT
//                c.Id AS CandidateId,
//                c.Name,
//                c.Email,
//                rs.MatchPercentage,
//                rs.Status
//            FROM ResumeScores rs
//            INNER JOIN Candidates c
//                ON rs.CandidateId = c.Id
//            WHERE rs.JobId = @JobId
//            AND (@Search='' OR c.Name LIKE '%' + @Search + '%')
//            AND (@Status='' OR rs.Status=@Status)
//            AND rs.MatchPercentage >= @MinScore
//            ORDER BY rs.MatchPercentage DESC";

//            var result = await connection.QueryAsync(
//                sql,
//                new
//                {
//                    JobId = jobId,
//                    Search = search,
//                    Status = status,
//                    MinScore = minScore
//                });

//            return Ok(result);
//        }
//        catch (Exception ex)
//        {
//            return StatusCode(500, ex.Message);
//        }
//    }


//    // ======================================================
//    // UPDATE STATUS
//    // ======================================================
//    [HttpPut("status")]
//    public async Task<IActionResult> UpdateStatus(
//        int candidateId,
//        int jobId,
//        string status)
//    {
//        try
//        {
//            using var connection = _db.CreateConnection();

//            await connection.ExecuteAsync(
//                @"UPDATE ResumeScores
//                  SET Status=@Status
//                  WHERE CandidateId=@CandidateId
//                  AND JobId=@JobId",
//                new
//                {
//                    CandidateId = candidateId,
//                    JobId = jobId,
//                    Status = status
//                });

//            return Ok("Status updated");
//        }
//        catch (Exception ex)
//        {
//            return StatusCode(500, ex.Message);
//        }
//    }
//}