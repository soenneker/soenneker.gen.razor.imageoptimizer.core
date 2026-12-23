using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;

namespace Soenneker.Gen.Razor.ImageOptimizer.Core;

/// <summary>Shared source selection and option parsing for Razor image optimizers.</summary>
public static class ImageOptimizerCore
{
    /// <summary>Filters paths by extensions without leading dots and sorts them case-insensitively. Null selects PNG and JPEG.</summary>
    public static string[] SelectSources(string[] files, string[]? sourceExtensions)
    {
        if (files.Length == 0 || sourceExtensions is { Length: 0 })
            return [];

        HashSet<string>.AlternateLookup<ReadOnlySpan<char>> lookup = default;
        if (sourceExtensions is not null)
        {
            var extensions = new HashSet<string>(sourceExtensions.Length, StringComparer.OrdinalIgnoreCase);
            foreach (string extension in sourceExtensions)
                extensions.Add("." + extension);
            lookup = extensions.GetAlternateLookup<ReadOnlySpan<char>>();
        }

        int[]? rented = null;
        Span<int> indices = files.Length <= 256 ? stackalloc int[files.Length] : (rented = ArrayPool<int>.Shared.Rent(files.Length));
        try
        {
            int count = 0;
            bool sorted = true;
            for (int i = 0; i < files.Length; i++)
            {
                ReadOnlySpan<char> extension = Path.GetExtension(files[i].AsSpan());
                if (sourceExtensions is null ? !IsDefaultExtension(extension) : !lookup.Contains(extension))
                    continue;

                if (sorted && count != 0 && StringComparer.OrdinalIgnoreCase.Compare(files[indices[count - 1]], files[i]) > 0)
                    sorted = false;
                indices[count++] = i;
            }

            if (count == 0)
                return [];
            if (sorted && count == files.Length)
                return files;
            if (!sorted)
                SortIndices(indices[..count], files);

            var sources = new string[count];
            for (int i = 0; i < count; i++)
                sources[i] = files[indices[i]];
            return sources;
        }
        finally
        {
            if (rented is not null)
                ArrayPool<int>.Shared.Return(rented);
        }
    }

    private static bool IsDefaultExtension(ReadOnlySpan<char> extension) =>
        extension.Equals(".png", StringComparison.OrdinalIgnoreCase) ||
        extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
        extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase);

    private static void SortIndices(Span<int> indices, string[] files)
    {
        // Break case-insensitive ties by input position to preserve stable ordering.
        indices.Sort((left, right) =>
        {
            int order = StringComparer.OrdinalIgnoreCase.Compare(files[left], files[right]);
            return order != 0 ? order : left.CompareTo(right);
        });
    }

    /// <summary>Parses an optional quoted integer and checks the inclusive bounds, using the default for blank input.</summary>
    public static bool TryParseInt(string? value, int defaultValue, int minimum, int maximum, out int result)
    {
        result = defaultValue;
        if (!string.IsNullOrWhiteSpace(value) && !int.TryParse(value.Trim().Trim('"'), out result))
            return false;
        return result >= minimum && result <= maximum;
    }
}
