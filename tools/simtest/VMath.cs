// Gerundete Winkelfunktionen: Node und .NET unterscheiden sich im letzten Bit. Der Namensraum verdeckt System.Math nur in diesem Testprogramm.
using S = System.Math;
namespace NationenUndKrieg.Sim;
public static class Math
{
    public const double PI = S.PI; public static bool Round32 = false; static double F(double v) => Round32 ? (double)(float)v : v;
    public static double Sin(double v) => F(S.Sin(v)); public static double Cos(double v) => F(S.Cos(v)); public static double Atan2(double a, double b) => F(S.Atan2(a, b)); public static double Asin(double v) => F(S.Asin(v)); public static double Log(double v) => F(S.Log(v)); public static double Pow(double a, double b) => F(S.Pow(a, b));
    public static double Sqrt(double v) => S.Sqrt(v); public static double Floor(double v) => S.Floor(v); public static double Ceiling(double v) => S.Ceiling(v); public static double Abs(double v) => S.Abs(v); public static int Abs(int v) => S.Abs(v); public static int Sign(double v) => S.Sign(v); public static double Round(double v) => S.Round(v);
    public static double Min(double a, double b) => S.Min(a, b); public static double Max(double a, double b) => S.Max(a, b); public static int Min(int a, int b) => S.Min(a, b); public static int Max(int a, int b) => S.Max(a, b); public static int Clamp(int v, int a, int b) => S.Clamp(v, a, b); public static double Clamp(double v, double a, double b) => S.Clamp(v, a, b);
}
