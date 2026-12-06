# NeoHub

A real-time web portal for monitoring and controlling DSC PowerSeries NEO alarm panels via the ITv2 (TLink) protocol. Built with Blazor Server, MudBlazor, and MediatR.

[![Build and Publish Docker Image](https://github.com/BrianHumlicek/NeoHub/actions/workflows/docker-publish.yml/badge.svg)](https://github.com/BrianHumlicek/NeoHub/actions/workflows/docker-publish.yml)

## 🐳 Container Images

| Registry | Image | Pull Command |
|---|---|---|
| GitHub Container Registry | [`ghcr.io/brianhumlicek/neohub`](https://ghcr.io/brianhumlicek/neohub) | `docker pull ghcr.io/brianhumlicek/NeoHub:latest` |
| Docker Hub | [`brianhumlicek/neohub`](https://hub.docker.com/r/brianhumlicek/neohub) | `docker pull brianhumlicek/NeoHub:latest` |

---

## 🚀 Quick Start

### Docker Compose (Recommended)

1. Clone the repository (or download the `docker-compose.yml`):

````````
git clone https://github.com/BrianHumlicek/NeoHub.git
cd NeoHub
````````

<details>
<summary>docker-compose.yml</summary>

````````yaml
version: '3.8'

services:
  neohub:
    image: ghcr.io/brianhumlicek/neohub:latest
    container_name: neohub
    ports:
      - "8080:5181"
      - "8443:8181"
      - "3072:3072"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ASPNETCORE_URLS=http://+:8080
      - EnableHttps=false
    volumes:
      - ./persist:/app/persist
    restart: unless-stopped
````````

</details>

### Docker Run

Alternatively, you can run the container directly using the Docker CLI:

````````
docker run -d --name neohub \
  -p 8080:5181 \
  -p 8443:8181 \
  -p 3072:3072 \
  -e ASPNETCORE_ENVIRONMENT=Production \
  -e ASPNETCORE_URLS=http://+:8080 \
  -e EnableHttps=false \
  -v ./persist:/app/persist \
  ghcr.io/brianhumlicek/neohub:latest
````````

### Getting Started

2. Start the container:

````````
docker-compose up -d
````````

3. Verify the UI is accessible at `http://localhost:8080` — you should see the Connections page:

   ![NeoHub Connections page before configuration](docs/images/connections-no-config.jpg)

4. Gather the information needed for panel programming (see [Before You Begin](#before-you-begin))

---

## 🔧 DSC Panel Programming

Before configuring NeoHub, your DSC PowerSeries NEO panel must be programmed to connect to your NeoHub server. All programming is done in **Installer Mode**.

### Before You Begin

Before opening the panel keypad, gather the following information and have something to write with — you will need to record values from the panel during programming.

#### What you need to know

- [ ] **Installer Code** — The default is `5555`. If that doesn't work, contact whoever originally commissioned the panel. A factory reset will restore the default, but will erase all existing programming and may disrupt any monitoring services currently connected to the panel.
- [ ] **NeoHub server IP address** — The IP address of the machine running NeoHub, reachable from the panel's network.
- [ ] **NeoHub listen port** — Default is `3072`. Only needed if you changed it.
- [ ] **Existing integrations** — Determine if any integration slots are already in use (e.g., Alarm.com, NEO Go, or other monitoring services). You will need to choose an unused slot to avoid disrupting existing services. If you are unsure, your monitoring provider or installer can tell you.
- [ ] **Firmware version** — The instructions below are written for **firmware v5.0+**. Communicator boards with older firmware (e.g., v4.1) use different subsection numbers and a different configuration process. If your panel has firmware prior to v5.0, see [Firmware v4.1 Configuration](#firmware-v41-configuration) instead.

#### What you will record from the panel

Have a place to write down these values — you will enter them into NeoHub's Settings page after programming:

- [ ] **Integration ID** (`[851][422]`) — A 12-digit read-only identifier unique to your panel
- [ ] **Type 2 Access Code** — The 32-character hex key you program for your chosen integration slot (only if you change it from the default)

### Entering Installer Mode

Once you have the information above and a way to write down settings from the panel, go to your alarm keypad.

1. **Enter Installer Configuration:** Press `*` `8` followed by your Installer Code (e.g., `*` `8` `5` `5` `5` `5` for the default)
2. **Navigate to the Alt Communicator section:** Enter `851`
3. **Read the Integration ID (`[422]`):**
   - Enter subsection `422`
   - The display will show the first 6 digits of your Integration ID — use the **right arrow** to scroll and reveal the remaining 6 digits (scrolling past the end will exit the subsection)
   - Write down all 12 digits and label it **Integration Identification Number `[851][422]`**
4. **Choose your integration group:**

   The panel supports **4 integration groups**, each allowing a separate integration server (e.g., Alarm.com, NEO Go, NeoHub) to be configured independently. All groups share the same Integration ID (`[422]`), but every other subsection has its own copy per group. The subsection numbers for each group are offset by 27:

   | Parameter               | Group 1 | Group 2 | Group 3 | Group 4 |
   |-------------------------|---------|---------|---------|---------|
   | Type 1 Access Code      |   `423` |   `450` |   `477` |   `504` |
   | Integration Options     |   `425` |   `452` |   `479` |   `506` |
   | Polling / Notifications |   `426` |   `453` |   `480` |   `507` |
   | Server IP Address       |   `428` |   `455` |   `482` |   `509` |
   | Server Port             |   `429` |   `456` |   `483` |   `510` |
   | Type 2 Access Code      |   `700` |   `701` |   `702` |   `703` |

   > ⚠️ **If you have a third-party service** (e.g., Alarm.com) already configured on your panel, it is using one of these groups. **Do not overwrite its settings.** Pick an unused group for NeoHub. If you are unsure which groups are in use, navigate to each group's Server IP subsection (e.g., `428`, `455`, `482`, `509`) — a non-zero IP address means that group is in use. Write down any existing values before making changes so you can restore them if needed.

   The remaining steps use **Group 1** subsection numbers. If you are using a different group, substitute the corresponding subsection number from the table above.

5. **Configure integration options (`[425,452,479,506]`):**
   - Enter subsection `425` (or the corresponding subsection for your group)
   - This controls encryption type and connection method for your integration slot
   - Ensure bits **3**, **4**, and **5** are set, and all other bits are clear
   - Toggle a bit by pressing its number on the keypad — the display should read `--345---` when correct
   - Press `#` to save and return to the subsection menu
6. **Configure polling and notification options (`[426,453,480,507]`):**
   - Enter subsection `426` (or the corresponding subsection for your group)
   - This controls integration polling method, real-time notification enablement, and notification port selection
   - Ensure only bit **3** is set — the display should read `--3-----`
   - Press `#` to save and return to the subsection menu
7. **Set the Integration Server IP address (`[428,455,482,509]`):**
   - Enter subsection `428` (or the corresponding subsection for your group)
   - Enter the IP address of your NeoHub server, 3 digits at a time, using the **right arrow** to advance to the next octet (e.g., for `192.168.1.100` enter `192` → ▶ → `168` → ▶ → `001` → ▶ → `100`)
   - Press `#` to save and return to the subsection menu
8. **Set the Integration Server port (`[429,456,483,510]`):**
   - Enter subsection `429` (or the corresponding subsection for your group)
   - This sets the port of the NeoHub server in hexadecimal — the default is `0C00` (3072 in decimal)
   - If you haven't changed the listen port in NeoHub, the default should already be correct
   - Press `#` to save and return to the subsection menu
9. **Set the Type 2 Access Code (`[700,701,702,703]`):**
    - Enter subsection `700` (or the corresponding subsection for your group)
    - This is a 32-character hex key used to encrypt traffic between the panel and NeoHub server
    - The factory default is `12345678123456781234567812345678` — NeoHub will connect automatically if this is left unchanged
    - The value is entered 8 characters at a time, using the **right arrow** to advance through all 32 characters
    - If you want to change it, be sure to write down the full 32-character value — you will need it when configuring the NeoHub server
    - Press `#` to save and return to the subsection menu
10. **Exit Installer Mode:** Press `*` `9` `9`

> ⚠️ **Critical:** The values you recorded from the panel (Integration ID and Type 2 Access Code) **must exactly match** what you enter into NeoHub's Settings page. If any value is wrong, the panel will not connect.

<details>
<summary><h3>Firmware v4.1 Configuration</h3></summary>

> ⚠️ This firmware version is still under testing. The subsection numbers differ from v5.0+.

| Subsection | Description | Notes |
|---|---|---|
| `[851][001]` | Panel Static IP address | |
| `[851][002]` | Panel Subnet mask | |
| `[851][003]` | Panel Gateway | |
| `[851][651]` | Panel Integration ID | Read-only |
| `[851][652]` | Access code | Default: `12345678` |
| `[851][664]` | Options | Keep only option 3 on |
| `[851][693]` | NeoHub server address | |
| `[851][697]` | DNS name | Clear this field (optional) |
| `[851][999]` | Restart | Enter `55` to restart |

**NeoHub settings for v4.1:**
- Only the **Type 1 Access Code** is needed (from `[851][652]`)
- Integration ID (from `[851][651]`)
- Server port

</details>

### Next Steps

Once the panel has been configured, return to the NeoHub web UI. If everything is working, you should see a new connection appear on the **Connections** page.

- **If you left the default access codes unchanged**, NeoHub will automatically connect and create settings for that connection — no further action is needed.
- **If you changed the Type 2 Access Code**, NeoHub will detect the connection but prompt you to update the access code. Navigate to the connection's settings, enter the Type 2 Access Code you recorded, and save. Once saved, the panel should connect successfully.

## 🏗️ Architecture

````````markdown
### Key Components

- **DSC.TLink** — Protocol library (ITv2 framing, encryption, session management)
- **MediatR** — Decouples panel messages from business logic via notification handlers
- **Notification Handlers** — Transform panel notifications into application state
- **State Services** — Singleton stores for partition/zone status
- **Event-Driven UI** — Blazor components subscribe to state change events (zero polling)

---

## 🌐 Web UI

| Page | Route | Description |
|---|---|---|
| **Home** | `/` | Dashboard showing all partitions and zones |
| **Zone Details** | `/zones/{sessionId}/{partition}` | Detailed view of zones for a specific partition |
| **Settings** | `/settings` | Edit application configuration (auto-saved to `userSettings.json`) |

### Features

- ✅ **Real-time updates** — UI refreshes instantly when zones open/close
- ✅ **Multi-session support** — Monitor multiple panels simultaneously
- ✅ **Visual zone indicators** — Color-coded chips with status icons
- ✅ **Event-driven architecture** — No polling, all updates triggered by actual panel events
- ✅ **Responsive design** — Works on desktop, tablet, and mobile

### Command results for WebSocket clients

A command sent with a `request_id` gets one `command_result` back. When the panel did not carry the command out, `code` is the panel's number and `code_kind` says which numbering it belongs to: `"response"` (a panel rejection, `Command_Response`) or `"nack"` (the panel interface refused it, `Command_Error`). The two numberings overlap with different meanings. Both are `null` when there is no panel code (session not found, invalid request, no answer in time). `message` is a short English text, for example "Invalid access code", "Panel busy" or "Keypad locked out"; response code 1 reads "Partition not ready to arm" only for arm commands. Commands without `request_id` are answered exactly as before.

A NACK now carries its NACK code in `code` (it used to be `null`). A client that treats `code == 1` on an arm as "not ready" without looking at `code_kind` (the Home Assistant integration up to 1.3.0 does) shows a NACK 1 (`InvalidCommandLength`) as "not ready". Only the text is wrong: the command still fails, and a working panel is not expected to send that NACK. Update the integration together with NeoHub.

### Troubles, keypad alarms, siren and alarm memory for WebSocket clients

`full_state.capabilities` lists `trouble_types`, `keypad_alarms` and `partition_siren_memory`. Every partition in `full_state` and `partition_update` carries:

- `troubles` (as before) and `trouble_types`: the active troubles, the same list on every partition whose `troubles` is true and `[]` otherwise. The labels are `ac_failure`, `tamper` (the cabinet tamper) and `battery_disconnected`, `unknown_<A>_<B>_<C>` (hex) for any other trouble the panel reports, and `unknown`, always last, when the panel reports troubles that none of its trouble messages explains (for example ones that were active before NeoHub connected). These names do not change in later versions.
- `siren`: the partition's siren is sounding.
- `alarm_memory`: an alarm is in the partition's memory (on DSC panels it clears at the next arming).

A change of any of them alone sends a `partition_update`; nothing changes, nothing is sent.

How `troubles` behaves: a new trouble turns it on at once on every partition. A restore never turns it off by itself: when no trouble is left, NeoHub reads the partition status again about 3 s later and turns it off if the panel reports no troubles; otherwise the periodic re-read does (the trouble refresh interval of the panel connection, on the Settings page; with the refresh off the flag follows the troubles the panel reports). The troubles are treated as panel-wide: when a partition that showed troubles reads none, or a read reports none while troubles the panel had named were still active, every partition is cleared. A partition that showed none and reads none does not clear the others, so partitions that disagree do not flap; a partition that still reports troubles keeps its flag until its own next read (in the same round, or one interval later), and with the refresh off until a trouble message leaves no trouble active or the panel reconnects.

The siren turns on and off with the panel's bell messages and is also turned off by any arm or disarm of the partition, so a missed "off" cannot hide the next alarm. The status re-reads may turn it on but never off while the panel's own "on" is current.

A keypad alarm (the F / A / P keys) is sent as its own message, also for a partition the client does not know:

```json
{"type":"keypad_alarm","session_id":"<session>","partition":1,"alarm_type":"fire","code":3,"time":"2000-01-01T00:00:00.000Z"}
```

`alarm_type` is `fire` (code 3) or `unknown` (any other code; the other codes, 9 for example, are not identified). An `unknown` keypad alarm is **not** a confirmed panic or auxiliary key press: on other panels this message also carries conditions that are not key presses, so automations should not treat it as one. `code` is the panel's raw value and `time` is NeoHub's clock, in UTC. Each session in `full_state` carries the last one as `last_keypad_alarm` (`{partition, alarm_type, code, time}` or `null`), so a client that was reconnecting does not miss it; it is kept in memory while the panel stays connected and is lost when NeoHub restarts.

A keypad alarm does not change the partition's `status` by itself. On a disarmed partition the status stays `disarmed`; on an armed one it becomes `triggered` only when the alarm sounds the siren (see "Alarm" in the next section). Detect keypad alarms with `keypad_alarm`, and alarms on a disarmed partition with `siren`.

These message layouts are inferred from what one PowerSeries Neo panel sent; they are not documented. Anything that does not fit them is logged at Information with its bytes and ignored.

### Exit and entry delays for WebSocket clients

`full_state.capabilities` lists `partition_delay`. A partition's `status` is `arming` while the panel's exit delay runs and `pending` while its entry delay runs, and every partition in `full_state` and `partition_update` carries:

- `delay_type`: `"exit"`, `"entry"` or `null` when no delay runs.
- `delay_seconds`: the seconds the panel last reported for the delay (the whole delay at its start, then 10 when its last seconds begin). It is not a countdown. `null` without a delay, and for an entry delay that NeoHub only knows from the status read after a reconnect.
- `delay_urgent`: the delay is in its last seconds (the keypads beep faster).
- `delay_audible`: whether the keypads sound the exit delay; `null` for the entry delay (its message does not tell) and without a delay.

A change of any of them alone sends a `partition_update` (for example when the last seconds begin).

How `status` behaves around the delays:

- **Exit delay.** `arming` starts with the panel's first exit delay message and lasts until the panel names the arm mode, which it does right after the delay ended; so an arming that the panel turns into Stay because nobody left goes from `arming` straight to `armed_home`. The panel sends its first arm message a few milliseconds before the first exit delay message: NeoHub no longer reports that as an armed status before `arming`. It waits 0.25 s for the exit delay instead, so an arming with no exit delay (Stay with no entry delay, for example) shows its armed status 0.25 s later than in earlier versions.
- **Entry delay.** `pending` starts with the panel's entry delay message and ends with a disarm (`disarmed`), with the alarm when the delay runs out (`triggered`, see the next point), with the panel's message that the delay ended while no siren sounds (back to the armed status of before), or with any other status the panel reports. After a reconnect during an entry delay the status read gives `pending` too.
- **Alarm.** `triggered` starts when the siren of a partition that is armed or in its entry delay turns on; `siren` and `status` change in the same `partition_update`. So an entry delay that runs out goes from `pending` to `triggered`. It ends with a disarm (`disarmed`) or with any other status the panel reports. When the siren stops and no disarm follows (the panel's bell time-out), `siren` turns off at once and `status` returns to the armed status of before 2 s later: the panel reports the siren off a moment (0.3 s when it was captured) before the disarm that stopped it, and waiting keeps an armed status from showing between `triggered` and `disarmed`. `triggered` follows the `siren` flag and nothing else: an alarm that does not sound the siren, an alarm on a disarmed partition (a fire key, for example) and a siren that starts during the exit delay do not change the status. If the panel ever sounds the siren of an armed partition for something that is not an alarm, that shows as `triggered` too. The status read after a reconnect gives `triggered` for the panel's alarm bit, as it always did (this one also while disarmed, and until an arm or disarm, the siren stopping or the next status read ends it), and now also for a sounding siren on an armed partition.
- **When the panel does not say how it ends**, NeoHub does not wait forever and logs a Warning: 2 s after the exit delay ended with no arm mode (or after an arm message with no mode and no exit delay) the status becomes the last mode the panel named since the partition was disarmed, else `armed_away`; a delay whose end is not reported is ended 10 s after the seconds it last reported (an entry delay known only from a status read: after 265 s), the entry delay back to the armed status, the exit delay like the 2 s case.

The entry delay message (`Notification_Entry_Delay`, 0x0231) is not documented; its layout `[partition][flags][seconds]` is inferred from what one PowerSeries Neo panel sent (flags 01 with 45 s at the start, 03 with 10 s for the last seconds, 00 with 0 s at the end). NeoHub takes flags 00 with 0 s as the end and anything else as a running delay, and bit 02 as "last seconds"; bit 01 is not given a meaning. The exit delay uses other flag values. A message that does not fit the layout is logged at Information with its bytes and ignored.

### Arm and disarm events for WebSocket clients

`full_state.capabilities` lists `arm_disarm_events`. For every arm or disarm the panel reports, NeoHub broadcasts:

```json
{"type":"arm_disarm","session_id":"...","partition":1,"action":"disarm","mode":"Disarm","method":"access_code","user":7,"user_label":"Test User","time":"2026-01-01T10:00:00.123Z"}
```

- `action`: `disarm`, `arm_away`, `arm_home`, `arm_night`, `arm` (an arm message that names no mode: a keypad arming with a code gives `arm` and then a second event with the mode) or `other` (every mode NeoHub has no armed status for; `mode` still names it).
- `mode`: the panel's arm mode by name (`Disarm`, `AwayArm`, `StayArm`, `NightArm`, `UserArm`, ...), a number when it has no name.
- `method`: `access_code`, `function_key`, or `null` when the panel named neither.
- `user`: the user number the panel reported, or `null` when it reported none (user 0).
- `user_label`: that user's name, trimmed, or `null` when there is no user or NeoHub knows no name for it.
- `time`: when NeoHub received the message (UTC, NeoHub's clock).

It is an event, not a state: it is sent once, is not part of `full_state`, and nothing is sent for the state a panel reports when it connects or reconnects (arm and disarm messages of the panel's initial burst are logged at Information and discarded). `partition_update` and `full_state` are unchanged by it; the status still travels in `partition_update`, and the order of the two messages is not fixed. A client that does not know the message type should ignore it.

What the user number means comes from the panel. On the one PowerSeries Neo this was captured from, a disarm carried the number of the user whose code was used, from a keypad (`access_code`) and from a WebSocket `disarm` command with a code (`function_key`) alike; an arm by WebSocket command and a one-touch arm at a keypad carried user 0, so `user` is `null` for them. Access codes are never part of the message or of the log.

The names are the panel's user labels. NeoHub reads them right after each connect to the panel, once the state has been sent to the clients (the same read the Users page does first; it needs no access code), again whenever the Users page reads the users, and whenever the panel sends a label by itself. A name changed at a keypad shows after the next of those. When the Users page has read the users, the name it shows is the one used. An event in the first seconds after a connect, before the labels have been read, carries `user` without `user_label`; so does every event when the label read fails (each request waits 5 s at most, the first one that is not answered ends the read, and the whole read ends after 30 s). The Users page and the trouble re-reads start when the label read is over.

### Experimental: FAP commands (Fire / Auxiliary / Panic)

> **Warning:** a FAP command raises a **real alarm**. The panel sounds it and reports it to the monitoring station.

The WebSocket message `activate_fap` asks the panel to raise a Fire, Auxiliary or Panic alarm on a partition, as the F / A / P keys of a keypad do:

```json
{"type":"activate_fap","session_id":"<session>","partition":1,"fap_type":"fire","request_id":"<id>"}
```

- **Off by default.** Turn on **Allow FAP commands** on the Settings page (Application Settings, "Panel control") and save. The switch applies only when you press Save: below it the page shows whether FAP commands are in effect now, and every page of the web UI shows a red banner while they are on. Only the value saved in the settings file (`userSettings.json`) counts: an environment variable or command-line argument cannot turn FAP commands on (one that tries is logged as ignored). While it is off, `activate_fap` is refused and nothing is sent to the panel. The `fap` capability in `full_state` is listed only while it is on, and NeoHub pushes a new `full_state` when the setting changes. Turn it on only for a test agreed with the monitoring station, and off again afterwards.
- All fields are required: `partition` must be a known partition of the session, and `fap_type` must be exactly `fire`, `auxiliary` or `panic`. Anything else is refused before any panel traffic.
- The command is sent **once** and never retried. With no answer from the panel the reply is "No answer from the panel: the alarm may still have been triggered". Check the panel before you send it again.
- The setting is checked again right before the command is written to the panel, so a command that waits for the panel session (for example right after the panel reconnected) is not sent once the setting is off. A command that could not be written before NeoHub stopped waiting is never sent later; its reply says "The FAP command was not sent: ..."
- There is no FAP button in the web UI, and the Dev Console does not offer the command.
- **Untested on a real panel.** The message layout (`[sequence][partition][type]`, fire 0, auxiliary 1, panic 2, no access code) comes from another open-source ITv2 integration (LawPaul/HA_DSC_Neo_ITv2). The panel's reply is undocumented, and the auxiliary and panic keys may be disabled in the panel's programming.

---

## 🔌 Ports

| Port | Protocol | Purpose |
|---|---|---|
| `5181` | HTTP | Web UI |
| `7013` | HTTPS | Web UI (secure) |
| `3072` | TCP | Panel ITv2 connection (configurable) |

---

## 🛠️ Building from Source

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Local Development

````````

---

## 📖 Protocol Reference

For more details about the DSC ITv2 (TLink) protocol, see:
- [DSC TLink Library](https://github.com/BrianHumlicek/DSC-TLink) (underlying protocol implementation)
- DSC Integration Guide (consult your dealer/integrator documentation)

---

## 🐛 Troubleshooting

### Panel won't connect

1. Verify network connectivity: `ping <panel-ip>` and `ping <server-ip>` (from panel side if accessible)
2. Check firewall rules allow TCP port `3072` (or your configured `ListenPort`)
3. Verify panel is programmed with correct IP address and port
4. Check Docker logs: `docker logs NeoHub`

### "Waiting for partition status data..."

- The panel has connected but hasn't sent partition status yet
- This is normal on first connection — wait a few seconds
- Partition status is broadcast automatically by the panel every few minutes

### "Session replaced by a newer connection" in the log

The panel opened a new connection before NeoHub noticed that the old one was gone. The new connection takes over: NeoHub closes the old one without END_SESSION, keeps the partition and zone state, and reads the panel status again. Commands go to the new connection. When the old connection is torn down, nothing is removed.

### Encryption errors in logs

- Verify the Integration ID, Type 1, and Type 2 codes in `userSettings.json` **exactly match** the panel programming
- Type 2 code is case-sensitive hex (A-F must match)

### Trace logs contain access codes

At the Trace log level (Diagnostics page) NeoHub logs the raw bytes of every packet it sends to the panel, including the access code of an arm, disarm or bypass command. Use Trace only briefly, and do not share such a log. The default level does not log access codes.

### Check logs

````````

---

## 🤝 Contributing

Issues and pull requests are welcome! For major changes, please open an issue first to discuss the proposed changes.

---

## 🙏 Acknowledgements

Built with:
- [Blazor](https://dotnet.microsoft.com/apps/aspnet/web-apps/blazor) — .NET web framework
- [MudBlazor](https://mudblazor.com/) — Material Design component library
- [MediatR](https://github.com/jbogard/MediatR) — In-process messaging
- [DSC TLink](https://github.com/BrianHumlicek/DSC-TLink) — ITv2 protocol library
