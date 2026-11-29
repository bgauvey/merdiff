using System.Diagnostics;
using System.Text;

namespace MerDiff.Core.Tests;

/// <summary>
/// Backs the charter goal: a 200-node flowchart diffs and renders in under 2 seconds. Most of that
/// budget belongs to rendering, so the engine (parse both sides + diff) must stay well under 100 ms.
/// </summary>
public class PerformanceTests
{
    private const int Nodes = 200;

    private static string Generate(bool mutate)
    {
        var sb = new StringBuilder("flowchart TD\n");
        for (var s = 0; s < 10; s++)
        {
            sb.AppendLine($"subgraph g{s}[Group {s}]");
            for (var i = s * (Nodes / 10); i < (s + 1) * (Nodes / 10); i++)
            {
                var label = mutate && i % 17 == 0 ? $"Step {i} (changed)" : $"Step {i}";
                sb.AppendLine($"    n{i}[{label}]");
            }

            sb.AppendLine("end");
        }

        for (var i = 1; i < Nodes; i++)
        {
            sb.AppendLine($"n{(i - 1) / 2} --> n{i}");
            if (i % 3 == 0)
            {
                sb.AppendLine($"n{i} -.->|retry| n{(i * 7) % i}");
            }
        }

        if (mutate)
        {
            sb.AppendLine("n5 ==> n150");
        }

        return sb.ToString();
    }

    [Fact]
    public void Two_hundred_node_flowchart_diffs_well_under_100ms()
    {
        var oldText = Generate(mutate: false);
        var newText = Generate(mutate: true);

        DiffEngine.Compare(oldText, newText); // warm up JIT and regex source generators

        var sw = Stopwatch.StartNew();
        var outcome = DiffEngine.Compare(oldText, newText);
        sw.Stop();

        var diff = Assert.IsType<DiffOutcome.Compared>(outcome).Diff;
        Assert.Equal(13, diff.Changes.Count()); // 12 relabelled nodes + 1 added edge
        Assert.True(sw.ElapsedMilliseconds < 100, $"Engine took {sw.ElapsedMilliseconds} ms");
    }
}
