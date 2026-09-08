namespace AxiCore.Security;

public static class ProductionSecretGuard
{
    private static readonly string[] UnsafeFragments =
    {
        "THIS_IS_SUPER_SECRET", "Password=postgres", "changeme", "development", "localhost"
    };

    /// <summary>
    /// Validates data for ProductionSecretGuard.
    /// </summary>
    public static void Validate(bool isProduction, params (string Name, string? Value, int MinimumLength)[] secrets)
    {
        if (!isProduction) return;

        var failures = secrets
            .Where(x => string.IsNullOrWhiteSpace(x.Value)
                || x.Value!.Length < x.MinimumLength
                || UnsafeFragments.Any(fragment => x.Value.Contains(fragment, StringComparison.OrdinalIgnoreCase)))
            .Select(x => x.Name)
            .ToArray();

        if (failures.Length > 0)
        {
            throw new InvalidOperationException(
                $"Production secret validation failed for: {string.Join(", ", failures)}. " +
                "Provide values through the deployment secret store/environment; production refuses unsafe defaults.");
        }
    }
}
