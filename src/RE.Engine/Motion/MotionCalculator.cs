namespace RE.Engine.Motion;

public abstract class MotionCalculator
{
    public abstract TimeSpan TotalTime { get; }
    public abstract MotionSegment Calculate( double time );
}

public readonly record struct MotionSegment
{
    public required double Position { get; init; }
    public required double Velocity { get; init; }
    public required double Acceleration { get; init; }
}

public sealed class MotionIllegalParameterException : Exception
{
    internal MotionIllegalParameterException( string message ) : base( message )
    {
    }
}