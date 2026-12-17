using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using Exiled.API.Extensions;
using Exiled.API.Features.Toys;
using UnityEngine;
using VoiceChat.Codec;
using VoiceChat.Codec.Enums;
using VoiceChat.Networking;
using zCore.Data;

namespace zCore.Features
{
    public sealed partial class Tablet
    {
        private byte[][] clickFrames;
        private bool audioUnavailable;

        // Krótki, syntetyczny dźwięk. Opus przyjmuje bloki 10 ms w mono przy 48 kHz.
        internal static float[] ClickSamples()
        {
            var samples = new float[480 * 3];
            for (int i = 0; i < samples.Length; i++)
            {
                double t = i / 48000d;
                samples[i] = (float)(.36 * Math.Min(1, i / 30d) * Math.Exp(-210 * t) *
                    (Math.Sin(2 * Math.PI * 1180 * t) + .25 * Math.Sin(2 * Math.PI * 2050 * t)));
            }
            return samples;
        }

        private static byte[][] EncodeClick()
        {
            var samples = ClickSamples();
            var frames = new List<byte[]>();
            using var encoder = new OpusEncoder(OpusApplicationType.RestrictedLowDelay);
            var pcm = new float[480];
            var bytes = new byte[512];
            for (int offset = 0; offset < samples.Length; offset += pcm.Length)
            {
                Array.Copy(samples, offset, pcm, 0, pcm.Length);
                int count = encoder.Encode(pcm, bytes, pcm.Length);
                if (count < 1 || count > bytes.Length) throw new InvalidOperationException("Błąd kodowania Opus.");
                frames.Add(bytes.Take(count).ToArray());
            }
            return frames.ToArray();
        }

        private void AttachSpeaker(Player player, Panel panel)
        {
            if (audioUnavailable) return;
            try
            {
                clickFrames ??= EncodeClick();
                var used = new HashSet<byte>(AdminToy.List.OfType<Speaker>().Select(x => x.ControllerId));
                int id = 254;
                while (id > 0 && used.Contains((byte)id)) id--;
                if (id == 0) return;
                var speaker = Speaker.Create(null, panel.Anchor, .6f, false, 1, 15, (byte)id, false);
                speaker.ControllerId = (byte)id;
                speaker.IsSpatial = false;
                speaker.Volume = .6f;
                panel.Attach(player, speaker, Vector3.zero);
                panel.Speaker = speaker;
            }
            catch (Exception e)
            {
                audioUnavailable = true;
                Log.Warn($"Dźwięk tabletu przełączony na sygnał gry. {e.Message}");
            }
        }

        private void Click(Player player, PlayerProfile p, Panel panel)
        {
            if (p.Career.Quiet) return;
            if (panel.Speaker != null && !audioUnavailable)
            {
                try
                {
                    // Ramki trafiają tylko do właściciela tabletu, więc inni gracze nie słyszą kliknięć.
                    foreach (var frame in clickFrames) player.Connection.Send(new AudioMessage(panel.Speaker.ControllerId, frame, frame.Length));
                    return;
                }
                catch (Exception e)
                {
                    audioUnavailable = true;
                    Log.Warn($"Błąd odtwarzania kliknięcia. {e.Message}");
                }
            }
            player.PlayBeepSound();
        }
    }
}
