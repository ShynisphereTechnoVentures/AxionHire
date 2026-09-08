using System.Text.Json;
using AxiForge.Domain.Entities;
using AxiForge.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiForge.API.Seed;

public static class AxiForgePracticeSeeder
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Performs the seed operation for AxiForgePracticeSeeder.
    /// </summary>
    public static async Task SeedAsync(
        AxiForgeDbContext context,
        CancellationToken cancellationToken = default)
    {
        foreach (var seed in Problems)
        {
            var problem = await context.CodingProblems
                .Include(x => x.TestCases)
                .FirstOrDefaultAsync(x => x.Slug == seed.Slug, cancellationToken);

            if (problem == null)
            {
                problem = new CodingProblem
                {
                    Id = Guid.NewGuid(),
                    Slug = seed.Slug,
                    CreatedAt = DateTime.UtcNow
                };
                context.CodingProblems.Add(problem);
            }
            else
            {
                // Seed data is append-only: never rewrite production practice history on startup.
                continue;
            }

            problem.Title = seed.Title;
            problem.Description = seed.Description;
            problem.InputFormat = seed.InputFormat;
            problem.OutputFormat = seed.OutputFormat;
            problem.Constraints = seed.Constraints;
            problem.Examples = seed.Examples;
            problem.Explanation = seed.Explanation;
            problem.Difficulty = seed.Difficulty;
            problem.Topic = seed.Topic;
            problem.Tags = seed.Tags;
            problem.ClassTags = "Foundation,CSharp";
            problem.CompanyTags = "AxiForge";
            problem.StarterCode = seed.StarterCode;
            problem.StarterCodeByLanguage = JsonSerializer.Serialize(
                new Dictionary<string, string>
                {
                    ["csharp"] = seed.StarterCode,
                    ["local"] = seed.StarterCode
                },
                JsonOptions);
            problem.ExpectedOutput = seed.TestCases.FirstOrDefault()?.ExpectedOutput ?? string.Empty;
            problem.TimeLimitMilliseconds = 1000;
            problem.MemoryLimitKb = 262144;
            problem.IsPublished = true;
            problem.ApprovalStatus = "Approved";
            problem.ApprovedAt = DateTime.UtcNow;
            problem.ApprovedBy = "AxiForge seed";
            problem.RejectionReason = string.Empty;
            problem.TestCases = seed.TestCases
                .Select((testCase, index) => new CodingTestCase
                {
                    Id = Guid.NewGuid(),
                    Problem = problem,
                    Input = testCase.Input,
                    ExpectedOutput = testCase.ExpectedOutput,
                    IsHidden = testCase.IsHidden,
                    Order = index + 1
                })
                .ToList();
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static readonly IReadOnlyList<ProblemSeed> Problems =
    [
        new(
            "csharp-welcome-badge",
            "Welcome Badge",
            "Read a student name and print a friendly welcome message.",
            "One line containing the student's name.",
            "Print exactly one welcome sentence.",
            "1 <= name length <= 40",
            Example("Anu", "Welcome, Anu!"),
            "Store the input in a string variable and use string interpolation or concatenation.",
            "Easy",
            "C# Basics",
            "variables,input,output,csharp,20xp",
            Starter("Read one line and print the welcome message."),
            [
                Case("Anu", "Welcome, Anu!"),
                Case("Rahul", "Welcome, Rahul!"),
                Case("Maya", "Welcome, Maya!", hidden: true),
                Case("Dev", "Welcome, Dev!", hidden: true)
            ]),
        new(
            "csharp-profile-card",
            "Profile Card",
            "Read a name, age, and course, then print them as a simple profile card.",
            Lines(
                "Line 1: name",
                "Line 2: age",
                "Line 3: course"),
            Lines(
                "Name: <name>",
                "Age: <age>",
                "Course: <course>"),
            "1 <= age <= 120",
            Example("Anu\n21\n.NET", "Name: Anu\nAge: 21\nCourse: .NET"),
            "Read each value separately and print three labelled lines.",
            "Easy",
            "C# Basics",
            "variables,input,output,csharp,20xp",
            Starter("Read three values and print the profile card."),
            [
                Case("Anu\n21\n.NET", "Name: Anu\nAge: 21\nCourse: .NET"),
                Case("Meera\n19\nCSharp", "Name: Meera\nAge: 19\nCourse: CSharp"),
                Case("Ishan\n24\nBackend", "Name: Ishan\nAge: 24\nCourse: Backend", hidden: true),
                Case("Sara\n22\nTesting", "Name: Sara\nAge: 22\nCourse: Testing", hidden: true)
            ]),
        new(
            "csharp-shop-total",
            "Shop Total",
            "Calculate the total price for an item using unit price and quantity.",
            Lines(
                "Line 1: integer unit price",
                "Line 2: integer quantity"),
            "Print the total amount as an integer.",
            "1 <= unit price, quantity <= 10000",
            Example("25\n4", "100"),
            "Convert both inputs to integers, multiply them, and print the result.",
            "Easy",
            "C# Basics",
            "variables,arithmetic,input,output,csharp,20xp",
            Starter("Read price and quantity, then print the total."),
            [
                Case("25\n4", "100"),
                Case("99\n2", "198"),
                Case("150\n7", "1050", hidden: true),
                Case("8\n125", "1000", hidden: true)
            ]),
        new(
            "csharp-sign-label",
            "Sign Label",
            "Classify an integer as positive, negative, or zero.",
            "One integer n.",
            "Print Positive, Negative, or Zero.",
            "-100000 <= n <= 100000",
            Example("-5", "Negative"),
            "Use if, else if, and else conditions.",
            "Easy",
            "Conditions",
            "if-else,conditions,numbers,csharp,20xp",
            Starter("Read an integer and classify its sign."),
            [
                Case("-5", "Negative"),
                Case("0", "Zero"),
                Case("18", "Positive", hidden: true),
                Case("-999", "Negative", hidden: true)
            ]),
        new(
            "csharp-score-message",
            "Score Message",
            "Print a short performance message for a score.",
            "One integer score from 0 to 100.",
            "Print Excellent for 90 or above, Good for 60 to 89, otherwise Keep Practicing.",
            "0 <= score <= 100",
            Example("74", "Good"),
            "Check the highest score band first, then the next band.",
            "Easy",
            "Conditions",
            "if-else,comparison,csharp,20xp",
            Starter("Read a score and print the matching message."),
            [
                Case("74", "Good"),
                Case("91", "Excellent"),
                Case("60", "Good", hidden: true),
                Case("42", "Keep Practicing", hidden: true)
            ]),
        new(
            "csharp-multiples-line",
            "Multiples Line",
            "Print the first k multiples of a number on one line.",
            Lines(
                "Line 1: integer n",
                "Line 2: integer k"),
            "Print k multiples of n separated by a single space.",
            "1 <= n <= 100, 1 <= k <= 20",
            Example("3\n5", "3 6 9 12 15"),
            "Use a loop and collect each multiple before printing.",
            "Easy",
            "Loops",
            "loops,multiplication,csharp,20xp",
            Starter("Read n and k, then print the first k multiples."),
            [
                Case("3\n5", "3 6 9 12 15"),
                Case("7\n4", "7 14 21 28"),
                Case("1\n6", "1 2 3 4 5 6", hidden: true),
                Case("12\n3", "12 24 36", hidden: true)
            ]),
        new(
            "csharp-even-sum",
            "Even Sum",
            "Calculate the sum of all even numbers from 1 to n.",
            "One integer n.",
            "Print the even-number sum.",
            "1 <= n <= 10000",
            Example("10", "30"),
            "Loop from 2 to n in steps of 2, or test each number with the remainder operator.",
            "Easy",
            "Loops",
            "loops,modulo,sum,csharp,20xp",
            Starter("Read n and print the sum of even values from 1 to n."),
            [
                Case("10", "30"),
                Case("7", "12"),
                Case("2", "2", hidden: true),
                Case("25", "156", hidden: true)
            ]),
        new(
            "csharp-clean-username",
            "Clean Username",
            "Create a lowercase username from a first and last name.",
            Lines(
                "Line 1: first name",
                "Line 2: last name"),
            "Print first.last in lowercase.",
            "Names contain letters only.",
            Example("Anu\nMenon", "anu.menon"),
            "Combine the names with a dot and call ToLower().",
            "Easy",
            "Strings",
            "strings,lowercase,variables,csharp,20xp",
            Starter("Read first and last name, then print first.last in lowercase."),
            [
                Case("Anu\nMenon", "anu.menon"),
                Case("JOHN\nSMITH", "john.smith"),
                Case("Maya\nRao", "maya.rao", hidden: true),
                Case("Dev\nKUMAR", "dev.kumar", hidden: true)
            ]),
        new(
            "csharp-vowel-count",
            "Vowel Count",
            "Count vowels in a word or short sentence.",
            "One line of text.",
            "Print the number of vowels. Count a, e, i, o, u in either case.",
            "1 <= text length <= 200",
            Example("Axionora", "5"),
            "Convert the text to lowercase and count characters that are vowels.",
            "Medium",
            "Strings",
            "strings,loops,counting,csharp,50xp",
            Starter("Read text and count vowels."),
            [
                Case("Axionora", "5"),
                Case("CSharp", "1"),
                Case("Education", "5", hidden: true),
                Case("SKY", "0", hidden: true)
            ]),
        new(
            "csharp-reverse-word",
            "Reverse Word",
            "Print a word in reverse order without using a built-in reverse helper.",
            "One word.",
            "Print the reversed word.",
            "1 <= word length <= 100",
            Example("code", "edoc"),
            "Loop from the last character down to the first character.",
            "Medium",
            "Strings",
            "strings,loops,reverse,csharp,50xp",
            Starter("Read a word and print it in reverse."),
            [
                Case("code", "edoc"),
                Case("AxiForge", "egroFixA"),
                Case("level", "level", hidden: true),
                Case("student", "tneduts", hidden: true)
            ]),
        new(
            "csharp-count-above-target",
            "Count Above Target",
            "Count how many numbers in a list are greater than a target value.",
            Lines(
                "Line 1: integer n",
                "Line 2: n space-separated integers",
                "Line 3: integer target"),
            "Print the count of numbers greater than target.",
            "1 <= n <= 1000",
            Example("5\n3 9 2 11 6\n6", "2"),
            "Split the number line, parse each value, and compare it with the target.",
            "Medium",
            "Arrays",
            "arrays,loops,counting,csharp,50xp",
            Starter("Read a list and count values above the target."),
            [
                Case("5\n3 9 2 11 6\n6", "2"),
                Case("4\n1 2 3 4\n0", "4"),
                Case("6\n10 10 9 11 12 8\n10", "2", hidden: true),
                Case("3\n5 5 5\n5", "0", hidden: true)
            ]),
        new(
            "csharp-running-balance",
            "Running Balance",
            "Print the account balance after each transaction.",
            Lines(
                "Line 1: starting balance",
                "Line 2: integer n",
                "Line 3: n space-separated transaction amounts"),
            "Print each balance after applying a transaction, separated by spaces.",
            "1 <= n <= 1000",
            Example("100\n3\n20 -10 5", "120 110 115"),
            "Keep a running total and append it after each transaction.",
            "Medium",
            "Arrays",
            "arrays,running-sum,loops,csharp,50xp",
            Starter("Read a starting balance and transactions, then print running balances."),
            [
                Case("100\n3\n20 -10 5", "120 110 115"),
                Case("0\n4\n5 5 -3 10", "5 10 7 17"),
                Case("50\n2\n-20 -30", "30 0", hidden: true),
                Case("200\n5\n10 10 10 -50 5", "210 220 230 180 185", hidden: true)
            ]),
        new(
            "csharp-largest-gap",
            "Largest Gap",
            "Find the difference between the largest and smallest numbers in a list.",
            Lines(
                "Line 1: integer n",
                "Line 2: n space-separated integers"),
            "Print max - min.",
            "1 <= n <= 1000",
            Example("5\n8 3 12 6 10", "9"),
            "Track the current minimum and maximum while reading the list.",
            "Medium",
            "Arrays",
            "arrays,min-max,csharp,50xp",
            Starter("Read numbers and print the largest gap."),
            [
                Case("5\n8 3 12 6 10", "9"),
                Case("4\n4 4 4 4", "0"),
                Case("6\n-5 10 0 3 -2 8", "15", hidden: true),
                Case("3\n100 20 70", "80", hidden: true)
            ]),
        new(
            "csharp-bill-tip",
            "Bill Tip",
            "Calculate a tip amount and final restaurant bill.",
            Lines(
                "Line 1: bill amount",
                "Line 2: tip percentage"),
            Lines(
                "Tip: <amount with 2 decimals>",
                "Total: <amount with 2 decimals>"),
            "0 <= percentage <= 100",
            Example("500\n10", "Tip: 50.00\nTotal: 550.00"),
            "Create a helper method or direct formula: tip = bill * percent / 100.",
            "Medium",
            "Methods",
            "methods,decimal,arithmetic,csharp,50xp",
            Starter("Read bill and percentage, then print tip and total."),
            [
                Case("500\n10", "Tip: 50.00\nTotal: 550.00"),
                Case("1200\n12.5", "Tip: 150.00\nTotal: 1350.00"),
                Case("99.99\n5", "Tip: 5.00\nTotal: 104.99", hidden: true),
                Case("250\n0", "Tip: 0.00\nTotal: 250.00", hidden: true)
            ]),
        new(
            "csharp-power-loop",
            "Power Loop",
            "Calculate base raised to exponent using a loop.",
            Lines(
                "Line 1: integer base value",
                "Line 2: non-negative integer exponent"),
            "Print the power result as an integer.",
            "0 <= exponent <= 20",
            Example("2\n5", "32"),
            "Start with result = 1 and multiply by the base exponent times.",
            "Medium",
            "Methods",
            "methods,loops,math,csharp,50xp",
            Starter("Read a base and exponent, then calculate the power with a loop."),
            [
                Case("2\n5", "32"),
                Case("3\n3", "27"),
                Case("9\n0", "1", hidden: true),
                Case("5\n4", "625", hidden: true)
            ])
    ];

    /// <summary>
    /// Performs the case operation for AxiForgePracticeSeeder.
    /// </summary>
    private static CodingTestCaseSeed Case(
        string input,
        string expectedOutput,
        bool hidden = false) =>
        new(input, expectedOutput, hidden);

    /// <summary>
    /// Performs the example operation for AxiForgePracticeSeeder.
    /// </summary>
    private static string Example(string input, string output) =>
        Lines("Input", input, string.Empty, "Output", output);

    /// <summary>
    /// Performs the lines operation for AxiForgePracticeSeeder.
    /// </summary>
    private static string Lines(params string[] lines) =>
        string.Join('\n', lines);

    /// <summary>
    /// Performs the starter operation for AxiForgePracticeSeeder.
    /// </summary>
    private static string Starter(string task) =>
        $$"""
        using System;
        using System.Linq;
        using System.Collections.Generic;

        public class Program
        {
            public static void Main()
            {
                // {{task}}
            }
        }
        """;

    private sealed record ProblemSeed(
        string Slug,
        string Title,
        string Description,
        string InputFormat,
        string OutputFormat,
        string Constraints,
        string Examples,
        string Explanation,
        string Difficulty,
        string Topic,
        string Tags,
        string StarterCode,
        IReadOnlyList<CodingTestCaseSeed> TestCases);

    private sealed record CodingTestCaseSeed(
        string Input,
        string ExpectedOutput,
        bool IsHidden);
}
