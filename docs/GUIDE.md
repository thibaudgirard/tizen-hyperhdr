# From the Mac to a first run on the TV

## Build and test

Install the [.NET SDK 6.0.428](https://dotnet.microsoft.com/en-us/download/dotnet/6.0) for your Mac's architecture, and Python 3. The first restore accesses NuGet. The .NET 6 SDK is out of support and is used only to reproduce the historical build chain. The TV projects target tizen50.

From the repository root, with `dotnet` in your PATH, run

```sh
dotnet --version
dotnet build tests/Tests.csproj -c Release
python3 tests/wire.py
./scripts/build.sh
(cd dist && shasum -a 256 -c SHA256SUMS)
```

If you keep a local SDK in `.toolchain` and packages in `.cache` (both ignored by Git), you can reuse them with

```sh
export PATH="$PWD/.toolchain:$PATH" DOTNET_CLI_HOME="$PWD/.cache" NUGET_PACKAGES="$PWD/.cache/packages"
```

The test only opens a socket on 127.0.0.1 with an ephemeral port. The Python peer independently decodes the registration, dimensions, type, duration and pixels. It drops the first connection and checks that a second registration follows. The C# test also covers the NV12 matrix, the four edges, and the rejection of invalid metadata and settings.

The installable result is **dist/Overscan-HyperHDR-0.1.4.tpk**, built from the UI project so that both applications are merged. The TPK of the service subproject is incomplete. The script checks the merged manifest, the assemblies, the notices and the digests referenced in the signatures. It does not check whether the TV trusts the certificates.

## Sign and install

1. Stop Overscan's sync to free the capture. The two packages have different IDs and can both stay installed.
2. On the TV, open **Apps**, enter **12345**, enable developer mode, enter the local IP address of the **Mac you install from**, then restart as instructed on screen. The Pi is the video destination and plays a different role.
3. The ordinary build is signed with the SDK's test certificates. The method documented by [Overscan](https://github.com/burkben/Overscan/blob/main/docs/INSTALL.md) is to give **a copy** of the TPK to [Apps2Samsung](https://github.com/Apps2Samsung/Apps2Samsung/releases), select the TV and the local package, then follow the signing and installation steps. The checksum provided applies to the TPK before any re-signing.
4. If you already have a valid Samsung TV profile, you can use the author certificate and the distributor certificate that authorizes this TV's DUID. With Tizen Studio and its Samsung Certificate extension, keep these certificates outside the repository. The project's SDK recognizes the MSBuild variables `AuthorPath`, `AuthorPass`, `DistributorPath` and `DistributorPass`. Export them locally from your secret manager, then run `./scripts/build.sh` again. You still need to verify the result on the TV. Keep the same author key for updates.
5. To install that signed package with the Tizen CLI and SDB, connect the Mac and the TV to the same LAN, then use the target name reported by the tools. If Samsung's device manager offers **Permit to install applications**, apply it for this TV.

```sh
sdb connect TV_IP:26101
sdb devices
tizen install -n Overscan-HyperHDR-0.1.4.tpk -- dist
```

This command assumes that only one TV is connected. If a certificate error occurs, check the TV profile, DUID, expiry date and author key. Root access is not required. Do not uninstall Overscan to work around a signing problem with this project.

## First run

- On the Pi, first check the strip with a solid HyperHDR colour. Release that source after the test. Enable the **FlatBuffers** server on TCP port **19400** and allow connections from the TV's address. Do not expose this port to the Internet.
- Open **Overscan-HyperHDR**. Up/down selects a field, left/right changes its value, and the number keys let you quickly enter the address octets, port, priority and frame rate. Select **Start**, then press **Back**. Reopen the panel and select **Refresh** to see the latest state. To change a session, select **Stop**, edit the settings, then select **Start**. A session opened with **Start** does not resume when the TV is powered on. For that, see [Starting the service at boot](#starting-the-service-at-boot-013).
- In HyperHDR, check the **Overscan-HyperHDR** origin and its priority. Another input with a lower priority number can take over. Use the input preview to tell capture problems from wiring, RGB/GRB order or LED layout problems.
- A **Full image** or **Edge colours** message follows an acknowledged image. To follow transitions without reopening the panel, use `sdb dlog | grep OverscanHDR` if the firmware gives access to the logs. The preview should show the media source during playback. The panel itself can alter the observed image.

## Test matrix on the 75Q60R, firmware 1510.0

| Source | Overscan, in our tests | This project, 0.1.0 |
|---|---|---|
| Native YouTube | Works | To test |
| Native Netflix | Works | To test |
| Native Prime Video | Works | To test |
| PS5 over HDMI, game | Works | To test |
| Netflix on PS5 | Works | To test |
| Disney+ | Not tested | To test |

For each row, note the capture mode, resolution, confirmed images/s, edge orientation and colour changes. If capture is refused and no sampler is available, no usable video pixels can be sent. The success of the Hue version does not by itself prove that full frames are available.

1. Play a test pattern with four distinct edges, then black, white and the primary colours. Check the orientation in the preview, then on the strip.
2. Let it play for at least 10 minutes after closing the panel. Switch apps and HDMI inputs. Check that nothing freezes and note any switches between image and edge measurements.
3. Cut the connection to the Pi for 15 s, then restore it. Check that registration returns at the same priority and that streaming resumes with the current scene. Stop from the panel and check that the input is released.
4. Compare 640 × 360 and 320 × 180 on the capture side, then 96 × 54 and 160 × 90 on the network side. Film the TV and the wall together during a black/white alternation to measure end-to-end latency. Watch the Pi's load, the throughput and the confirmed images/s. The configured frame rate is a cap.
5. Test standby and a restart. Check that the settings persist, then start again manually. Record any firmware restriction on background services separately.

## Check resuming by remote launch

1. Install version 0.1.2 with the same signing identity. In the panel, select **Start + remote resume**. If a session is already running, stop it first. Wait for the first images in HyperHDR and leave the panel.
2. Restart the TV and leave the panel closed. Once the TV is back on the network, launch the panel over SDB from the machine authorized by the TV's developer mode. The example uses a copy of SDB 4.2.36 extracted to `.toolchain/sdb/data/tools/sdb`. Adjust the path to your installation and replace `TV_IP` with the TV's address.

```sh
SDB="$PWD/.toolchain/sdb/data/tools/sdb"
TV="TV_IP"
"$SDB" connect "$TV:26101"
"$SDB" -s "$TV:26101" shell 0 was_execute org.overscan.hyperhdr.ui
```

The 75Q60R accepted the panel launch and resumed the stream with version 0.1.1. Launching the service directly returned `launch failed[400]` with `was_execute` and `closed` with `app_launcher`. With version 0.1.2, check that the panel closes after the first confirmed image and that the source stays visible in HyperHDR. Pressing a navigation key keeps the panel open. After ten seconds without confirmation, the panel stays open and shows the latest available state. The panel can also close automatically if you open it manually and that triggers this first resume.

Once this is validated, a permanent host authorized by developer mode can run these commands when Home Assistant detects that the TV is turning on and SDB is available. Version 0.1.2 still waits for this external trigger after a restart. In the panel, **Stop** clears the permission to resume and **Start** opens a manual session.

## Starting the service at boot (0.1.3)

Version 0.1.3 declares `on-boot="true"` and `auto-restart="true"` on the service. This was confirmed on the 75Q60R (QE75Q60RATXXC, firmware 1510.0) with a **partner**-level distributor certificate created through Apps2Samsung: after a power cut, the service restarts by itself and the source reappears in HyperHDR without opening the panel or running an SDB command. With a public-level certificate, these attributes may be ignored or the installation refused. The firmware does not expose `dlog` (`log_enable:disabled`), so check the result in HyperHDR. The service code has not changed: on launch, `OnCreate` restarts the session saved with **Start + remote resume**.

1. Sign and install version 0.1.3 or later. Note any installation refusal related to the manifest or privilege level.
2. In the panel, select **Start + remote resume**, wait for the first images in HyperHDR, then leave the panel.
3. Unplug the TV from the mains for 30 s, then turn it back on. Standby alone is not enough, because it can keep the process alive. Do not open the panel or run any SDB command.
4. Success: the source appears in HyperHDR with no action. Where logs are available, `sdb dlog | grep OverscanHDR` shows `Service started` shortly after boot.
5. Failure: nothing arrives until the panel is opened. The firmware is then ignoring the attributes. Go back to the external SDB trigger described above.
