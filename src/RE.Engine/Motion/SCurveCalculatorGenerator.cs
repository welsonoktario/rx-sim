namespace RE.Engine.Motion;

internal sealed class SCurveCalculatorGenerator
{
    private readonly double _tolerance;

    public SCurveCalculatorGenerator( double tolerance = 1e-4 )
    {
        _tolerance = tolerance;
    }

    public SCurveCalculator Generate(
        double posInit, double posFinal,
        double velMax, double accelMax, double jerkMax = 1e5 )
    {
        return Generate( posInit, posFinal, 0.0, 0.0, velMax, accelMax, jerkMax );
    }

    // ReSharper disable once MemberCanBePrivate.Global
    public SCurveCalculator Generate(
        double posInit, double posFinal,
        double velInit, double velFinal, double velMax,
        double accelMax, double jerkMax = 1e5 )
    {
        const double posInitNorm = 0;
        double posFinalNorm = Math.Abs( posFinal - posInit );
        SCurveNormArgs norm = new()
        {
            PosInit = posInit,
            Forward = posFinal >= posInit
        };

        SCurveProfile profile = GetProfile( posInitNorm, posFinalNorm, velInit, velFinal, velMax, accelMax, jerkMax, _tolerance );
        ValidateSCurveProfile( ref profile );
        return GetCalculator( ref profile, ref norm, posInitNorm, posFinalNorm, velInit, velFinal, velMax, accelMax, jerkMax );
    }

    private static SCurveProfile GetProfile(
        double posInit, double posFinal,
        double velInit, double velFinal, double velMax,
        double accelMax, double jerkMax, double tolerance )
    {
        SignTransforms( ref posInit, ref posFinal, ref velInit, ref velFinal, ref velMax, ref accelMax, ref jerkMax );

        if( !CheckSCurveParameter( posInit, posFinal, velInit, velFinal, accelMax, jerkMax, tolerance ) )
            throw new MotionIllegalParameterException( "S-Curve motion profile has infeasible trajectory with current parameter." );

        bool hasReachability = GetProfileAndCheckVelMaxReachability(
            posInit, posFinal, velInit, velFinal, velMax, accelMax, jerkMax, out SCurveProfile? profile );

        if( hasReachability )
            return profile!.Value;

        hasReachability = GetNotReachedMaxVelProfileAndCheckMaxAccelReachability(
            posInit, posFinal, velInit, velFinal, accelMax, jerkMax, tolerance, out profile );

        if( hasReachability )
            return profile!.Value;

        hasReachability = GetProfileAndCheckMaxAccelReachabilityIteratively(
            posInit, posFinal, velInit, velFinal, accelMax, jerkMax, decrementFactor: 0.99, iteration: 2000, tolerance, out profile );

        return hasReachability
            ? profile!.Value
            : throw new MotionIllegalParameterException(
                "S-Curve motion profile has infeasible trajectory with current parameter." );
    }

    private static SCurveCalculator GetCalculator(
        ref SCurveProfile profile, ref SCurveNormArgs norm,
        double posInit, double posFinal,
        double velInit, double velFinal, double velMax,
        double accelMax, double jerkMax )
    {
        SignTransforms( ref posInit, ref posFinal, ref velInit, ref velFinal, ref velMax, ref accelMax, ref jerkMax );
        return new SCurveCalculator( profile, norm, posInit, posFinal, velInit, velFinal, jerkMax );
    }

    private static void ValidateSCurveProfile( ref SCurveProfile profile )
    {
        if( profile.AccelJerkTime is double.NaN or double.NegativeInfinity or double.PositiveInfinity )
            throw new InvalidOperationException( $"{nameof( profile.AccelJerkTime )} value is invalid." );

        if( profile.AccelTime is double.NaN or double.NegativeInfinity or double.PositiveInfinity )
            throw new InvalidOperationException( $"{nameof( profile.AccelTime )} value is invalid." );

        if( profile.DecJerkTime is double.NaN or double.NegativeInfinity or double.PositiveInfinity )
            throw new InvalidOperationException( $"{nameof( profile.DecJerkTime )} value is invalid." );

        if( profile.DecTime is double.NaN or double.NegativeInfinity or double.PositiveInfinity )
            throw new InvalidOperationException( $"{nameof( profile.DecTime )} value is invalid." );

        if( profile.ConstVelTime is double.NaN or double.NegativeInfinity or double.PositiveInfinity )
            throw new InvalidOperationException( $"{nameof( profile.ConstVelTime )} value is invalid." );
    }

    /// <summary>
    /// Sign transforms for being able to calculate trajectory with final position less than initial position.
    /// </summary>
    private static void SignTransforms(
        ref double posInit, ref double posFinal,
        ref double velInit, ref double velFinal, ref double velMax,
        ref double accelMax, ref double jerkMax )
    {
        double velMin = -velMax;
        double accelMin = -accelMax;
        double jerkMin = -jerkMax;
        int posSign = Math.Sign( posFinal - posInit );
        int velSign1 = ( posSign + 1 ) / 2;
        int velSign2 = ( posSign - 1 ) / 2;
        posInit = posSign * posInit;
        posFinal = posSign * posFinal;
        velInit = posSign * velInit;
        velFinal = posSign * velFinal;
        velMax = velSign1 * velMax + velSign2 * velMin;
        accelMax = velSign1 * accelMax + velSign2 * accelMin;
        jerkMax = velSign1 * jerkMax + velSign2 * jerkMin;
    }

