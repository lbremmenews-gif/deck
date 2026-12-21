using Deck.Vfx;
using NUnit.Framework;

namespace Deck.Tests
{
    public class VfxTests
    {
        [Test]
        public void FlipbookIdleLoopsOnTwelveFrames()
        {
            for (int k = 0; k < 40; k++)
            {
                int f = CardFlipbook.FrameAt(k / 12f + 0.01f, -1f, 3);
                Assert.That(f, Is.InRange(0, CardFlipbook.IdleFrames - 1));
            }
            Assert.AreEqual(CardFlipbook.FrameAt(0.01f, -1f, 0) + 1, CardFlipbook.FrameAt(1 / 12f + 0.01f, -1f, 0), "une image tous les 1/12 s");
        }

        [Test]
        public void FlipbookAttackPlaysOnceThenReturnsToIdle()
        {
            const float start = 100f;
            Assert.AreEqual(12, CardFlipbook.FrameAt(start + 0.01f, start, 0));
            Assert.AreEqual(CardFlipbook.HitFrame, CardFlipbook.FrameAt(start + CardFlipbook.HitTime + 0.01f, start, 0), "le coup tombe à l'image 20");
            Assert.AreEqual(53, CardFlipbook.FrameAt(start + CardFlipbook.AttackDuration - 0.01f, start, 0));
            Assert.That(CardFlipbook.FrameAt(start + CardFlipbook.AttackDuration + 0.01f, start, 0), Is.LessThan(CardFlipbook.IdleFrames));
        }

        [Test]
        public void FlipbookIdleResumesWhereTheAttackLeftIt()
        {
            // la planche d'action garde le mouvement de repos (image a = a / 12 s plus loin) : le repos reprend à l'image 42 modulo 12 = 6, puis 7…
            const float start = 100f;
            Assert.AreEqual(CardFlipbook.AttackFrames % CardFlipbook.IdleFrames, CardFlipbook.FrameAt(start + CardFlipbook.AttackDuration + 0.01f, start, 5));
            Assert.AreEqual((CardFlipbook.AttackFrames + 1) % CardFlipbook.IdleFrames, CardFlipbook.FrameAt(start + CardFlipbook.AttackDuration + 1 / 12f + 0.01f, start, 5));
            Assert.AreEqual(CardFlipbook.FrameAt(start - 1 / 12f + 0.01f, -1f, 5), CardFlipbook.FrameAt(start - 1 / 12f + 0.01f, start, 5), "avant l'action, le repos habituel");
        }
    }
}
