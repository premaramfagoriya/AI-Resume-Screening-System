using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

public class OpenRouterService
{
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly string _url =
        "https://openrouter.ai/api/v1/chat/completions";


    public OpenRouterService(IConfiguration config)
    {
        _http = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(5)
        };

        _apiKey = config["OpenRouter:ApiKey"];

        _http.DefaultRequestHeaders.Clear();

        _http.DefaultRequestHeaders.Add(
            "Authorization",
            $"Bearer {_apiKey}");

        _http.DefaultRequestHeaders.Add(
            "HTTP-Referer",
            "http://localhost");

        _http.DefaultRequestHeaders.Add(
            "X-Title",
            "AI Resume ATS");
    }



    // ======================================================
    // Generic AI Call Method
    // ======================================================
    private async Task<string> CallAI(string prompt)
    {
        try
        {
            var body = new
            {
                model = "nvidia/nemotron-3-nano-30b-a3b:free",

                messages = new[]
                {
                    new
                    {
                        role = "user",
                        content = prompt
                    }
                },

                temperature = 0.2
            };

            var json =
                JsonSerializer.Serialize(body);

            var content =
                new StringContent(
                    json,
                    Encoding.UTF8,
                    "application/json");

            var response =
                await _http.PostAsync(_url, content);

            var responseString =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                return "";

            using var doc =
                JsonDocument.Parse(responseString);

            return doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? "";
        }
        catch
        {
            return "";
        }
    }



    // ======================================================
    // AI ATS SCORE
    // ======================================================
    public async Task<double> CalculateAIScore(
        string resumeText,
        string jobDescription)
    {
        try
        {
            var prompt = $"""
You are an ATS system.

Analyze resume match with job description.

Return ONLY a number between 0 and 100.

Job Description:
{jobDescription}

Resume:
{resumeText}
""";

            var result =
                await CallAI(prompt);

            var match =
                Regex.Match(result, @"\d+");

            if (match.Success)
                return double.Parse(match.Value);

            return 0;
        }
        catch
        {
            return 0;
        }
    }



    // ======================================================
    // AI RESUME FEEDBACK
    // ======================================================
    public async Task<string> GetResumeFeedback(string resumeText)
    {
        var prompt = $"""
You are an expert ATS resume reviewer.

Analyze this resume and provide feedback.

Resume:
{resumeText}

Return response in this format:

Strengths:
- ...

Weaknesses:
- ...

Missing Skills:
- ...

Suggestions:
- ...
""";

        var result =
            await CallAI(prompt);

        return string.IsNullOrWhiteSpace(result)
            ? "AI feedback unavailable."
            : result;
    }

    // Suggest best role based on resume
    public async Task<string> SuggestBestRole(string resumeText)
    {
        var prompt = $"""
You are an AI career advisor.

Based on this resume, suggest the most suitable professional job title.

Return ONLY the job title.
Do NOT explain.

Resume:
{resumeText}
""";

        var result = await CallAI(prompt);

        return string.IsNullOrWhiteSpace(result)
            ? "Software Developer"
            : result.Trim();
    }

    // ======================================================
    // AI INTERVIEW QUESTIONS GENERATOR
    // ======================================================
    public async Task<string> GenerateInterviewQuestions(
        string resumeText)
    {
        var prompt = $"""
You are a technical interviewer.

Based on this resume, generate 5 interview questions.

Resume:
{resumeText}

Return questions in bullet format.
""";

        var result =
            await CallAI(prompt);

        return string.IsNullOrWhiteSpace(result)
            ? "Interview questions unavailable."
            : result;
    }
}