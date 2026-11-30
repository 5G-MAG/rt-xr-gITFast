/*
 * Copyright (c) 2023 MotionSpell
 * Licensed under the License terms and conditions for use, reproduction,
 * and distribution of 5GMAG software (the “License”).
 * You may not use this file except in compliance with the License.
 * You may obtain a copy of the License at https://www.5g-mag.com/license .
 * Unless required by applicable law or agreed to in writing, software distributed under the License is
 * distributed on an “AS IS” BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and limitations under the License.
 */

using System;
using UnityEngine;
using GLTFast.Schema;

namespace GLTFast
{
    [RequireComponent(typeof(UnityEngine.AudioSource))]
    public class SpatialAudioSource : MonoBehaviour
    {

        public delegate void AudioFilterCallback(float[] data, int channels);
        public AudioFilterCallback audioReaderCallback_;

        public int BufferId { get; private set; }
        public int SampleRate { get; private set; }
        public float PlaybackSpeed { get; private set; } = 1.0f;


        private AudioClip clip_ = null;
        
        private string attenuationType = "no_attenuation";
        private float referenceDistance;
        private float[] attenuationParams;

        UnityEngine.AudioSource aSrc;

        // The Annex D distance gain is the custom rolloff curve of the AudioSource: the audio engine applies it, or the
        // spatializer plugin when one is selected (Steam Audio takes Unity's curve value by default). The pregain is
        // applied to the samples in OnAudioFilterRead (the curve cannot go above 1).
        private AnimationCurve rolloffCurve;
        private float pregainLinear = 1f;
        private int[] reverbFeed;
        private float[] reverbFeedGainLinear;

        /// <summary>The distance gain of the rolloff curve for the current distance to the active listener (test aid). Main thread.</summary>
        public float CurrentDistanceGain
        {
            get
            {
                if (aSrc == null || rolloffCurve == null) return 1f;
                var listener = FindFirstObjectByType<AudioListener>();
                if (listener == null) return 1f;
                float d = Vector3.Distance(transform.position, listener.transform.position);
                return rolloffCurve.Evaluate(Mathf.Clamp01(d / aSrc.maxDistance));
            }
        }

        /// <summary>False when the source type is not supported by this player (it then stays silent).</summary>
        public bool IsSupported { get; private set; } = true;


        // ISO/IEC 23090-14:2024 Annex D: distance gain of the clamped attenuation models,
        // with md the maximum distance, rf the roll factor and rd the reference distance.
        public static float DistanceGain(string model, float d, float md, float rf, float rd)
        {
            float clamped = Mathf.Min(md, Mathf.Max(d, rd));
            switch (model)
            {
                case "inverseDistance": return rd / (rd + rf * (clamped - rd));
                case "linearDistance": return md > rd ? 1f - rf * (clamped - rd) / (md - rd) : 1f;
                case "exponentialDistance": return rd > 0f ? Mathf.Pow(clamped / rd, -rf) : 1f;
            }
            return 1f;   // noAttenuation, or a function that cannot be evaluated
        }

        /// <summary>Number of curve keys between the reference distance and the maximum distance.</summary>
        public const int RolloffCurveKeys = 64;

        /// <summary>Distance used as the end of the curve when the maximum distance is not finite, in multiples of the reference distance.</summary>
        const float UnboundedRange = 1000f;

