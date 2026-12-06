namespace RE.Engine.Motion;

internal sealed class SCurveCalculator : MotionCalculator
{
    private readonly SCurveProfile _profile;
    private readonly SCurveNormArgs _norm;
    private readonly double _posInit;
    private readonly double _posFinal;
    private readonly double _velInit;
    private readonly double _velFinal;
    private readonly double _jerkMax;

    public SCurveCalculator(
        SCurveProfile profile,
        SCurveNormArgs norm,
        double posInit, double posFinal,
        double velInit, double velFinal,
        double jerkMax )
    {
        _profile = profile;
        _norm = norm;
        _posInit = posInit;
        _posFinal = posFinal;
        _velInit = velInit;
        _velFinal = velFinal;
        _jerkMax = jerkMax;
    }

    public override TimeSpan TotalTime
    {
        get
        {
            return TimeSpan.FromSeconds( _profile.AccelTime + _profile.DecTime + _profile.ConstVelTime );
        }
    }

    public override MotionSegment Calculate( double time )
    {
        MotionSegment motion = CalculateMotion( time );
        return SignTransformAndNormalize( ref motion, _norm, _posInit, _posFinal );
    }

    private MotionSegment CalculateMotion( double time )
    {
        double totalTime = _profile.AccelTime + _profile.DecTime + _profile.ConstVelTime;
        double accelLimit = _jerkMax * _profile.AccelJerkTime;
        double decLimit = -_jerkMax * _profile.DecJerkTime;
        double vLimit = _velInit + ( _profile.AccelTime - _profile.AccelJerkTime ) * accelLimit;

        #region Acceleration Phase

        if( time >= 0 && time < _profile.AccelJerkTime )
            return new MotionSegment
            {
                Position = _posInit + _velInit * time + _jerkMax * Math.Pow( time, 3 ) / 6,
                Velocity = _velInit + _jerkMax * Math.Pow( time, 2 ) / 2,
                Acceleration = _jerkMax * time
            };

        if( _profile.AccelJerkTime <= time && time < _profile.AccelTime - _profile.AccelJerkTime )
            return new MotionSegment
            {
                Position = _posInit + _velInit * time + accelLimit * ( 3 * Math.Pow( time, 2 ) - 3 * _profile.AccelJerkTime * time + Math.Pow( _profile.AccelJerkTime, 2 ) ) / 6,
                Velocity = _velInit + accelLimit * ( time - _profile.AccelJerkTime / 2 ),
                Acceleration = accelLimit
            };

        if( _profile.AccelTime - _profile.AccelJerkTime <= time && time < _profile.AccelTime )
        {
            double tt = _profile.AccelTime - time;
            return new MotionSegment
            {
                Position = _posInit + ( vLimit + _velInit ) * _profile.AccelTime / 2 - vLimit * tt + _jerkMax * Math.Pow( tt, 3 ) / 6,
                Velocity = vLimit - _jerkMax * Math.Pow( tt, 2 ) / 2,
                Acceleration = _jerkMax * tt
            };
        }

        #endregion // Acceleration Phase

        #region Constant Velocity Phase

        if( _profile.AccelTime <= time && time < _profile.AccelTime + _profile.ConstVelTime )
            return new MotionSegment
            {
                Position = _posInit + ( vLimit + _velInit ) * _profile.AccelTime / 2 + vLimit * ( time - _profile.AccelTime ),
                Velocity = vLimit,
                Acceleration = 0
            };

        #endregion // Constant Velocity Phase

        #region Deceleration Phase

        if( totalTime - _profile.DecTime <= time && time < totalTime - _profile.DecTime + _profile.DecJerkTime )
        {
            double tt = time - totalTime + _profile.DecTime;
            return new MotionSegment
            {
                Position = _posFinal - ( vLimit + _velFinal ) * _profile.DecTime / 2 + vLimit * tt - _jerkMax * Math.Pow( tt, 3 ) / 6,
                Velocity = vLimit - _jerkMax * Math.Pow( tt, 2 ) / 2,
                Acceleration = -_jerkMax * tt
            };
        }

        if( totalTime - _profile.DecTime + _profile.DecJerkTime <= time && time < totalTime - _profile.DecJerkTime )
        {
            double tt = time - totalTime + _profile.DecTime;
            return new MotionSegment
            {
                Position = _posFinal - ( vLimit + _velFinal ) * _profile.DecTime / 2 + vLimit * tt + decLimit * ( 3 * Math.Pow( tt, 2 ) - 3 * _profile.DecJerkTime * tt + Math.Pow( _profile.DecJerkTime, 2 ) ) / 6,
                Velocity = vLimit + decLimit * ( tt - _profile.DecJerkTime / 2 ),
                Acceleration = decLimit
            };
        }

        // ReSharper disable once InvertIf
        if( totalTime - _profile.DecJerkTime <= time && time < totalTime )
        {
            double tt = totalTime - time;
            return new MotionSegment
            {
                Position = _posFinal - _velFinal * tt - _jerkMax * Math.Pow( tt, 3 ) / 6,
                Velocity = _velFinal + _jerkMax * Math.Pow( tt, 2 ) / 2,
                Acceleration = -_jerkMax * tt
            };
        }

        return new MotionSegment
        {
            Position = _posFinal,
            Velocity = _velFinal,
            Acceleration = 0
        };

        #endregion // Deceleration Phase
    }

    private static MotionSegment SignTransformAndNormalize(
        ref MotionSegment motion,
        SCurveNormArgs norm,
        double posInit, double posFinal )
    {
        int posSign = Math.Sign( posFinal - posInit );
        double signedPos = posSign * motion.Position;
        double signedVel = posSign * motion.Velocity;
        double signedAccel = posSign * motion.Acceleration;
        return new MotionSegment
        {
            Position = norm.Forward ? signedPos + norm.PosInit : norm.PosInit - signedPos,
            Velocity = signedVel,
            Acceleration = signedAccel
        };
    }
}