# Install on the TV, step by step

This guide goes from the TPK file to lights that follow the TV: Developer Mode, Partner signing with Apps2Samsung, HyperHDR settings, then the panel on the TV. To build the TPK yourself, see [Build and test](GUIDE.md#build-and-test).

Menu names were checked against Apps2Samsung 3.3.1 and HyperHDR 22. They can differ in other versions. The app has only been tested on a Samsung 75Q60R (firmware 1510.0).

## What you need

- A Samsung Tizen TV and a computer on the same network. The TV also needs Internet access during the installation, because it verifies the certificate online.
- HyperHDR already running on a Raspberry Pi or another machine, with your LED strip configured.
- A Samsung account with an email address, used to create the certificate.
- [Apps2Samsung](https://github.com/Apps2Samsung/Apps2Samsung/releases) on the computer.
- The TPK and `SHA256SUMS` from the [releases](https://github.com/thibaudgirard/tizen-hyperhdr/releases), or your own build from `dist/`.

Three addresses are involved. Do not mix them up:

| Address | Where it is used |
|---|---|
| Computer running Apps2Samsung | **Host PC IP** in the TV's Developer Mode |
| TV | Selected in Apps2Samsung |
| HyperHDR machine | Entered in the Overscan-HyperHDR panel on the TV |

Reserve a fixed address for the HyperHDR machine in your router. The panel stores its IP address, not its name.

## 1. Turn on Developer Mode on the TV

1. Find the computer's local IP address. On macOS: System Settings → Network, or `ipconfig getifaddr en0`.
2. On the TV, press Home and open **Apps**. On Tizen 10, also open **App Settings**.
3. Type **1 2 3 4 5** with the number keys, or with the on-screen number pad (the **123** button).
4. Switch **Developer Mode** on.
5. In **Host PC IP**, enter the **computer's** address, not the Raspberry Pi's, then confirm.
6. Restart the TV fully: hold the power button until the logo shows, or unplug it for 30 seconds. Standby is not a restart.

If the computer's address changes later, update **Host PC IP** and restart the TV before the next installation.

## 2. Sign as Partner and install with Apps2Samsung

**Why Partner?** The app asks the TV to start its service at boot (`on-boot`) and to restart it if it stops (`auto-restart`). Tizen only honours these settings for apps signed at the Partner level. With a Public certificate, the installation may be refused or the automatic start ignored.

1. Check the download, from the folder that holds both files:

   ```sh
   shasum -a 256 -c SHA256SUMS
   ```

2. Make a copy of the TPK and use the copy from here on. The checksum only applies to the original file.
3. Open Apps2Samsung and select the TV. If it is not ready, press **Fix Developer Mode** and follow the steps shown.
4. Open **Settings → Installing** and set:
   - the certificate to **Samsung certificate**, not Tizen certificate;
   - **Level** to **Partner**. Automatic should also choose Partner for this app, but forcing it removes any doubt;
   - **Install over installed version**, to keep the app's settings when you update.
5. On the **Install** tab, choose **Install a file…** and select the copy of the TPK.
6. Press **Install**. The first time, a browser opens: sign in to your Samsung account to create the certificate.
7. Wait for the installation to finish. **Overscan-HyperHDR** then appears in the TV's apps.

With the Apps2Samsung command line, the equivalent is:

```sh
apps2samsung-cli install Overscan-HyperHDR-copy.tpk --tv TV_IP --samsung-cert --partner
```

**Keep the certificate.** Updates must be signed with the same author certificate, or the TV will refuse to replace the app. Save it with **Export certificate…** and keep that file private.

**Do not share the re-signed TPK.** Its certificates are tied to your Samsung account and your TV. Share the original file instead.

## 3. Configure HyperHDR

Open the HyperHDR web interface, by default `http://HYPERHDR_IP:8090`.

1. **Check the LEDs first.** In **Remote Control**, set a solid colour and check the strip. Fix wiring, colour order and layout in **LED Hardware** before going further. Then clear the colour so that it does not take priority over the TV.
2. **Enable the receiver.** In **Advanced → Network Services → Flatbuffers Server**, set:

   | Setting | Value |
   |---|---|
   | Enable | On |
   | Port | `19400` |
   | Timeout | `5` seconds (default) |
   | HDR to SDR tone mapping | Off to begin with |
   | Scale NV12 frame size to 25% | Off. It has no use here, because the app sends RGB24 |

   Save the settings.
3. **Open the port if there is a firewall.** Allow TCP 19400 from the TV's address only. For example, with `ufw` on the Pi:

   ```sh
   sudo ufw allow from TV_IP to any port 19400 proto tcp
   ```

   The stream is neither encrypted nor authenticated. Never forward this port to the Internet.
4. **Check the priorities.** HyperHDR shows the source with the lowest priority number. The app uses 150 by default. If another source, such as a USB grabber or an effect, has a lower number, stop it or change the priority in the TV panel (50 to 250).

About **HDR to SDR tone mapping**: the app does not send HDR metadata. Only try this option if colours look washed out with HDR content, with a LUT file suited to your setup, and compare with SDR content before keeping it.

## 4. Start from the TV

1. Open **Overscan-HyperHDR** on the TV. The arrow keys move, **OK** changes a setting or presses a button, and **Back** cancels a change or leaves the panel.
2. Select **HyperHDR address** and press OK. Up/down or the number keys change each number, and OK moves to the next. Keep the other defaults for a first try:

   | Setting | Default |
   |---|---|
   | Port | 19400 |
   | Priority | 150 |
   | Image sent | 96 × 54 |
   | Max images per second | 10 |
   | Capture size | 640 × 360 |

3. Set **Resume when the TV turns on** to **On**, then select **Start**. While the lights are following the TV, the edges of the panel are amber above, blue on the right, green below and pink on the left. Your strip should show the same colours on the same sides. If it does not, correct the LED layout or colour order in HyperHDR.
4. Press Back and play a video.
5. In HyperHDR, open **Remote Control → Source Selection**. **Overscan-HyperHDR** should be listed and active, with **Auto Selection** on.

If you change a setting while the lights are running, select **Restart with new settings** to apply it.

Version 0.1.3 has a different panel, in French, where the arrow keys change values directly: **Démarrer** is Start, **Démarrer + reprise à distance** starts and also resumes when the TV turns on, **Arrêter** is Stop and **Actualiser** is Refresh.

## 5. Check the automatic start

1. With the session running, unplug the TV for 30 seconds, then turn it back on.
2. Do not open the panel. The source should come back in HyperHDR by itself once the TV is on the network.

If it only comes back after you open the panel, the TV is ignoring the start at boot. Check that the app was signed at the **Partner** level, then sign and install it again.

## Troubleshooting

| Problem | What to check |
|---|---|
| Apps2Samsung does not find the TV | Same network, TV on, Developer Mode on. You can add the TV by IP address |
| "Developer Mode IP doesn't match" | **Host PC IP** must be the computer's current address. Correct it, then restart the TV |
| Developer Mode is on but the TV is not ready | Unplug the TV for a minute or two |
| Certificate rejected, `[118, -12]` | TV connected to the Internet, with the right date and time. Then create a new certificate |
| Operation not allowed, `[118, -4]` | **Level** set to **Partner**. The TV may also have an older Tizen version than the app requires (Tizen 5.0) |
| Different or mismatched author certificate | Restore the certificate used the first time. Otherwise, remove the app from the TV and install it again, which erases its settings |
| Panel shows "HyperHDR is not reachable" | HyperHDR's address, port 19400, Flatbuffers Server enabled, firewall |
| Panel shows "HyperHDR refused priority" | Choose a priority between 50 and 250 |
| Panel shows "This TV does not share its picture" | This TV's firmware does not offer the capture functions the app needs |
| Source listed in HyperHDR but LEDs show something else | Another source has a lower priority number, or **Auto Selection** is off |
| Only edge colours, not a full image | Normal when the TV refuses full capture, for example with some protected content |
| Wrong colours or positions | Test with a solid colour in HyperHDR, then check **LED Hardware** |

If Overscan is installed too, stop its sync first: both apps use the TV's capture. For more tests and technical details, see [the full guide](GUIDE.md).