        /// <summary>
        /// The Annex D distance gain as a custom rolloff curve. The curve is evaluated by Unity over the distance divided by
        /// <paramref name="curveMaxDistance"/> (the AudioSource maxDistance); beyond it, the last key holds, which is the clamp at the
        /// maximum distance of Annex D. Keys are spaced logarithmically from the reference distance (the inverse and exponential models
        /// fall fastest there) and joined by straight segments, which never overshoot. Gains are clamped to [0, 1], the range of a rolloff
        /// curve: a negative linearDistance gain (roll factor above 1) is silence.
        /// </summary>
        public static AnimationCurve BuildRolloffCurve(string model, float md, float rf, float rd, out float curveMaxDistance)
        {
            curveMaxDistance = float.IsInfinity(md) || float.IsNaN(md) ? rd * UnboundedRange : md;
            if (!(curveMaxDistance > rd))
            {
                // the clamped distance is always rd: the gain is 1 everywhere
                curveMaxDistance = Mathf.Max(rd * 2f, 1f);
                return AnimationCurve.Constant(0f, 1f, 1f);
            }
            var times = new float[RolloffCurveKeys + 1];
            var values = new float[RolloffCurveKeys + 1];
            times[0] = 0f;
            values[0] = 1f;   // below rd the distance is clamped to rd
            float ratio = curveMaxDistance / rd;
            for (int i = 0; i < RolloffCurveKeys; i++)
            {
                float d = i == RolloffCurveKeys - 1 ? curveMaxDistance : rd * Mathf.Pow(ratio, (float)i / (RolloffCurveKeys - 1));
                float g = DistanceGain(model, d, md, rf, rd);
                times[i + 1] = d / curveMaxDistance;
                values[i + 1] = float.IsNaN(g) || float.IsInfinity(g) ? 1f : Mathf.Clamp01(g);
            }
            var keys = new Keyframe[times.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                float inSlope = i > 0 ? (values[i] - values[i - 1]) / (times[i] - times[i - 1]) : 0f;
                float outSlope = i < keys.Length - 1 ? (values[i + 1] - values[i]) / (times[i + 1] - times[i]) : 0f;
                keys[i] = new Keyframe(times[i], values[i], inSlope, outSlope);
            }
            return new AnimationCurve(keys);
        }

        void ApplyAttenuation()
        {
            bool known = attenuationType == "inverseDistance" || attenuationType == "linearDistance" || attenuationType == "exponentialDistance";
            if (!known && attenuationType != "noAttenuation")
            {
                Debug.LogWarning("Unsupported audio attenuation mode " + attenuationType + ": the signal is not attenuated.");
            }
            bool hasParams = attenuationParams != null && attenuationParams.Length > 0;
            if (known && !hasParams)
            {
                Debug.LogWarning("Audio attenuation " + attenuationType + " has no attenuationParameters: the signal is not attenuated.");
            }
            // attenuationParameters: [maximum distance, roll factor]; the roll factor defaults to 1 when absent
            float refDistance = Mathf.Max(referenceDistance, 0.0001f);
            float curveMaxDistance;
            if (known && hasParams)
            {
                float rollFactor = attenuationParams.Length > 1 ? attenuationParams[1] : 1f;
                rolloffCurve = BuildRolloffCurve(attenuationType, attenuationParams[0], rollFactor, refDistance, out curveMaxDistance);
            }
            else
            {
                // Annex D: a function that cannot be evaluated does not attenuate
                curveMaxDistance = Mathf.Max(refDistance * 2f, 500f);
                rolloffCurve = AnimationCurve.Constant(0f, 1f, 1f);
            }

            aSrc.rolloffMode = AudioRolloffMode.Custom;
            aSrc.minDistance = refDistance;
            aSrc.maxDistance = curveMaxDistance;
            aSrc.SetCustomCurve(AudioSourceCurveType.CustomRolloff, rolloffCurve);
        }

        void Start()
        {
            aSrc = GetComponent<UnityEngine.AudioSource>();
            // The sources are rendered by the spatializer plugin of the project (Project Settings > Audio > Spatializer Plugin), which is installed with the project.
            aSrc.spatialize = true;
            aSrc.spatializePostEffects = true; // required if audio buffer read through Monoibehavior.OnAudioFilterRead instead of AudioClip.OnPCMReaderdCallback
            aSrc.loop = true; // required for AudioClip.OnPCMReaderdCallback to run indefinitly
            
            aSrc.dopplerLevel = 0; // doppler results in annoying audio artifacts if improperly configured, 0 disables it.

            aSrc.spatialBlend = 1;
            ApplyAttenuation();

            if (clip_ != null)
            {
                aSrc.clip = clip_;
            }
        }

