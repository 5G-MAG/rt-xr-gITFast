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
    // MediaPlayer.IsStreamedMedia: streams start at once in an AR scene, files wait until its content is shown
    public class StreamedMediaTests
    {
        static GLTFast.Schema.Media M(string mime, string uri)
        {
            return new GLTFast.Schema.Media { alternatives = new[] { new GLTFast.Schema.MediaAlternative { mimeType = mime, uri = uri } } };
        }

        [TestCase("application/dash+xml", "http://host/x/manifest.mpd", true)]
        [TestCase("application/vnd.apple.mpegurl", "http://host/x/playlist.m3u8", true)]
        [TestCase("application/dash+xml;profiles=\"urn:mpeg:dash:profile:isoff-live:2011\"", "manifest", true)]
        [TestCase("", "http://host/live/index.m3u8?token=1", true)]
        [TestCase("video/mp4", "ccma_1080p30_avc_2000kbps.mp4", false)]
        [TestCase("video/mp4", "http://host/xr-video/TV_1.mp4", false)]
        [TestCase("audio/mp4", "ccma_aac_4800_mono_fltp.mp4", false)]
        public void StreamOrFile(string mime, string uri, bool stream)
        {
            Assert.AreEqual(stream, MediaPlayer.IsStreamedMedia(M(mime, uri)));
        }

        [Test]
        public void NoAlternativesIsNoStream()
        {
            Assert.IsFalse(MediaPlayer.IsStreamedMedia(null));
            Assert.IsFalse(MediaPlayer.IsStreamedMedia(new GLTFast.Schema.Media()));
        }
    }
}
