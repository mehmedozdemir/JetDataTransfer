using JetDataTransfer.Domain.Entities;
using JetDataTransfer.Domain.Interfaces;

namespace JetDataTransfer.Application.Services;

/// <summary>
/// Auto-maps columns between source and target by matching names (case-insensitive).
/// Returns a list of ColumnMappings with unmatched source columns disabled.
/// </summary>
public class ColumnMappingService
{
    public List<ColumnMapping> AutoMap(
        IReadOnlyList<ColumnInfo> sourceColumns,
        IReadOnlyList<ColumnInfo> targetColumns)
    {
        var targetLookup = targetColumns.ToDictionary(c => c.Name, c => c, StringComparer.OrdinalIgnoreCase);
        var result = new List<ColumnMapping>();
        int order = 0;

        foreach (var src in sourceColumns.OrderBy(c => c.OrdinalPosition))
        {
            bool matched = targetLookup.TryGetValue(src.Name, out var tgt);
            result.Add(new ColumnMapping
            {
                SourceColumn = src.Name,
                TargetColumn = matched ? tgt!.Name : src.Name,
                IsEnabled = matched,
                Order = order++
            });
        }

        return result;
    }
}
