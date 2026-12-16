namespace Strike.Application;

public static class Progression
{
    public static bool Won(string team, int red, int blue) => team == "RED" ? red > blue : blue > red;
    public static int Award(bool won, int tags) => 20 + (won ? 50 : 0) + Math.Min(tags, 100);
}
