using RE.Engine.Motion;

namespace RE.Tests;

public class MotionTests
{
    [TestCase( 0, 100 )]
    [TestCase( 100, 0 )]
    public void MoveStartsAtStartEndsAtTargetAndNeverOvershoots( double start, double target )
    {
        SCurveCalculator move = new SCurveCalculatorGenerator().Generate( start, target, 220, 2200, 4400 );
        double total = move.TotalTime.TotalSeconds;

        move.Calculate( 0 ).Position.ShouldBe( start, 1e-6 );
        move.Calculate( total ).Position.ShouldBe( target, 1e-3 );
        for( int i = 0; i <= 200; i++ )
            move.Calculate( total * i / 200 ).Position.ShouldBeInRange( Math.Min( start, target ) - 1e-3, Math.Max( start, target ) + 1e-3 );
    }

    [Test]
    public void PlateRockingTakesAsLongAsInTheSampleLog()
    {
        // C:\Users\FORMULATRIX\Desktop\sample_protocol_sw.log: plate Y -1 to 270 took 1.785 s
        SCurveCalculator move = new SCurveCalculatorGenerator().Generate( -1, 270, 300, 550, 2000 );

        move.TotalTime.TotalSeconds.ShouldBe( 1.785, 0.15 );
    }
}