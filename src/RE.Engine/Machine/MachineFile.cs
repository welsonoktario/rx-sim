namespace RE.Engine.Machine;

public sealed record MachineFile( int Dispensers, IReadOnlyList<Part> Parts );

public sealed record Part( string Id, string? Parent, double[] At, Visual Visual, string Source, Axis? Axis, double[]? Tilt = null );

public sealed record Visual( double[]? Box = null, string? Color = null, string? Model = null, double[]? Cylinder = null );

public sealed record Homing( double Velocity, double Acceleration );

public sealed record Axis(
    string Device,
    string Type,
    double[] Direction,
    double Min,
    double Max,
    double Velocity,
    Homing? Homing = null,
    double Acceleration = 0,
    double Jerk = 0,
    double Scale = 1,
    double? VelocityMin = null,
    double? VelocityMax = null,
    double? AccelerationMin = null,
    double? AccelerationMax = null );