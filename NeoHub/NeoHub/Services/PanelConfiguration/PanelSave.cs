namespace NeoHub.Services.PanelConfiguration;

/// <summary>
/// The writes of one save. Everything is checked before the first write, so a check that fails leaves the panel as it
/// is. A refused write does not stop the others, except in a chain: after a refused write of the chain, the rest of it
/// is left out. The changes of the partitions and their zone maps are one, in an order in which a zone that moves is
/// never left without an enabled partition: a partition is enabled, zones are added, zones are taken off, a partition
/// is disabled.
/// </summary>
internal sealed class PanelSave
{
    private sealed record Step(string Name, Func<Task<SectionResult?>>? Check, Func<Task<SectionResult>>? Write, bool Chained);

    private readonly List<Step> _steps = [];

    /// <param name="check">Null when the write may be made, else the refusal.</param>
    public void Add(string name, Func<Task<SectionResult?>>? check, Func<Task<SectionResult>> write, bool chained = false) =>
        _steps.Add(new Step(name, check, write, chained));

    /// <summary>For a value that the save does not write, but that the user went by.</summary>
    public void AddCheck(string name, Func<Task<SectionResult?>> check) => _steps.Add(new Step(name, check, null, false));

    public async Task<SectionResult> RunAsync()
    {
        foreach (var step in _steps)
        {
            if (step.Check is null) continue;
            SectionResult? refusal;
            try
            {
                refusal = await step.Check();
            }
            catch (TimeoutException ex)
            {
                refusal = new SectionResult(false, ex.Message);
            }
            if (refusal is not null)
                return new(false, $"Nothing was written. {step.Name}: {refusal.ErrorMessage}");
        }

        List<string> written = [], refused = [], left = [];
        bool chainBroken = false;
        foreach (var step in _steps)
        {
            if (step.Write is null) continue;
            if (step.Chained && chainBroken)
            {
                left.Add(step.Name);
                continue;
            }

            SectionResult result;
            try
            {
                result = await step.Write();
            }
            catch (UnconfirmedWriteException ex) when (written.Count + refused.Count > 0)
            {
                throw new UnconfirmedWriteException($"{ex.Message}. Before that: {Describe(written, refused, left)}");
            }

            if (result.Success)
            {
                written.Add(step.Name);
                continue;
            }
            refused.Add($"{step.Name}: {result.ErrorMessage}");
            chainBroken |= step.Chained;
        }

        return refused.Count == 0 ? new(true) : new(false, Describe(written, refused, left));
    }

    private static string Describe(List<string> written, List<string> refused, List<string> left) =>
        string.Join(". ", new[]
        {
            refused.Count > 0 ? List(refused, "; ") : null,
            left.Count > 0 ? $"Therefore not written: {List(left, ", ")}" : null,
            written.Count > 0 ? $"Written: {List(written, ", ")}" : null,
        }.OfType<string>());

    private static string List(List<string> items, string separator) =>
        string.Join(separator, items.Take(5)) + (items.Count > 5 ? $" and {items.Count - 5} more" : "");
}

/// <summary>A write that the panel did not answer, so it is not known whether it was made.</summary>
internal sealed class UnconfirmedWriteException(string message) : Exception(message);
