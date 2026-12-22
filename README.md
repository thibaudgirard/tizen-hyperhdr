# tizen-hyperhdr

Ambient lighting for Samsung TVs, driven by [HyperHDR](https://github.com/awawa-dev/HyperHDR). A native Tizen service captures the picture on the TV and streams RGB24 images to HyperHDR's FlatBuffers server over the local network. The Raspberry Pi stays in charge of LED layout, smoothing, calibration and driving the WS2812 strip. No Hue bridge or extra HDMI device is required.

On the TV and in HyperHDR, the app appears as **Overscan-HyperHDR**.

> **Based on [Overscan](https://github.com/burkben/Overscan) by [burkben](https://github.com/burkben) and contributors.** The capture path, the protected-content fallback and the panel/service design come from that project. This one replaces its Philips Hue output with HyperHDR. If you have Hue lights, use Overscan. See [Credits](#credits).

![The panel while the lights are following the TV, with one colour along each edge](docs/images/panel-streaming.png)

- **Runs on the TV itself.** It works with the TV's own apps as well as HDMI sources, and can resume by itself when the TV turns on.
- **Checks your strip for you.** While the panel is open, each edge has its own colour, so the wall shows whether the LEDs work and are the right way round.
- **Set up with the remote.** Changed settings can be applied while the lights are running.

## Compatibility

Tested on one TV so far, a **Samsung 75Q60R** (2019, firmware 1510.0), with version 0.2.3. YouTube, Netflix, Prime Video, Nuvio and a PS5 over HDMI all work. The package targets Tizen 5.0 and relies on private capture functions in the TV's firmware, so other models may not work. If you try one, please [report the result](https://github.com/thibaudgirard/tizen-hyperhdr/issues).

You need [HyperHDR](https://github.com/awawa-dev/HyperHDR) on your network, and a Samsung account to sign the app for your TV. Starting when the TV turns on requires a Partner-level certificate, which Apps2Samsung can create.

## Get started

Download the TPK from the [releases page](https://github.com/thibaudgirard/tizen-hyperhdr/releases), then follow the guide:

- **[Install on the TV, step by step](docs/SETUP.md)**: Developer Mode, Partner signing with Apps2Samsung, HyperHDR settings
- [Build, test and technical guide](docs/GUIDE.md)
- [Origins and architecture](docs/ARCHITECTURE.md)

![Editing the HyperHDR address with the remote](docs/images/panel-edit-address.png)

*Both pictures come from the desktop preview. Text can look slightly different on a TV.*

## How it captures

**Full image** mode sends a downscaled copy of the capture. **Edge colours** mode sends a synthetic image built from measurements around the edges of the screen. The latter is enough for an LED strip, but its centre does not represent what is on screen.

The TCP stream is not encrypted. Use it only on a trusted LAN and restrict access to the port on the Pi.

## Credits

- **[Overscan](https://github.com/burkben/Overscan)** by burkben and contributors: the project this one is derived from. Its commit history is preserved in this repository.
- **[tizen-os-ambilight](https://github.com/exzos28/tizen-os-ambilight)** by exzos: the original capture research and code behind Overscan, and the HyperHDR FlatBuffers encoder adapted here.
- **[Apps2Samsung](https://github.com/Apps2Samsung/Apps2Samsung)**: the signing and installation tool recommended in the guide. It is a separate project and is not bundled.
- **[HyperHDR](https://github.com/awawa-dev/HyperHDR)** by awawa-dev: the server that receives the images and drives the LEDs.
- **[Instrument Sans](https://github.com/Instrument/instrument-sans)**: the typeface of the TV panel.
- **[FlatBuffers](https://github.com/google/flatbuffers)** by Google: the serialization library shipped in the package.

This app was developed with the help of [Claude Code](https://claude.com/claude-code), Anthropic's coding assistant, and tested by the author on a Samsung 75Q60R.

This is an unofficial project. It is not affiliated with or endorsed by any of the projects above, nor by Samsung. Please report problems with this version here rather than to Overscan.

## License

[MIT](LICENSE), like Overscan. The original tizen-os-ambilight MIT notice is kept in [LICENSE.upstream](LICENSE.upstream). Component licenses are listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
