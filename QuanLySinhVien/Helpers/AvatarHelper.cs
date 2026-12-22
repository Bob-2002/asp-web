namespace QuanLySinhVien.Helpers;

public static class AvatarHelper
{
    private static readonly string[] Palette =
    [
        "#4f46e5", // Indigo
        "#0ea5e9", // Sky
        "#10b981", // Emerald
        "#f59e0b", // Amber
        "#ec4899", // Pink
        "#8b5cf6", // Violet
        "#14b8a6", // Teal
        "#ef4444"  // Red
    ];

    public static string GetInitials(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            return "SV";
        }

        var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
        {
            return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
        }

        var first = parts[0][0];
        var last = parts[^1][0];
        return $"{char.ToUpperInvariant(first)}{char.ToUpperInvariant(last)}";
    }

    public static string GetColorHex(string? seed)
    {
        if (string.IsNullOrWhiteSpace(seed))
        {
            return Palette[0];
        }

        unchecked
        {
            int hash = 23;
            foreach (char c in seed)
            {
                hash = hash * 31 + c;
            }
            return Palette[(uint)hash % (uint)Palette.Length];
        }
    }
}
