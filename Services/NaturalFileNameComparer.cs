namespace DiscordMessenger.Services;

// Sorts file names in a "natural" way so 2 comes before 10.
// Windows does this in Explorer; this makes our list match what people expect.
public sealed class NaturalFileNameComparer : IComparer<string>
{
    public static readonly NaturalFileNameComparer Instance = new NaturalFileNameComparer();

    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y)) return 0;
        if (x is null) return -1;
        if (y is null) return 1;

        string a = Path.GetFileName(x);
        string b = Path.GetFileName(y);

        int ia = 0;
        int ib = 0;

        while (ia < a.Length && ib < b.Length)
        {
            char ca = a[ia];
            char cb = b[ib];

            bool da = char.IsDigit(ca);
            bool db = char.IsDigit(cb);

            if (da && db)
            {
                // Scan the complete digit spans (works safely for arbitrarily long numbers
                // such as timestamps and Discord snowflake IDs without overflow).
                int sa = ia;
                while (ia < a.Length && char.IsDigit(a[ia])) ia++;

                int sb = ib;
                while (ib < b.Length && char.IsDigit(b[ib])) ib++;

                int cmp = CompareNumberSpans(a, sa, ia, b, sb, ib);
                if (cmp != 0) return cmp;
            }
            else
            {
                // Compare letters case-insensitively.
                char la = char.ToLowerInvariant(ca);
                char lb = char.ToLowerInvariant(cb);
                if (la != lb) return la.CompareTo(lb);
                ia++;
                ib++;
            }
        }

        // If one string ran out, the shorter one comes first.
        if (ia < a.Length) return 1;
        if (ib < b.Length) return -1;
        return 0;
    }

    private static int CompareNumberSpans(string a, int startA, int endA, string b, int startB, int endB)
    {
        // Skip leading zeros for value comparison, but keep track.
        int sa = startA;
        while (sa < endA - 1 && a[sa] == '0') sa++;
        int sb = startB;
        while (sb < endB - 1 && b[sb] == '0') sb++;

        int lenA = endA - sa;
        int lenB = endB - sb;
        if (lenA != lenB) return lenA.CompareTo(lenB);

        for (int i = 0; i < lenA; i++)
        {
            char ca = a[sa + i];
            char cb = b[sb + i];
            if (ca != cb) return ca.CompareTo(cb);
        }

        // Same value: shorter original span (fewer leading zeros) comes first.
        int spanA = endA - startA;
        int spanB = endB - startB;
        return spanA.CompareTo(spanB);
    }
}
