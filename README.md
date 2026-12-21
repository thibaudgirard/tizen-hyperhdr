# Overscan-HyperHDR

Ambient lighting for Samsung TVs, driven by [HyperHDR](https://github.com/awawa-dev/HyperHDR). A native Tizen service captures the picture on the TV and streams RGB24 images to HyperHDR's FlatBuffers server over the local network. The Raspberry Pi stays in charge of LED layout, smoothing, calibration and driving the WS2812 strip. No Hue bridge or extra HDMI device is required.

> **Based on [Overscan](https://github.com/burkben/Overscan) by [burkben](https://github.com/burkben) and contributors.** The capture path, the protected-content fallback and the panel/service design come from that project. This one replaces its Philips Hue output with HyperHDR. If you have Hue lights, use Overscan. See [Credits](#credits).

**Version 0.2.2, experimental and not yet validated on a TV.** It adds a redesigned English panel and capture fixes ported from Overscan 1.2.10. The last version tested on a TV is [0.1.3](https://github.com/thibaudgirard/tizen-hyperhdr/releases/tag/v0.1.3), whose interface is in French.

With version 0.1.3 and a partner-level certificate (Apps2Samsung), the service starts by itself when the TV boots and resumes the saved session (confirmed on the 75Q60R). Resuming by launching the panel over SDB was confirmed on the Samsung 75Q60R with version 0.1.1. Version 0.1.2 closes the panel on the first HyperHDR acknowledgement while a session is resuming. That automatic close has yet to be verified on the TV.

- **[Install on the TV, step by step](docs/SETUP.md)**: Developer Mode, Partner signing with Apps2Samsung, HyperHDR settings
- [Build, test and technical guide](docs/GUIDE.md)
- [Origins and architecture](docs/ARCHITECTURE.md)

## Quick start

The TPK must be signed for your TV before installation: follow the [installation guide](docs/SETUP.md). Then, for a first try, enable the Flatbuffers Server on the Pi, enter its IPv4 address in the TV panel, and keep port 19400, priority 150, 640 × 360 capture, 96 × 54 output and the 10 images/s cap. While streaming, the edges of the panel light up in one colour per side, so you can check that the strip matches. Turn on **Resume when the TV turns on** if you want it, select **Start**, then press Back to return to what you were watching. Reopen the panel at any time to control the service.

**Full image** mode sends a downscaled copy of the capture. **Edge colours** mode sends a synthetic image built from measurements around the edges of the screen. The latter is enough for an LED strip, but its centre does not represent what is on screen.

The TCP stream is not encrypted. Use it only on a trusted LAN and restrict access to the port on the Pi.

## Credits

- **[Overscan](https://github.com/burkben/Overscan)** by burkben and contributors: the project this one is derived from. Its commit history is preserved in this repository.
- **[tizen-os-ambilight](https://github.com/exzos28/tizen-os-ambilight)** by exzos: the original capture research and code behind Overscan, and the HyperHDR FlatBuffers encoder adapted here.
- **[Apps2Samsung](https://github.com/Apps2Samsung/Apps2Samsung)**: the signing and installation tool recommended in the guide. It is a separate project and is not bundled.
- **[HyperHDR](https://github.com/awawa-dev/HyperHDR)** by awawa-dev: the server that receives the images and drives the LEDs.
- **[Instrument Sans](https://github.com/Instrument/instrument-sans)**: the typeface of the TV panel.
- **[FlatBuffers](https://github.com/google/flatbuffers)** by Google: the serialization library shipped in the package.

This is an unofficial project. It is not affiliated with or endorsed by any of the projects above, nor by Samsung. Please report problems with this version here rather than to Overscan.

## License

[MIT](LICENSE), like Overscan. The original tizen-os-ambilight MIT notice is kept in [LICENSE.upstream](LICENSE.upstream). Component licenses are listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
