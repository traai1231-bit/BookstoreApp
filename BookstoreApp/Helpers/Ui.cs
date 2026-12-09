namespace BookstoreApp.Helpers;

public static class Ui
{
    private static readonly string[] Palette = { "#2b4c7e", "#7a3b5e", "#8a5a1f", "#2f7a55", "#a5442f", "#3b4f8a" };
    public static string Cover(int id) => Palette[Math.Abs(id) % Palette.Length];
}
