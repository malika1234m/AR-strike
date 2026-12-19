using NUnit.Framework;
namespace Strike.Mobile.Tests
{
    public class Badges
    {
        [Test] public void LowContrastIsNeverABadge()
        {
            Assert.IsNull(new BadgeDetector().Observe(new byte[10000],100,100,new[]{"1234fedcba987654"},out _));
        }
        [Test] public void OnlyTwoFreshCentralObservationsCanLock()
        {
            var sight = new Aim();
            var reading = new[] { new BadgeReading("1234fedcba987654",100,100,24,.91f) };
            sight.Observe(reading,200,200,2,1);
            Assert.IsFalse(sight.Stable);
            sight.Observe(reading,200,200,2,1.05);
            Assert.IsFalse(sight.Stable);
            sight.Observe(reading,200,200,3,1.1);
            Assert.IsTrue(sight.Stable);
            Assert.IsFalse(sight.Fresh(1.5));
            sight.Reset();
            sight.Observe(reading,200,200,0,2);
            Assert.IsFalse(sight.Stable);
            sight.Observe(reading,200,200,1,2.1);
            Assert.IsTrue(sight.Stable);
            sight.Observe(System.Array.Empty<BadgeReading>(),200,200,2,2.15);
            Assert.IsNull(sight.Marker);
        }

        [Test] public void FullMarkerMustMatchEvenWhenTheOldAliasIsIdentical()
        {
            var frame=new byte[144*144];
            for(int y=0;y<144;y++)
            for(int x=0;x<144;x++)
                frame[y*144+x]=BadgeDetector.White(0x1234fedcba987654UL,x/12,y/12)?(byte)240:(byte)10;
            var detector = new BadgeDetector();
            Assert.IsNull(detector.Observe(frame,144,144,new[]{"1234aaaaaaaaaaaa"},out _));
            Assert.AreEqual("1234fedcba987654",detector.Observe(frame,144,144,new[]{"1234fedcba987654"},out _));
        }

        [Test] public void RefusesInsecureRemoteServer()
        {
            Assert.Throws<System.ArgumentException>(()=>new Session("http://example.org"));
        }
    }
}