    private static bool CheckSCurveParameter(
        double posInit, double posFinal,
        double velInit, double velFinal,
        double accelMax, double jerkMax, double tolerance )
    {
        double deltaPos = Math.Abs( posFinal - posInit );
        double deltaVel = Math.Abs( velFinal - velInit );
        double accelMaxTime = accelMax / jerkMax;
        double velSetTime = Math.Sqrt( deltaVel / jerkMax );
        double jerkTime = Math.Min( accelMaxTime, velSetTime );

        if( Math.Abs( jerkTime - accelMaxTime ) < tolerance )
            return deltaPos > 0.5 * ( velInit + velFinal ) * ( jerkTime + deltaVel / accelMax );

        if( jerkTime < accelMaxTime )
            return deltaPos > jerkTime * ( velInit + velFinal );

        return false;
    }

    private static bool GetProfileAndCheckVelMaxReachability(
        double posInit, double posFinal,
        double velInit, double velFinal, double velMax,
        double accelMax, double jerkMax, out SCurveProfile? profile )
    {
        double accelJerkTime, decJerkTime, accelTime, decTime;

        bool isAccelMaxReached = ( velMax - velInit ) * jerkMax >= Math.Pow( accelMax, 2 );
        if( isAccelMaxReached )
        {
            accelJerkTime = accelMax / jerkMax;
            accelTime = accelJerkTime + ( velMax - velInit ) / accelMax;
        }
        else
        {
            accelJerkTime = Math.Sqrt( ( velMax - velInit ) / jerkMax );
            accelTime = accelJerkTime * 2;
        }

        bool isDecMaxReached = ( velMax - velFinal ) * jerkMax >= Math.Pow( accelMax, 2 );
        if( isDecMaxReached )
        {
            decJerkTime = accelMax / jerkMax;
            decTime = decJerkTime + ( velMax - velFinal ) / accelMax;
        }
        else
        {
            decJerkTime = Math.Sqrt( ( velMax - velFinal ) / jerkMax );
            decTime = decJerkTime * 2;
        }

        double velTime = ( posFinal - posInit ) / velMax -
                         ( accelTime / 2 ) * ( 1 + velInit / velMax ) -
                         ( decTime / 2 ) * ( 1 + velFinal / velMax );

        if( velTime < 0 )
        {
            profile = null;
            return false;
        }

        profile = new SCurveProfile
        {
            AccelJerkTime = accelJerkTime,
            AccelTime = accelTime,
            DecJerkTime = decJerkTime,
            DecTime = decTime,
            ConstVelTime = velTime
        };

        return true;
    }

    private static bool GetNotReachedMaxVelProfileAndCheckMaxAccelReachability(
        double posInit, double posFinal,
        double velInit, double velFinal,
        double accelMax, double jerkMax, double tolerance, out SCurveProfile? profile )
    {
        double vel = Math.Pow( accelMax, 2 ) / jerkMax;
        double delta = Math.Pow( accelMax, 4 ) / Math.Pow( jerkMax, 2 ) +
                       2 * ( Math.Pow( velInit, 2 ) + Math.Pow( velFinal, 2 ) ) +
                       accelMax * ( 4 * ( posFinal - posInit ) - 2 * ( accelMax / jerkMax ) * ( velInit + velFinal ) );

        double accelTime = ( vel - 2 * velInit + Math.Sqrt( delta ) ) / ( 2 * accelMax );
        double decTime = ( vel - 2 * velFinal + Math.Sqrt( delta ) ) / ( 2 * accelMax );
        double jerkTime = accelMax / jerkMax;

        if( accelTime - 2 * jerkTime < tolerance || decTime - 2 * jerkTime < tolerance )
        {
            profile = null;
            return false;
        }

        profile = new SCurveProfile
        {
            AccelJerkTime = accelMax / jerkMax,
            AccelTime = accelTime,
            DecJerkTime = accelMax / jerkMax,
            DecTime = decTime,
            ConstVelTime = 0
        };

        return true;
    }

    private static bool GetProfileAndCheckMaxAccelReachabilityIteratively(
        double posInit, double posFinal,
        double velInit, double velFinal,
        double accelMax, double jerkMax,
        double decrementFactor, int iteration,
        double tolerance, out SCurveProfile? profile )
    {
        double accel = accelMax;
        int i = 0;

        while( i < iteration && accel > tolerance )
        {
            bool isMaxAccelReached = GetNotReachedMaxVelProfileAndCheckMaxAccelReachability(
                posInit, posFinal, velInit, velFinal, accel, jerkMax, tolerance, out SCurveProfile? result );

            if( !isMaxAccelReached )
            {
                accel *= decrementFactor;
                i++;
                continue;
            }

            profile = result;
            return true;
        }

        profile = null;
        return false;
    }
}

internal readonly record struct SCurveProfile
{
    public required double AccelJerkTime { get; init; }
    public required double AccelTime { get; init; }
    public required double DecJerkTime { get; init; }
    public required double DecTime { get; init; }
    public required double ConstVelTime { get; init; }
}

internal readonly record struct SCurveNormArgs
{
    public required double PosInit { get; init; }
    public required bool Forward { get; init; }
}