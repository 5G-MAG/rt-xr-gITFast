/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Jordi J. Gimenez (5G-MAG)
 * Copyright: (C) 2026 5G-MAG Association
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

using System.Collections.Generic;
using NUnit.Framework;

namespace GLTFast.Mpeg.Editor.Tests
{
    // MediaBufferHandler.NextFrame: which decoded frame is presented for a given clock
    public class NextFrameTests
    {
        private class F { public double T; public F(double t) { T = t; } }

        private static F Next(Queue<F> q, double time)
        {
            return MediaBufferHandler.NextFrame(() => q.Count > 0 ? q.Dequeue() : null, f => f.T, time);
        }

        [Test]
        public void FrameDueAfterTheClockIsPresented()
        {
            var q = new Queue<F>(new[] { new F(1.0), new F(1.04) });
            Assert.AreEqual(1.0, Next(q, 0.98).T);
            Assert.AreEqual(1, q.Count, "the next frame stays in the buffer");
        }

        [Test]
        public void LateFramesAreSkippedUpToTheFirstFrameDue()
        {
            var q = new Queue<F>(new[] { new F(1.0), new F(1.04), new F(1.08), new F(1.12) });
            Assert.AreEqual(1.12, Next(q, 1.10).T);
        }

        [Test]
        public void WhenEveryFrameIsLateTheNewestIsPresented()
        {
            // a decoder behind the clock: the picture must still advance
            var q = new Queue<F>(new[] { new F(1.0), new F(1.04), new F(1.08) });
            Assert.AreEqual(1.08, Next(q, 5.0).T);
            Assert.AreEqual(0, q.Count);
        }

        [Test]
        public void EmptyBufferGivesNoFrame()
        {
            Assert.IsNull(Next(new Queue<F>(), 1.0));
        }
    }
}
