# Origins and architecture

## References reviewed

| Project and local revision | License and dependencies observed | Capture and output | Decision |
|---|---|---|---|
| [Overscan](https://github.com/burkben/Overscan), `160b4809d6a0` | MIT, with the exzos MIT notice. Tizen.NET SDK 1.1.9, netstandard2.0 core, private Json.NET, and Bouncy Castle for the Hue path | `tv/service/Sampler.cs` calls the firmware capture and processes NV12 planes. `Sampler.Protected.cs` uses the colour sampler when capture is refused. Hue Entertainment discovery, pairing and session, with HueStream over DTLS | Reuse the capture, return-value validation, sampler safeguard and API 5 panel/service model. Remove pairing, Hue zone calculations, DTLS and the related dependencies. |
| [HyperTizen](https://github.com/reisxd/HyperTizen/tree/9e71bf2f65e5b2e5d17e625ac5b60d680cc1a069), `9e71bf2` | GPLv3. The service project targets tizen90 and uses SkiaSharp, Json.NET and Rssdp | `Capturer.cs` measures points through libvideoenhance and produces a PNG/base64 image. JSON commands over WebSocket to Hyperion/HyperHDR | Reference for comparison only. No code, binary or asset reused. The firmware version check in that project does not make its TPK compatible with API 5. |
| [tizen-os-ambilight](https://github.com/exzos28/tizen-os-ambilight/tree/8b132b06427ff7fb5c104008bfc445b834a913f6), `8b132b0` | MIT. tizen60 service (Tizen 5.5) with Google.FlatBuffers 25.2.10. Optional ESP32 firmware developed with PlatformIO | Edge measurements, UDP to an ESP32, or a synthetic image sent to HyperHDR over FlatBuffers/TCP | Adapt `HyperHdrProtocol.cs` under MIT. Keep a separate network client compatible with netstandard2.0. No ESP32 component required. |

The MIT notices of both source projects and the Apache 2.0 license of Google.FlatBuffers are included in the TPK. Samsung libraries are still supplied by the TV. The three working clones are excluded from the distribution. This project starts from the Overscan revision shown above. Capture changes up to Overscan 1.2.10 have since been reviewed; see [Upstream sync](#upstream-sync).

## The path of an image

1. **Panel** — `tv/ui` targets tizen50. The remote control edits the settings, which are saved with Tizen Preference when streaming starts. AppControl sends commands to this project's own application ID. Only the panel in the same package can start or stop the service. `PanelModel` holds the state and remote control rules and `PanelScene` the layout, without Tizen types, so both are tested on a computer; `PanelRenderer` draws the scene with NUI. The TV captures the panel as well, which is why its coloured edges can serve as a check of the strip.
2. **Capture** — `tv/service` targets tizen50. The service keeps Overscan's 32-bit native contract and its return-value and geometry checks. It picks a native size known to work upstream and reuses the planes. An invalid return never triggers a send. After several explicit refusals, the upstream edge sampler can take over. There is no guarantee that these private libraries are available on other firmware.
3. **Colours** — `core/Images.cs` downsamples directly into the RGB24 vector with the limited-range YUV matrix used by Overscan. In edge mode, the samples form a ring ordered top, right, bottom, left. Each pixel of the synthetic image takes the colour of the nearest edge. There is no double smoothing and no Hue gamut mapping. The conversion does not carry HDR metadata and does not perform PQ tone mapping.
4. **Transport** — `Connection` registers the origin and requires the priority to be confirmed. Each request carries a four-byte big-endian length and a FlatBuffer that follows the [HyperHDR schema](https://github.com/awawa-dev/HyperHDR/blob/master/include/flatbuffers/parser/hyperhdr_request.fbs). The image uses the RawImage type and a duration of 1500 ms, so that a stale image is released. The image packet is built once per session, then its pixels are replaced in place.
5. **Load and recovery** — A single worker thread and no frame queue. The next capture waits for the previous reply. This bounds memory and lowers the frame rate if the LAN slows down. TCP_NODELAY is set, connecting is limited to 3 s, and reads and writes to 2 s per operation. On error, the connection is closed and registration is retried after 0.5 to 8 s. Stopping closes the socket. If the session has not ended after 5 s, because a firmware call hangs for example, the service ends its own process and the next request starts a new one. The panel then names the step that hung. A periodic log entry reports the confirmed frame rate. At 96 × 54 and 10 images/s, the theoretical RGB payload is 155,520 bytes/s, excluding framing.
6. **Home Assistant** — A possible extension on the Pi side. An adapter could observe the origin and priority through HyperHDR, expose a source presence sensor and control the LED output. Controlling TV capture remotely would need a separate authenticated channel. This version has no HTTP command service, Home Assistant credentials or MQTT subscription.

## Upstream sync

Reviewed up to Overscan 1.2.10 (`d0f6bfd`). Overscan and this project have diverged too far for a plain merge, so useful changes are ported by hand and the upstream history is then recorded with `git merge -s ours`.

- **Ported:** the sampler crash marker is retried once per TV boot; each edge point is the median of four spots; capture backs off to 250 ms after six consecutive failures.
- **Not ported:** everything related to Hue, the menu, the local API and Home Assistant, Art Mode, standby and wake handling, the still-picture guard, and alternative video capture.

## What to measure on the 75Q60R

The cost of the firmware capture may outweigh the network cost. Compare resolutions at the same frame rate, then frame rates at the same resolution. Validate colours with a test pattern before changing the coefficients. The confirmed image counter does not measure the delay between a pixel being displayed and the strip lighting up.
