using System.Text.RegularExpressions;

public class ATSService
{
    public (double score, string missing, string suggestions)
    CalculateScore(string resumeText, string requiredSkills)
    {
        try
        {
            // Safety checks
            if (string.IsNullOrWhiteSpace(resumeText))
            {
                return (0, "", "Resume text is empty");
            }

            if (string.IsNullOrWhiteSpace(requiredSkills))
            {
                return (0, "", "No required skills defined for job");
            }

            // Tokenize resume
            var resumeTokens = Tokenize(resumeText);

            // Tokenize required skills
            var requiredTokens =
                requiredSkills
                .Split(',')
                .Select(s => s.Trim().ToLower())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct()
                .ToList();

            // CRITICAL FIX: prevent divide by zero
            if (requiredTokens.Count == 0)
            {
                return (0, "", "No valid required skills found");
            }

            double matchedScore = 0;

            List<string> missingSkills = new();

            foreach (var skill in requiredTokens)
            {
                if (resumeTokens.Contains(skill))
                {
                    matchedScore += 1;
                }
                else
                {
                    bool similarFound =
                        resumeTokens.Any(token =>
                            CalculateSimilarity(token, skill) >= 0.75);

                    if (similarFound)
                    {
                        matchedScore += 0.8;
                    }
                    else
                    {
                        missingSkills.Add(skill);
                    }
                }
            }

            // Calculate percentage safely
            double percentage =
                (matchedScore / requiredTokens.Count) * 100;

            // Bonus scoring
            percentage += CalculateBonus(resumeText);

            // Clamp score between 0 and 100
            percentage = Math.Max(0, Math.Min(100, percentage));

            string suggestions =
                missingSkills.Count > 0
                ? "Consider adding: " + string.Join(", ", missingSkills)
                : "Excellent match!";

            return (
                Math.Round(percentage, 2),
                string.Join(", ", missingSkills),
                suggestions
            );
        }
        catch
        {
            return (0, "", "ATS calculation failed");
        }
    }

    private HashSet<string> Tokenize(string text)
    {
        return Regex
            .Split(text.ToLower(), @"\W+")
            .Where(word => word.Length > 2)
            .ToHashSet();
    }

    private double CalculateSimilarity(string a, string b)
    {
        int distance = LevenshteinDistance(a, b);

        int maxLength = Math.Max(a.Length, b.Length);

        if (maxLength == 0)
            return 1.0;

        return 1.0 - (double)distance / maxLength;
    }

    private int LevenshteinDistance(string s, string t)
    {
        int[,] d =
            new int[s.Length + 1, t.Length + 1];

        for (int i = 0; i <= s.Length; i++)
            d[i, 0] = i;

        for (int j = 0; j <= t.Length; j++)
            d[0, j] = j;

        for (int i = 1; i <= s.Length; i++)
        {
            for (int j = 1; j <= t.Length; j++)
            {
                int cost =
                    s[i - 1] == t[j - 1] ? 0 : 1;

                d[i, j] = Math.Min(
                    Math.Min(
                        d[i - 1, j] + 1,
                        d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost);
            }
        }

        return d[s.Length, t.Length];
    }

    private double CalculateBonus(string resumeText)
    {
        double bonus = 0;

        var text = resumeText.ToLower();

        if (text.Contains("experience"))
            bonus += 5;

        if (text.Contains("project"))
            bonus += 5;

        if (text.Contains("developed"))
            bonus += 3;

        if (text.Contains("implemented"))
            bonus += 3;

        return bonus;
    }
}