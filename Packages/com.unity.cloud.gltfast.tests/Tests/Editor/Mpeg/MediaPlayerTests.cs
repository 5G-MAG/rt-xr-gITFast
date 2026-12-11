/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Jordi J. Gimenez (5G-MAG)
 * Copyright: (C) 2026 5G-MAG Association
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

using NUnit.Framework;

namespace GLTFast.Mpeg.Editor.Tests
{
    // MediaPlayer.WaitsForContentShown: in an AR scene no media starts before its content is shown, DASH and HLS included
    public class ContentShownTests
    {
        [TestCase(true, false, true)]   // AR scene, content not placed yet: wait
        [TestCase(true, true, false)]   // AR scene, content shown: go
        [TestCase(false, false, false)] // not an AR scene: never wait
        [TestCase(false, true, false)]
        public void WaitsOnlyForTheContentOfAnArScene(bool awaitShown, bool shown, bool waits)
        {
            Assert.AreEqual(waits, MediaPlayer.WaitsForContentShown(awaitShown, shown));
        }
    }
}
