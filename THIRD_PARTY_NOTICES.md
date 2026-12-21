# Third-party notices

Existing upstream copyrights are retained. Each license governs its own component.

## Included in the source or the TV package

| Component | Role | License and notice |
| --- | --- | --- |
| [Overscan](https://github.com/burkben/Overscan) by burkben and contributors | Base project: capture, protected-content fallback, panel/service design, icon | [MIT](LICENSE), also bundled as `res/licenses/Overscan.txt` |
| [tizen-os-ambilight](https://github.com/exzos28/tizen-os-ambilight) by exzos | Original capture code and adapted HyperHDR protocol encoder | [MIT](LICENSE.upstream), also bundled as `res/licenses/tizen-os-ambilight.txt` |
| [Google.FlatBuffers](https://github.com/google/flatbuffers) | Serialization library, shipped as `Google.FlatBuffers.dll` | [Apache-2.0](tv/ui/res/licenses/FlatBuffers.txt), also bundled as `res/licenses/FlatBuffers.txt` |
| [Instrument Sans](https://github.com/Instrument/instrument-sans) | Typeface of the TV panel, Medium and SemiBold | [SIL OFL 1.1](tv/ui/res/licenses/InstrumentSans-OFL.txt), also bundled as `res/licenses/InstrumentSans-OFL.txt` |

The capture library is supplied by the TV firmware and loaded at runtime. No proprietary Samsung capture binary is redistributed.

The Hue client, Json.NET, Bouncy Castle and the other menu fonts used by Overscan are not part of this project. Build and installation tools are obtained separately under their own terms.
