using System.Text.Json;
using System.Text.RegularExpressions;
using AxiForge.Domain.Entities;

namespace AxiForge.Domain;

public static class ProblemAuthoringValidation
{
    public static List<string> Validate(CodingProblem problem, bool publication)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(problem.Title)) errors.Add("Title is required.");
        if (string.IsNullOrWhiteSpace(problem.Topic)) errors.Add("Topic is required.");
        if (!Regex.IsMatch(problem.Slug ?? "", "^[a-z0-9]+(?:-[a-z0-9]+)*$") || (problem.Slug?.Length ?? 0) > 140)
            errors.Add("Slug must use lowercase letters, digits and hyphens, at most 140 characters.");
        if (problem.Title.Length > 180 || problem.Topic.Length > 120 ||
            new[] { problem.Tags, problem.ClassTags, problem.CompanyTags }.Any(x => x.Length > 500))
            errors.Add("Title is limited to 180 characters, topic to 120 and each tag field to 500.");
        if (problem.Difficulty is not ("Easy" or "Medium" or "Hard")) errors.Add("Choose Easy, Medium or Hard.");
        if (problem.TimeLimitMilliseconds is < 100 or > 10000) errors.Add("Time limit must be 100–10000 ms.");
        if (problem.MemoryLimitKb is < 16384 or > 524288) errors.Add("Memory limit must be 16384–524288 KB.");
        var tests = problem.TestCases;
        if (tests.Count > 100) errors.Add("At most 100 test cases are allowed.");
        if (tests.Any(t => t.Order < 1) || tests.Select(t => t.Order).Distinct().Count() != tests.Count)
            errors.Add("Test case order must contain unique positive numbers.");
        if (tests.Any(t => t.Input is null || t.ExpectedOutput is null || t.Input.Length > 100000 || t.ExpectedOutput.Length > 100000))
            errors.Add("Each test input/output must be non-null and at most 100000 characters.");
        if (tests.GroupBy(t => t.Input).Any(g => g.Select(t => t.ExpectedOutput).Distinct().Count() > 1))
            errors.Add("Identical inputs cannot have conflicting expected outputs.");
        if (!string.IsNullOrWhiteSpace(problem.StarterCodeByLanguage))
        {
            try
            {
                var starters = JsonSerializer.Deserialize<Dictionary<string, string>>(problem.StarterCodeByLanguage);
                if (starters is null || starters.Count == 0 || starters.Any(x =>
                    x.Key is not ("python" or "csharp" or "javascript" or "java" or "cpp") || string.IsNullOrWhiteSpace(x.Value)))
                    errors.Add("Starter code JSON must map supported language names to nonempty code.");
            }
            catch (JsonException) { errors.Add("Starter code must be a JSON object mapping languages to code strings."); }
        }
        if (publication)
        {
            if (new[] { problem.Description, problem.InputFormat, problem.OutputFormat, problem.Constraints, problem.Examples, problem.Explanation }.Any(string.IsNullOrWhiteSpace))
                errors.Add("Publication requires a statement, input/output format, constraints, examples and explanation.");
            if (string.IsNullOrWhiteSpace(problem.StarterCodeByLanguage)) errors.Add("Publication requires language starter code.");
            if (!tests.Any(t => !t.IsHidden)) errors.Add("Publication requires at least one sample case.");
            if (!tests.Any(t => t.IsHidden)) errors.Add("Publication requires at least one hidden case.");
        }
        return errors;
    }
}