        public void Play()
        {
            if (!IsSupported) return;
            aSrc.Play();
        }

        public void Stop()
        {
            aSrc.Stop();
        }


        /// <summary>Playback position in the clip, in frames (0 without a clip). Main thread.</summary>
        public int TimeSamples { get { return aSrc != null && aSrc.clip != null ? aSrc.timeSamples : 0; } }

        public void SetAudioClip(AudioClip clip)
        {
            clip_ = clip;
            if (aSrc != null)
            {
                aSrc.clip = clip;
            }
        }

        public void SetAudioFilterCallback(AudioFilterCallback callback)
        {
            audioReaderCallback_ = callback;
        }

        public void Configure(MpegAudioSpatialSource srcDef, int bufferId)
        {
            BufferId = bufferId;
            if (srcDef.targetSampleRate <= 0)
            {
                throw new Exception("Invalid targetSampleRate on MpegAudioSpatialSource");
            }
            // Table 14: "The value shall be between 0.5 and 2.0."
            if (!(srcDef.playbackSpeed >= 0.5f && srcDef.playbackSpeed <= 2.0f))
            {
                throw new Exception("Invalid playbackSpeed " + srcDef.playbackSpeed + " on MpegAudioSpatialSource: the value shall be between 0.5 and 2.0");
            }
            // not part of BufferInfo: the audio reader applies the speed (PlaybackSpeedResampler)
            PlaybackSpeed = srcDef.playbackSpeed;
            SampleRate = srcDef.targetSampleRate;
            if (srcDef.type != null && String.Equals(srcDef.type, "HOA", StringComparison.OrdinalIgnoreCase))
            {
                // 5.4.1.1 requires 3DoF rendering of HOA; the clause gives no decoding to the output, so this player does not render it
                Debug.LogWarning("HOA audio sources are not supported by this player: the source stays silent.");
                IsSupported = false;
            }
            attenuationType = srcDef.attenuation ?? "linearDistance";
            referenceDistance = srcDef.referenceDistance;
            attenuationParams = srcDef.attenuationParameters;
            // pregain is a level adjustment in dB
            pregainLinear = Mathf.Pow(10f, srcDef.pregain / 20f);
            // Table 15: reverbFeed lists the reverb units, reverbFeedGain [dB] the gain of each feed: the arrays shall have the same number of elements
            if (srcDef.reverbFeed != null && srcDef.reverbFeed.Length > 0)
            {
                bool hasGain = srcDef.reverbFeedGain != null && srcDef.reverbFeedGain.Length > 0;
                if (hasGain && srcDef.reverbFeedGain.Length != srcDef.reverbFeed.Length)
                {
                    Debug.LogError("MPEG_audio_spatial: reverbFeedGain has " + srcDef.reverbFeedGain.Length + " elements and reverbFeed " + srcDef.reverbFeed.Length + ": they shall have the same number of elements, the feed is ignored");
                }
                else
                {
                    reverbFeed = srcDef.reverbFeed;
                    reverbFeedGainLinear = new float[reverbFeed.Length];
                    for (int k = 0; k < reverbFeed.Length; k++) reverbFeedGainLinear[k] = hasGain ? Mathf.Pow(10f, srcDef.reverbFeedGain[k] / 20f) : 1f;
                }
            }
        }

        public void OnAudioFilterRead(float[] data, int channels)
        {
            if (audioReaderCallback_ != null)
            {
                audioReaderCallback_(data, channels);
            }
            // reverb feeds take the signal after the pregain and before the distance gain (5.4.1.3, DSR is linked to the reference level);
            // the distance gain (rolloff curve) is applied after the filter chain
            if (reverbFeed != null)
            {
                for (int k = 0; k < reverbFeed.Length; k++)
                {
                    var unit = MpegReverbUnit.Get(reverbFeed[k]);
                    if (unit != null) unit.Feed(data, channels, pregainLinear * reverbFeedGainLinear[k]);
                }
            }
            if (pregainLinear != 1f)
            {
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] *= pregainLinear;
                }
            }
        }

    } // SpatialAudioSource


}