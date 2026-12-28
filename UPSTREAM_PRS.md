# Upstream PR drafts for BrianHumlicek/NeoHub

> **Drafts only.** Nothing in this file has been submitted upstream. Nothing may be
> submitted (no PR, issue or comment) without the owner's explicit OK.

This fork is upstream `master` (61a1a0e) plus these commits, in this order:

| Commit subject | Upstream status |
|---|---|
| `Remove the exact disconnected WebSocket client` | Upstream PR #45, carried unchanged (section B) |
| `Add arm_home_instant / arm_away_instant WebSocket commands` | Draft PR (section A) |
| `Add "Stay Instant" arm button to the home page` | Optional second commit of the same draft PR (section A) |
| `Add UPSTREAM_PRS.md with upstream PR drafts` | Fork only, never submit |
| `Carry the panel response code through SessionResponse and PanelCommandResult` | Draft PR (section D) |
| `Bound the panel answer wait for PanelCommandService commands at 8 s` | Draft PR (section D) |
| `Show "Partition not ready to arm (zone open)" for arm rejections with code 1` | Draft PR (section D); its text is made neutral by section D commit 11 |
| `Answer WebSocket commands that carry a request_id with command_result` | Draft PR (section D) |
| `Send the partition ready state to WebSocket clients` | Draft PR (section D) |
| `Add upstream PR draft D: command results and partition ready state` | Fork only, never submit |
| `Report a panel interface NACK as a failed command_result` | Draft PR (section D) |
| `Redact access codes from logged client messages` | Draft PR (section D) |
| `Keep a failed command_result send out of the generic error path` | Draft PR (section D) |
| `Send ready as false while the partition is not disarmed` | Draft PR (section D) |
| `Leave bypass programming after an unanswered ConfigurationEnter` | Draft PR (section D) |
| `Update upstream PR draft D after review` | Fork only, never submit |
| `Use the neutral text "Partition not ready to arm" for arm rejections with code 1` | Draft PR (section D, commit 11) |
| `Read the partition trouble flag in the connect-time status pull` | Draft PR (section E) |
| `Send the partition trouble flag to WebSocket clients` | Draft PR (section E) |
| `Let SessionCommand callers log their own failures` | Draft PR (section E) |
| `Track PanelCommandService commands in progress per session` | Draft PR (section E) |
| `Re-read the partition trouble flag periodically` | Draft PR (section E) |
| `Re-read the trouble flag right after an arm is rejected with code 1` | Draft PR (section E) |
| `Log undecoded panel notifications once per command word` | Draft PR (section E) |
| `End a trouble refresh round when the panel does not answer` | Draft PR (section E) |
| `Add upstream PR draft E: partition trouble state` | Fork only, never submit |
| `Rate-limit trouble read warnings per partition` | Draft PR (section E) |
| `Log when the trouble refresh pauses for programming mode` | Draft PR (section E) |
| `Do not dump undecoded payloads of access code commands` | Draft PR (section E) |
| `Update upstream PR draft E after review` | Fork only, never submit |
| `Warn once per session while trouble reads keep failing` | Draft PR (section E) |
| `Update upstream PR draft E for the session-wide warning` | Fork only, never submit |
| `Do not let a timed-out request receiver take a later answer` | Draft PR (section E) |
| `Guard the session's pending receivers with a lock` | Draft PR (section E) |
| `Remove a session's in-progress count when no command runs` | Draft PR (section E) |
| `Hide undecoded payloads of more commands that can carry a code` | Draft PR (section E) |
| `Use at least 10 s between trouble refresh rounds` | Draft PR (section E) |
| `Keep a requested trouble re-read while a command waits for the panel` | Draft PR (section E) |
| `Do not let the trouble refresh recreate a removed session` | Draft PR (section E) |
| `Log a trouble read ended by a disconnect at Debug` | Draft PR (section E) |
| `Log the first unexpected trouble refresh error at Warning` | Draft PR (section E) |
| `Explain why the trouble refresh also checks ConfigLock` | Draft PR (section E) |
| `Update upstream PR draft E after the second review` | Fork only, never submit |
| `Add an xUnit test project for NeoHub and DSC.TLink` | Optional; the tests of sections F, G, H and I need it (upstream has its own test project since PR #65, so this commit conflicts with it) |
| `Make closing an ITv2Session idempotent and add AbandonAsync` | Draft PR (section F) |
| `Let the newest panel connection take over its session id` | Draft PR (section F) |
| `Add English texts for panel response and NACK codes` | Draft PR (section G) |
| `Report code_kind and the new rejection texts in command_result` | Draft PR (section G) |
| `Add the ModuleControl_Activate_FAP message behind a fail-closed gate` | Draft PR (section H, experimental) |
| `Add the AllowFapCommands application setting, off by default` | Draft PR (section H) |
| `Add the experimental activate_fap WebSocket command` | Draft PR (section H) |
| `Document command results, FAP commands and the session takeover` | README parts of sections F, G and H |
| `Add upstream PR drafts F, G and H` | Fork only, never submit |
| `Test FAP replies that are only an ack, each gate alone, and a real close` | Draft PR (section H, with one test for section F) |
| `Reload the settings right after saving them` | Draft PR (section H) |
| `Update upstream PR drafts F, G and H` | Fork only, never submit |
| `Parse trouble detail, keypad alarm, bell and alarm memory notifications` | Draft PR (section I) |
| `Pass trouble detail notifications on from the connect burst` | Draft PR (section I) |
| `Keep the active trouble details per session and send trouble_types` | Draft PR (section I) |
| `Send keypad alarms to WebSocket clients as keypad_alarm` | Draft PR (section I) |
| `Accept several trouble detail records, state 02 and only 1 to 4 byte CompactInts` | Draft PR (section I) |
| `Track the partition siren and alarm memory and send them to clients` | Draft PR (section I) |
| `Clear the troubles of every partition when one that showed them reads none` | Draft PR (section I) |
| `Document trouble types, keypad alarms, siren and alarm memory` | README part of section I (and of section G's compatibility note) |
| `Add upstream PR draft I; research notes in G and H` | Fork only, never submit |
| `Give the Settings page its own copy of the settings` | Draft PR (section H) |
| `Read the FAP setting only from the saved settings file` | Draft PR (section H) |
| `Check the FAP setting again right before the command is written` | Draft PR (section H) |
| `Guard the partition and zone dictionaries of a session with a lock` | Draft PR (section I); its `PanelStateService` part also fixes an upstream race on its own |
| `Send the trouble, siren and memory values of one moment to clients` | Draft PR (section I) |
| `Keep an extra trouble read requested before the refresh has started` | Draft PR (section I) |
| `Clear every partition when a status read ends troubles the panel named` | Draft PR (section I) |
| `Update upstream PR drafts F, H and I after review` | Fork only, never submit |
| `Decode the entry delay notification (0x0231)` | Draft PR (section J) |
| `Report the entry delay as pending and keep arming until the panel names the mode` | Draft PR (section J) |
| `README: exit and entry delays for WebSocket clients` | README part of section J |
| `Tests: use DoesNotContain for the check that nothing was logged at Warning` | Draft PR (section J); squash into its second commit |
| `Log arm and disarm notifications of the connect burst at Information` | Draft PR (section K) |
| `Read the user labels after the connect pull` | Draft PR (section K) |
| `Send arm and disarm events to WebSocket clients as arm_disarm` | Draft PR (section K) |
| `README: arm and disarm events for WebSocket clients` | README part of section K |
| `Add upstream PR drafts J and K` | Fork only, never submit |
| `Report Triggered while the siren of an armed partition sounds` | Draft PR (section J); can be left out, see there |
| `README: the triggered status for WebSocket clients` | README part of section J, with the commit above |
| `UPSTREAM_PRS.md: Triggered from the siren in draft J` | Fork only, never submit |
| `Say that the siren of a re-read can change the status` | Draft PR (section J); squash into `Report Triggered while the siren of an armed partition sounds` |
| `UPSTREAM_PRS.md: list the Triggered commits` | Fork only, never submit |
| `Add tests that reproduce the zone map bit order problem` | Fork only: upstream has the fix and its own tests |
| `Fix zone assignment bitmaps read and written MSB-first (upstream issue 56)` | Upstream PR #65 (e267cbe), carried; this fork keeps its own test project |
| `Size zone assignment table up front so unread sections do not crash` | Upstream PR #65 (cd745b8), carried unchanged |
| `Test zone map edits, round trips and files saved by 0.5.1` | Fork only: more tests for upstream PR #65 |
| `Read and write Partition Enable [200] as one bitmask byte (upstream issue 63)` | Upstream PR #68 (2072aa1), carried unchanged apart from one test of this fork |
| `Do not enable partitions from an old file, and refuse one without a section` | No draft yet. Upstream `master` (e1c6eb4) has both problems: a file saved before PR #68 loads with unused partitions enabled, and a file without the zone map loads as an empty one |
| `Do not lose a refused write, and check the partition mask before changing it` | No draft yet. Upstream `master` (e1c6eb4) has the same write path |
| `UPSTREAM_PRS.md: list the zone map and partition mask commits` | Fork only, never submit |
| `Change panel settings only from the values the panel still has` | No draft yet. Upstream `master` (e1c6eb4) has the same pages and write path |
| `Check a whole save before its first write, and add zones before taking them off` | No draft yet; belongs to the commit above |
| `Check the partitions a zone stays on, and show a failed save without a connection` | No draft yet; belongs to the commit above |
| `Make the same partition checks in the partition window as in the zone window` | No draft yet; belongs to the commit above |

Section C is the research record for fire / auxiliary / panic activation (`ModuleControl_Activate_FAP`, 0x0908). It is now implemented, gated and experimental, as section H.
Section D is a separate draft PR (command results, panel response codes, an 8 s bound on the panel's answer, partition ready state). It builds on section A.
Section E is a separate draft PR (partition trouble flag kept current and sent to clients, log of undecoded panel notifications). It builds on section D.
Section F is a separate draft PR (an overlapping panel reconnect no longer loses the session). It fixes an upstream bug and does not depend on A, D or E apart from small hand merges.
Section G is a separate draft PR (texts for panel response and NACK codes, `code_kind` in `command_result`). It builds on section D.
Section H is a separate draft PR (experimental FAP command, off unless enabled in the settings). It builds on sections D and G.
Section I is a separate draft PR (trouble types, keypad alarms, siren and alarm memory). It builds on section E (trouble flag and re-reads) and uses section F's test helpers.
Section J is a separate draft PR (the entry delay as `pending`, delay details for clients, `arming` until the panel names the arm mode and, in two commits that can be left out, `triggered` while the siren of an armed partition sounds). It answers upstream issue #50. It builds on section I (the partition's siren and alarm memory, the status read rules, the tests' helpers).
Section K is a separate draft PR (an `arm_disarm` event with the user the panel reports, and the user labels read at connect). It builds on section J only through shared files and test helpers.

---

## A. Add arm_home_instant / arm_away_instant WebSocket commands

- **Proposed title:** `Add arm_home_instant / arm_away_instant WebSocket commands`
- **Base branch:** `master`
- **Commits to cherry-pick, in this order, onto a new branch made from upstream `master`:**
  1. `Add arm_home_instant / arm_away_instant WebSocket commands` (required)
  2. `Add "Stay Instant" arm button to the home page` (optional; leave it out if the maintainer wants API changes only)

  Do not include `Remove the exact disconnected WebSocket client` (that is PR #45) or the UPSTREAM_PRS.md commit.
  Both commits were cherry-picked onto upstream `master` 61a1a0e without PR #45 in a scratch clone:
  they apply without conflicts, and the solution builds with 14 warnings and 0 errors, the same warnings as `master`
  (only the source offset of the existing Home.razor `MaxWidth` MUD0002 warning moves, because of the added button).
- **Issue #54:** the issue (read through a page summarizer on 2026-11-17) asks for (1) new client messages `arm_home_instant`
  (`StayArmWithNoEntryDelay`) and, optionally, `arm_away_instant`, and (2) optionally, an extra field in
  `partition_update` / `PartitionDto` showing the active arming mode. This PR does item 1 only, so the body
  says "Related to #54".

### PR body

````markdown
## Summary

Adds two WebSocket client messages that arm a partition with the existing `ArmingMode` values `StayArmWithNoEntryDelay` and `AwayArmWithNoEntryDelay`:

| `type` | `ArmingMode` sent to the panel |
|---|---|
| `arm_home_instant` | `StayArmWithNoEntryDelay` (7) |
| `arm_away_instant` | `AwayArmWithNoEntryDelay` (8), untested on a real panel |

The payload is the same as for `arm_home` / `arm_away`:

```json
{"type": "arm_home_instant", "session_id": "<session id>", "partition_number": 1, "code": null}
```

`code` is optional. When it is missing or null, the connection's default access code is used, as for `arm_home`.

An optional second commit adds a "Stay Instant" button to the home page, next to Away / Stay / Night, with the same enable condition.

Related to #54. This implements item 1 of that issue; the optional `partition_update` field from item 2 is not part of this PR.

## Motivation

The only arm messages in the WebSocket API are `arm_away` (AwayArm), `arm_home` (StayArm) and `arm_night` (NightArm). Clients such as the Home Assistant integration therefore cannot use the "Stay Instant" mode (`ArmingMode.StayArmWithNoEntryDelay`) or its Away counterpart, although TLink's `ArmingMode` already has both.

## Changes

- `Api/WebSocket/Models/WebSocketMessage.cs`: new records `ArmHomeInstantMessage` and `ArmAwayInstantMessage`, both deriving from `ArmCommandMessage` and registered with `[JsonDerivedType]` as `arm_home_instant` / `arm_away_instant`.
- `Api/WebSocket/PanelWebSocketHandler.cs`: two new `case`s that call the existing `HandleArmCommandAsync` with mode 7 / mode 8.
- Optional commit, `Components/Pages/Home.razor`: a "Stay Instant" button that calls `ArmPartitionAsync(..., ArmingMode.StayArmWithNoEntryDelay)`.

There are no TLink changes and no changes to existing message types, their mappings or `ArmDisarmNotificationHandler`.

## Test evidence

Tested on a PowerSeries Neo panel (HS2032 class) with a TL280-family communicator, ITv2 with Type 1 encryption. The arm commands were sent from NeoHub's Dev Console as `ModuleControl Partition Arm Control` with a valid user code, not through the new WebSocket messages:

- `StayArmWithNoEntryDelay` (7) was accepted, and the partition armed with no exit-delay notification (a normal Stay arm on the same panel shows an exit delay). The panel then reported plain `StayArm` (1) in `NotificationArmDisarm`, so the partition shows `armed_home`.
- `InstantStayArm` (17) was rejected with response code 2 (`InvalidProgrammingType`). This is why `arm_home_instant` uses mode 7.
- `AwayArmWithNoEntryDelay` (8) has not been sent to a real panel.

Offline checks:

- `dotnet build NeoHub.sln`: 14 warnings and 0 errors, the same warnings as `master` (with the optional Home.razor commit, only the source offset of the existing Home.razor `MaxWidth` MUD0002 warning moves).
- A throwaway console harness (not part of this PR) deserialized messages with the handler's own `_jsonOptions` and called `ProcessMessageAsync` with fake services:
  - `arm_home` → `StayArm` (1), `arm_away` → `AwayArm` (2), `arm_night` → `NightArm` (4); `disarm` and `bypass_zone` route as before.
  - `arm_home_instant` → mode 7 and `arm_away_instant` → mode 8. `code` is passed through, and is null when it is missing.
  - Everything sent to clients (`partition_update` for every status value, `zone_update`, `error`, `full_state`) is byte-identical to `master`.
- `ArmDisarmNotificationHandler` already maps 7 → `armed_home` and 8 → `armed_away`.

Untested:

- The new WebSocket messages end to end on a real panel (the panel test above used the Dev Console).
- Mode 8 / `arm_away_instant` on any real panel.
- Entry-delay behaviour of modes 7 and 8: not observed. "No entry delay" is only the name of the `ArmingMode` values.
- The Home.razor button on a real panel.

## Compatibility

- Additive only. Existing messages map exactly as before, and the partition status values sent to clients are unchanged. A Stay Instant arm shows as `armed_home`, so clients cannot tell it apart from a normal Stay arm (that is item 2 of #54).
- An older NeoHub answers the new types with an `error` message whose text is `Invalid JSON: Read unrecognized type discriminator id 'arm_home_instant'. ...` (the apostrophes are sent escaped as `\u0027`), and does not arm. Clients should only send them to a NeoHub version that has them.
- As for every existing message, `type` must be the first JSON property, because .NET 8 `System.Text.Json` polymorphic deserialization only reads the discriminator there. The Home Assistant integration's client already sends it first.
````

### Checklist for the owner before submitting

- [ ] The owner has given an explicit OK to open this PR.
- [ ] Re-read #54. Use "Closes #54" only if item 2 (the `partition_update` mode field) is dropped or moved to its own issue; otherwise keep "Related to #54".
- [ ] Fetch upstream `master`. If it has moved past 61a1a0e, cherry-pick onto the new tip, resolve any conflicts and rebuild.
- [ ] Use a dedicated branch for the PR (not `toronto`), so the PR #45 and UPSTREAM_PRS.md commits stay out.
- [ ] Decide whether the `Co-Authored-By` / `Claude-Session` trailers stay in the commit messages sent upstream.
- [ ] Decide whether the Home.razor commit goes in.
- [ ] Do the planned local test: arm with `arm_home_instant` through the WebSocket API (for example from Home Assistant), check that the panel arms and the partition shows `armed_home`, then disarm. Update "Test evidence" and "Untested".
- [ ] Mode 8: either test `arm_away_instant` on the panel and update the text, or submit it marked untested, or drop it from the PR.
- [ ] Check the PR text, logs and screenshots for personal data: no names, addresses, panel or installer IDs, IP addresses, session IDs or access codes.

---

## B. PR #45: Remove the exact disconnected WebSocket client

- Already open upstream by its own author (base `master`, 1 commit, head cd93304; open and without reviews when checked on 2026-11-17).
- This fork carries it unchanged as the commit `Remove the exact disconnected WebSocket client`, a cherry-pick of cd93304 with the same tree and patch.
- **Nothing to submit.** Do not open a duplicate PR.
- Optional: a short supportive comment on #45, only with the owner's OK, and only stating what was actually observed (for example that the fork carries it unchanged and it builds on `master`; add runtime results only after they have been seen).
- When upstream merges or changes #45, drop this commit when the fork is rebased on the new `master`.

Checklist:

- [ ] The owner has given an explicit OK before any comment on #45.
- [ ] Any comment claims only observed results.
- [ ] After an upstream merge, rebase `toronto` and drop the cherry-pick.

---

## C. ModuleControl_Activate_FAP (0x0908): research record

**Decision history.** At first (in the fork's original brief) this was not implemented and not proposed upstream, because no reliable source (working code with a verifiable origin, or protocol documentation) gives the payload of 0x0908, and a guessed layout could report the wrong emergency type to the monitoring station. The owner then decided (addendum 4) to implement LawPaul's layout as an **experimental** command, off by default behind a NeoHub setting, sent once and never retried, and to test it only with the monitoring station on test. That implementation is section H. The findings below still hold: the layout is unverified, and a wrong layout or type byte may fail silently or report the wrong event.

### What exists

- **The enum value only.** `ModuleControl_Activate_FAP = 2312, // 0x0908` in NeoHub and, since 60851d9 (2024-09-09), in DSC-TLink. Per the research, the enum came with a set of ITv2 definitions whose header (DSC-TLink `ITv2_Integration_Options.txt`) names a vendor library, `TSP.Intrusion.Server.ITV2ProtocolLibrary`. No revision of NeoHub, DSC-TLink, their forks or the NeoHub Home Assistant integration defines, sends, tests or documents a 0x0908 message.
- **One encoder, classified as unverified inference.** LawPaul/HA_DSC_Neo_ITv2 `messages.py`@776b170 (lines 1974-2001) encodes `[cmd_seq u8][CompactInt partition][u8 type]` with fire = 0, auxiliary = 1, panic = 2 and no access code. It is not treated as reliable because:
  - its cited source, "dsc-itv2-protocol observations" (rmilecki/dsc-itv2-protocol), has no FAP / 0x0908 content in any of its 17 commits (the npm `dsc-itv2-client` package has none either);
  - the type values are marked "per panel manual", but no manual is named;
  - the sibling 0x0902 layout added in the same file was wrong and had to be fixed later (pcanto a284e01);
  - the FAP block is byte-identical in every checked commit of the repo and its forks (8+ commits), so it was never revisited;
  - its only test is an encode/decode round-trip with no captured bytes, and no document says it was tested on a panel.
- **No 0x0908 in independent ITv2 clients:** npm `dsc-itv2-client` (all 32 published versions, 1.0.7-2.1.0) and the Bentel client (Shikaban/bentel-absoluta-local, master 2eac1a5 and dev ecbe9dd). Vendor ITv2 integration guides (victor 5.2 / 5.6, C-CURE 9000 ITv2 v2.8 and later) list no fire / auxiliary / panic operation. A vendor app set-up document (Connect Alarm) only says that the app can raise a Panic alarm, over a cloud connection that uses "ITv2 and Fibro protocols at the same time"; it does not say which protocol or command carries the panic.

### What is unknown

- **Payload layout:** no source.
- **Type values:** three numberings are in circulation, and none applies to ITv2 0x0908:
  - LawPaul 0 / 1 / 2: unsourced (above);
  - IT-100 serial / Envisalink TPI command 060 with '1' to '3': a different protocol and transport;
  - npm `dsc-itv2-client` AlarmType 4 / 10 / 11: a field of the inbound 0x0840 notification, not of the 0x0908 command.
- **Access code:** unknown. LawPaul sends none, but that is the author's design, not panel evidence. The generic response codes include `InvalidAccessCode` (17) and `AccessCodeRequired` (18), but nothing ties them to 0x0908.
- **Response:** only the generic mechanism is documented, in NeoHub's reverse-engineered protocol doc. A command is answered by `Command_Response` with a `CommandResponseCode`, either synchronously or as a `SimpleAck` followed later by the response. `Command_Error` is a communicator-level protocol NACK; panel (business-logic) rejects arrive as `CommandResponse` codes. (The command IDs, `Command_Error` = 0x0501 and `Command_Response` = 0x0502, come from NeoHub's `ITv2Command.cs`, not from the doc.) The actual reply to 0x0908, and the notifications that follow it, are undocumented.

### Response-behaviour caveat

In LawPaul issue #12 (discussion about the sibling command 0x0915, relayed through a page summarizer, not documentation), wrong body layouts got only a transport `Simple_Ack`, with no `Command_Response`, no `Command_Error` and no zone change: "So a wrong layout fails silently". Issue #11 shows a 0x0902 rejection with code 3 (`UnsupportedModule`). A malformed 0x0908 may therefore fail silently, and response codes cannot be relied on to detect a wrong layout or type value.

### What a safe live test would require

- The owner's explicit decision to test a hypothesis layout (for example LawPaul's), knowing that it is inference.
- Coordination with the monitoring station before the test: the account is put on test, the station confirms it will not dispatch, and afterwards the station confirms which event type (fire / auxiliary / panic) and partition it received, because a wrong type byte could report a different emergency.
- The owner present at the panel, with the disarm / silence procedure ready; one type at a time, on one partition.
- Full logging of the transmitted bytes and of everything that comes back: `Simple_Ack`, `Command_Response` code, `Command_Error`, and follow-up notifications such as 0x0841 (`ModuleStatus_Miscellaneous_NonZone_Alarm_Status`) and 0x023B (`Notification_Partition_Audible_Bell`, which NeoHub does not register and so receives as a `DefaultMessage`).
- Reading the result correctly: a `Simple_Ack` with no `Command_Response` is not success, and no non-zero code is documented for 0x0908.

An authoritative answer would instead need a capture of a vendor tool sending 0x0908, or the vendor library's 0x0908 command class. Obtaining or decompiling that is a licensing decision for the owner and was not done.

### Sources

As recorded in the research notes; "(inference)" and "(discussion)" mark sources that are not reliable evidence for the 0x0908 payload.

- https://github.com/BrianHumlicek/NeoHub NeoHub/TLink/ITv2/Enumerations/ITv2Command.cs:158 @61a1a0e (enum line); ITv2Command.cs:53 (0x023B), :148 (0x0841); ITv2Command.cs:77-78 (`Command_Error` 0x0501, `Command_Response` 0x0502)
- https://github.com/BrianHumlicek/DSC-TLink src/TLink/ITv2/ITv2Command.cs:139 @60851d9 (enum line, first added); vendor-library header in ITv2_Integration_Options.txt
- https://github.com/BrianHumlicek/DSC-TLink references/Connect-Alarm-Panel-Set-Up.pdf @94fddac (pdftotext -layout lines 165, 190-193; vendor app set-up document: the app can raise a Panic, cloud connection via "ITv2 and Fibro"; no protocol, command or payload)
- https://github.com/LawPaul/HA_DSC_Neo_ITv2 custom_components/dsc_neo_itv2/dsc_itv2/messages.py:1536-1545,1948-2010 @776b170 (inference); FAP class at messages.py:1974-2001, "per panel manual" at messages.py:1978; __init__.py:69-73,91,202-216 and docs/services.md:43-56,67 @776b170 (no code field; inference/design); README.md@776b170:188-190 ("Individual modules cite where each detail came from"); test_messages.py:35 (round-trip only); docs/known-limitations.md:69 (only warns that activate_fap reports to the central station)
- https://github.com/pcanto/HA_DSC_Neo_ITv2 commit a284e01 (sibling 0x0902 layout fix)
- https://github.com/rmilecki/dsc-itv2-protocol @aaf2dce (17 commits, no FAP content)
- https://github.com/Shikaban/bentel-absoluta-local master 2eac1a5, dev ecbe9dd (Bentel ITv2 client; command codes 2304, 2305, 2306, 2322, no 2312)
- npm dsc-itv2-client 2.1.0 src/ITV2Client.js:2032-2039 (AlarmType of the 0x0840 notification, not FAP); https://registry.npmjs.org/-/v1/search?text=itv2 lists only dsc-itv2-client and homebridge-dsc-neohub
- https://github.com/openhab/openhab-addons bundles/org.openhab.binding.dscalarm/.../DSCAlarmCode.java:45-46 @542c1aa (IT-100 / TPI, different protocol); crates.io testlive 0.2.0 src/alarminterface/dsc_commands.js:41-51 (IT-100, different protocol)
- https://github.com/BrianHumlicek/NeoHub docs/TLink-ITv2-Protocol.md:472-473,845 @61a1a0e (documentation, reverse-engineered, generic); lines 804-869 (CommandError is a communicator-level NACK, panel rejects are CommandResponse codes)
- NeoHub NeoHub/TLink/ITv2/Enumerations/CommandResponseCode.cs:24-73 @61a1a0e (generic codes; 3 = UnsupportedModule at :33-34; 17/18 at :42-46)
- Vendor integration documents in the public S3 bucket https://s3.amazonaws.com/compatibilitymatrix?prefix=CCURE9000MatrixDocuments/DSC/ and ?prefix=TSP%20Compatibility%20Matrix/victor/DSC/ (77 Neo documents; e.g. DSC_Neo_UserGuide_v3.20.pdf, pdftotext lines 2480-2486: the virtual keypad offers only arm / disarm, bypass / reset and output activate / deactivate)
- https://github.com/LawPaul/HA_DSC_Neo_ITv2/issues/12 "Virtual inputs" (open, 2026-11-09; discussion, 0x0915, wrong layouts fail silently with only a Simple_Ack)
- https://github.com/LawPaul/HA_DSC_Neo_ITv2/issues/11 (2026-10-16; discussion, 0x0902 rejected with code 3)
- https://github.com/BrianHumlicek/NeoHub/issues/42 (discussion, physical keypad F/A/P presses, not 0x0908)

---

## D. Correlated command results, panel response codes and the partition ready state

- **Proposed title:** `WebSocket: command_result for commands with a request_id, and partition ready state`
- **Base branch:** `master`, after section A (or together with it; see below).
- **Commits to cherry-pick, in this order, onto a branch that already has section A's first commit:**
  1. `Carry the panel response code through SessionResponse and PanelCommandResult`
  2. `Bound the panel answer wait for PanelCommandService commands at 8 s`
  3. `Show "Partition not ready to arm (zone open)" for arm rejections with code 1`
  4. `Answer WebSocket commands that carry a request_id with command_result`
  5. `Send the partition ready state to WebSocket clients`
  6. `Report a panel interface NACK as a failed command_result`
  7. `Redact access codes from logged client messages`
  8. `Keep a failed command_result send out of the generic error path`
  9. `Send ready as false while the partition is not disarmed`
  10. `Leave bypass programming after an unanswered ConfigurationEnter`
  11. `Use the neutral text "Partition not ready to arm" for arm rejections with code 1`

  Commits 6-10 came out of review and build on 1-5. Commit 11 replaces the code-1 text of commit 3 with a neutral one,
  because code 1 can have other causes; keep both, or squash them and use commit 11's subject. Do not include PR #45 or
  the UPSTREAM_PRS.md commits.
- **Dependency on section A:** the eleven commits were cherry-picked in a scratch clone onto upstream `master` 61a1a0e plus
  `Add arm_home_instant / arm_away_instant WebSocket commands`: no conflicts, and the solution builds with 14 warnings and
  0 errors, the same warnings as `master`. Onto plain 61a1a0e, commits 1-3 apply cleanly, but commit 4 conflicts in
  `Api/WebSocket/Models/WebSocketMessage.cs`, because its context includes the `arm_home_instant` / `arm_away_instant`
  lines. So either submit this after section A is merged, or resolve that conflict by hand (and then drop the
  instant-arm types from the PR text).
- **TLink is touched:** `SessionResponse` (public record) gains `int? PanelResponseCode` and `string? PanelNack`.
  `SessionMediator` sets `PanelResponseCode` in one line, and for a `Command_Error` answer logs a warning and sets
  `PanelNack` (the NACK code's name) while keeping `Success = true` as before. The `CommandResponseCode` and `ITv2NackCode`
  enums are not renamed or changed. Say this clearly in the PR, since it changes the library's public surface.
- **Independent parts:** commits 1-3 are useful on their own (numeric code for callers, no unbounded wait, a clear UI
  message). If the maintainer prefers smaller PRs, they can go first as their own PR, and commits 4-10 follow.

### PR body

````markdown
## Summary

WebSocket clients can now learn the outcome of a command and whether a partition is ready to arm:

- Commands (`arm_away`, `arm_home`, `arm_night`, `arm_home_instant`, `arm_away_instant`, `disarm`, `bypass_zone`) accept an optional `request_id`. When it is set, the server answers that client, and only that client, with exactly one `command_result`.
- When the panel rejects a command, the numeric panel response code is kept (`SessionResponse.PanelResponseCode`, `PanelCommandResult.PanelResponseCode`) instead of only its description text.
- When the panel interface refuses a command with a NACK (`Command_Error`), `command_result` reports a failure. `SessionMediator` still returns success for it, as before, so the replies without `request_id` and the web UI do not change.
- An arm command rejected with response code 1 is shown as "Partition not ready to arm" in `command_result` and in the home page's error snackbar.
- `PanelCommandService` waits at most 8 s for the panel's answer to each command it sends. Today an unanswered command waits forever.
- `full_state` and `partition_update` carry the partition's ready state (`PartitionState.IsReady` while the partition is disarmed, otherwise `false`), and `full_state` lists `capabilities` so clients can detect these additions.
- The WebSocket handler no longer writes access codes to the log: the lines that log the raw client JSON replace every `code` value with `***`.

Clients that send no `request_id` get the same replies as before.

## Motivation

- A client cannot tell whether an arm or disarm worked: failures produce an `error` message with nothing tying it to the request, and success produces nothing. An automation that arms the alarm cannot report a refusal, for example because a door is open.
- The panel's answer to "arm while a zone is open" is response code 1, whose TLink description is a long generic list ("Cannot Exit Configuration/Ignore Firmware/..."). Users need "not ready to arm".
- NeoHub already tracks `IsReady` (the home page uses it to enable the arm buttons), but WebSocket clients cannot see it.
- TLink's command receivers have no timeout. If the panel never answers, `ArmAsync` / `DisarmAsync` never return, and the WebSocket handler, which awaits each command inline, stops reading that client's messages.

## Protocol additions

Client command, with the new optional field (`type` must stay the first property, as for every message):

```json
{"type": "arm_home", "session_id": "<session id>", "partition_number": 1, "code": null, "request_id": "<client id, at most 64 characters>"}
```

Server answer, to the requesting client only, exactly once per command that has a `request_id`:

```json
{"type": "command_result", "request_id": "<same>", "success": false, "code": 1, "message": "Partition not ready to arm"}
```

| Outcome | `success` | `code` | `message` |
|---|---|---|---|
| Panel accepted | `true` | `null` | `null` |
| Panel rejected | `false` | panel response code (JSON integer) | its description; `"Partition not ready to arm"` for code 1 on any arm command |
| Panel interface refused it with a NACK (`Command_Error`) | `false` | `null` (a NACK code is not a panel response code) | `"Command refused by the panel interface (NACK: <name>)"`, for example `SystemBusy` |
| Session not found, missing access code, transport error, exception | `false` | `null` | the existing error text (`"Processing error: ..."` for an exception) |
| No panel answer within 8 s | `false` | `null` | `"No confirmation from the panel within 8 s; check the partition state"` (the panel may still have acted) |

- With a `request_id`, no `error` message is sent for that command.
- A `request_id` longer than 64 characters is refused with an `error` message, and the command is not run.
- A message that cannot be deserialized still gets the generic `error` message, because its `request_id` cannot be read reliably. That includes a `request_id` that is not a JSON string: the command is then not run (an older server ignores the unknown property and runs it).
- If sending the `command_result` fails (for example because the client has just disconnected), the failure is logged as a warning; no `error` message is sent instead.

State messages:

- `full_state`: each partition gains `"ready": true|false`; the message gains `"capabilities": ["command_result", "partition_ready"]`.
- `partition_update` gains `"ready": true|false`. `PanelStateService.UpdatePartition` raises `PartitionStateChanged` on every update, so a ready-status change without a status change is already broadcast; it now carries the value.
- `ready` is `PartitionState.IsReady` while the partition's effective status is `disarmed`, and `false` otherwise (armed, exit delay, entry delay, alarm, unknown). `IsReady` only changes on ready-status notifications, which the panel sends while disarmed, so after a live arm it keeps its last value (usually `true`); the status pull at startup already sets it to `false` while armed. `PartitionState` and the home page are unchanged.

## Changes

- TLink `ITv2/MediatR/SessionResponse.cs`, `SessionMediator.cs`: `PanelResponseCode` (`int?`, because `CommandResponseCode` is internal) is set when a `CommandResponse` rejects the command. `PanelNack` (`string?`, the name of the internal `ITv2NackCode`) is set when the answer is a `Command_Error`; `Success` stays `true` for it. `ErrorMessage` and `ErrorCode` are unchanged.
- `Services/IPanelCommandService.cs`: `PanelCommandResult` gains `PanelResponseCode`, `UserMessage`, `DisplayMessage` (`UserMessage ?? ErrorMessage`), `PanelNack` and `TimedOut`, and a `Rejected(...)` factory.
- `Services/PanelCommandService.cs`: a `CancellationTokenSource` of 8 s per command, passed to `SessionCommand` and to `WaitAsync`. Because `SessionMediator` turns the cancellation into a failed response, the timeout is detected from the service's own token. `ArmAsync` sets `UserMessage` for code 1. `PanelNack` is passed through on success. When `ConfigurationEnter` times out, `BypassZoneAsync` sends a best-effort `ConfigurationExit` (the panel may have entered user bypass programming late) and still returns the enter's result. Other `SessionCommand` callers (configuration reads, Dev Console, user and access-code services) are unchanged.
- `Components/Pages/Home.razor`: the arm error snackbar shows `DisplayMessage`.
- `Api/WebSocket/Models/WebSocketMessage.cs`: `ICorrelatedCommandMessage` (`RequestId`, `MaxRequestIdLength = 64`) on `ArmCommandMessage` and `BypassZoneMessage`; new `CommandResultMessage` (`command_result`); `Ready` on `PartitionDto` and `PartitionUpdateMessage`; `Capabilities` on `FullStateMessage`.
- `Api/WebSocket/PanelWebSocketHandler.cs`: `RunCommandAsync` / `SendCommandOutcomeAsync` send either the old `error` (no `request_id`) or one `command_result` (a NACK gives a failed one; a failed send is logged, not turned into an `error`); `request_id` length check; `ready` (via `ReadyForClients`) and `capabilities` in `full_state` / `partition_update`; `RedactAccessCodes` for the three lines that log the raw client JSON (trace line for every received message, invalid JSON, processing error). The redaction also covers invalid or cut-off JSON: numbers, escaped quotes, unterminated strings and flat arrays or objects.

## Compatibility

- Additive. Without a `request_id`, every reply is the same as before, byte for byte, including the `error` text for a code-1 arm rejection (the friendly text is only in `command_result` and the UI) and nothing at all for a NACK.
- One behaviour change for all clients: a command the panel does not answer now fails after 8 s (`error`, or `command_result`), where it used to wait forever. A `bypass_zone` whose `ConfigurationEnter` goes unanswered also sends a `ConfigurationExit`, so it fails after up to 16 s.
- Clients should send `request_id` only when `full_state` lists `command_result` in `capabilities`. Older servers ignore the unknown property, so a client that sends it anyway gets the old replies.
- Clients that read `full_state` / `partition_update` strictly must accept the new `ready` and `capabilities` properties.

## Test evidence

Panel (PowerSeries Neo, HS2032 class, TL280-family communicator): arming with `StayArmWithNoEntryDelay` while a door was open was rejected three times with response code 1, and accepted once the door was closed. That is the basis for the code-1 text, which is applied to all arm modes. The text names no cause, because code 1 may also come back for other "not ready" causes (for example a trouble that blocks arming), which could not be tested.

Offline:

- `dotnet build NeoHub.sln` after every commit: 14 warnings and 0 errors, the same warnings as `master` (compared without line numbers).
- A throwaway console harness (not part of this PR) ran the real `PanelWebSocketHandler`, `PanelCommandService`, `PanelStateService` and TLink `SessionMediator`, with a fake `IMediator` that forwards `SessionCommand` to that `SessionMediator` and a fake `IITv2Session` that plays the panel:
  - 69 command scenarios without `request_id` (each command type with success, code 1, code 17, code 18, default code, missing code, unknown session, transport failure, exception, `Command_Error`; invalid JSON; unknown type): replies byte-identical to the base build, also after commits 6-10.
  - With `request_id`, for every command type: success, unknown session, missing access code (disarm / bypass), panel code 1 (arm types get the friendly text, disarm / bypass the description), panel code 17, transport failure, exception, `Command_Error` NACK (`success: false`, `code: null`, "Command refused by the panel interface (NACK: ...)"; a NACK code 1 is not turned into the code-1 text). Exactly one `command_result`, never an `error`, and `code` is a JSON integer.
  - Timeouts with a fake session that never answers: every command type fails after 8.0 s, also when the session ignores the cancellation token, except `bypass_zone` with an unanswered `ConfigurationEnter`, which sends `ConfigurationExit` and fails after 16.0 s with the same message. Bypass where the write and the exit both go unanswered: 16.0 s.
  - `command_result` reaches only the requesting socket; `request_id` of 64 characters accepted, 65 refused without running the command.
  - `full_state` has `capabilities` and `ready`; a ready-status notification with no status change broadcasts `partition_update` with the new `ready`.
  - TLink `MessageReceiver`: after the wait is cancelled, a late panel answer is consumed by the cancelled receiver without an exception while that receiver is still registered; a retry gets its own answer, and both receivers are then removed as completed. If another routed packet has removed the cancelled receiver first, the late answer is published as an unsolicited notification, which NeoHub has no handler for, and the next command works.
  - A partition armed by a live arm notification, with no new ready-status notification, is sent with `ready: false`.
  - With a `request_id`, a reply send that throws gives no `error` message and no Error log line with the request.
  - Over a real `WebSocket` pair, 400 `partition_update` broadcasts overlapping 100 `command_result` replies arrived intact (500 valid JSON frames, 100 distinct request ids).
  - No access code appears in any frame or in any log line of `PanelWebSocketHandler`, including the invalid-JSON and processing-error lines. The redaction was checked on valid JSON, a numeric code, whitespace and newlines around the colon, escaped quotes, an unterminated string, a code with a comma or brace inside, flat arrays and objects, upper-case keys and duplicate keys.

Untested:

- `command_result`, the 8 s bound and `ready` on a real panel.
- Whether the panel NACKs arm or disarm commands at all, and the best-effort `ConfigurationExit` after an unanswered `ConfigurationEnter`.
- `ready` right after a disarm is the last `IsReady` value from before arming until the panel sends a ready-status notification; whether it sends one on disarm is unverified.

## Known limitations (not changed here)

- The handler still processes one message at a time per client, so a second command waits behind the first: up to 8 s per panel command, and up to three 8 s waits for `bypass_zone` (enter, write, exit).
- A `Command_Error` (communicator NACK) is still a success for `SessionMediator` callers, so the web UI and clients without `request_id` treat it as before (no error shown); only `command_result` reports it.
- When the 8 s bound cancels a command, `SessionMediator` still logs "Error handling command" with a `TaskCanceledException` at Error level, followed by `PanelCommandService`'s warning.
- TLink still logs access codes below the default Information level: the Trace line `TX bytes: {Bytes}` in `ITv2Session` dumps each plaintext packet, which carries the access code in BCD (for example `43-21`), and the Debug line `RX detail: {Message}` writes every public property of each decoded inbound message, so the user codes in an `AccessCodeReadResponse` (read by `PanelUserService`) are logged in full (found by reading `MessageLog`, not observed in a log).
- The redaction recognises only the literal key `"code"` (any letter case). A key written with JSON escapes (for example `"\u0063ode"`) or a nested array value is not fully redacted.
````

### Checklist for the owner before submitting

- [ ] The owner has given an explicit OK to open this PR.
- [ ] Section A is merged upstream, or submitted first; otherwise resolve the `WebSocketMessage.cs` conflict by hand and rebuild.
- [ ] Fetch upstream `master`. If it has moved past 61a1a0e, cherry-pick onto the new tip, resolve any conflicts and rebuild.
- [ ] Use a dedicated branch for the PR (not the fork's working branch), so the PR #45 and UPSTREAM_PRS.md commits stay out.
- [ ] Decide whether to split commits 1-3 into their own PR.
- [ ] Decide whether the `Co-Authored-By` / `Claude-Session` trailers stay in the commit messages sent upstream.
- [ ] Do the local test with the owner present: arm with a door open (expect `command_result` with `code` 1 and the friendly text, and the Home Assistant error), arm and disarm normally (expect `success: true`), and watch `ready` follow the door. Update "Test evidence" and "Untested".
- [ ] Check the PR text, logs and screenshots for personal data: no names, addresses, panel or installer IDs, IP addresses, session IDs or access codes.

---

## E. Partition trouble flag for WebSocket clients, and a log of undecoded panel notifications

- **Proposed title:** `Keep the partition trouble flag current and send it to WebSocket clients`
- **Base branch:** `master`, after section D (it uses D's panel response code, 8 s bound and `capabilities`).
- **Commits to cherry-pick, in this order, onto a branch that already has sections A (first commit) and D:**
  1. `Read the partition trouble flag in the connect-time status pull`
  2. `Send the partition trouble flag to WebSocket clients`
  3. `Let SessionCommand callers log their own failures`
  4. `Track PanelCommandService commands in progress per session`
  5. `Re-read the partition trouble flag periodically`
  6. `Re-read the trouble flag right after an arm is rejected with code 1`
  7. `Log undecoded panel notifications once per command word`
  8. `End a trouble refresh round when the panel does not answer`
  9. `Rate-limit trouble read warnings per partition`
  10. `Log when the trouble refresh pauses for programming mode`
  11. `Do not dump undecoded payloads of access code commands`
  12. `Warn once per session while trouble reads keep failing`
  13. `Do not let a timed-out request receiver take a later answer`
  14. `Guard the session's pending receivers with a lock`
  15. `Remove a session's in-progress count when no command runs`
  16. `Hide undecoded payloads of more commands that can carry a code`
  17. `Use at least 10 s between trouble refresh rounds`
  18. `Keep a requested trouble re-read while a command waits for the panel`
  19. `Do not let the trouble refresh recreate a removed session`
  20. `Log a trouble read ended by a disconnect at Debug`
  21. `Log the first unexpected trouble refresh error at Warning`
  22. `Explain why the trouble refresh also checks ConfigLock`

  Commits 9-12 came out of review and build on 1-8 (12 replaces the per-partition warning state of 9). Commits 13-22
  came out of a second review: 13 and 14 fix TLink behaviour that predates this PR but that the re-reads exercise much
  more often; 15-22 fix or document details of 4-12. Do not include PR #45 or the UPSTREAM_PRS.md commits.
- **Dependency:** in a scratch clone, upstream `master` 61a1a0e plus section A's first commit, section D's eleven commits
  and these twenty-two cherry-pick with no conflicts. The solution builds with 14 warnings and 0 errors, the same warnings
  as 61a1a0e (compared without line numbers), and the throwaway harness gives the same results there as on the fork.
- **TLink is touched:** `SessionCommand` (public record) gains `bool LogFailuresAtDebug` (default false; `SessionMediator`
  then logs its failure lines at Debug instead of Warning or Error, same templates). `ConnectionSettings` gains
  `TroubleRefreshIntervalSeconds` (default 60) and `MinimumTroubleRefreshIntervalSeconds` (10). `ITv2Session` gains the
  undecoded-notification log lines and a lock around its pending receivers. `CommandRequestReceiver` no longer matches
  once its wait has ended. Nothing in TLink is renamed or removed. Say this in the PR.
- **Independent parts:** commits 7, 11 and 16 (log of undecoded notifications) stand on their own and could be a separate
  small PR. Commit 13 (stale request receiver) applies on its own to 61a1a0e and builds with the same 14 warnings;
  commit 14 (receivers lock) conflicts there without commit 7, whose lines it sits next to, so it goes with 7 or
  needs a small hand merge.
- **Not in this PR:** no message class or handler for `Notification_Partition_Trouble_Status` (0x023F),
  `ModuleStatus_Trouble_Detail` (0x0817) or `ModuleStatus_Trouble_Detail_Notification` (0x0823), and no `trouble_types`:
  their payload formats are not established. Commit 7 only logs what the panel sends.

### PR body

````markdown
## Summary

WebSocket clients can now see whether the panel reports a trouble (for example AC power loss or a low battery) for a partition, and the flag stays current while the panel is connected:

- `PartitionState.TroublesPresent` comes from `ModulePartitionStatus` (`PartitionStatus2.TroublesPresent`, 0x02), which is already decoded and read by the status pull when a session connects.
- A new hosted service, `PartitionTroubleRefreshService`, re-reads `ModulePartitionStatus` for each partition of a connected session every `TroubleRefreshIntervalSeconds` seconds (a new per-connection setting, default 60, 0 = off) and updates only `TroublesPresent` from it.
- After an arm command is rejected with panel response code 1 (not ready to arm), the rejected partition is re-read 500 ms later in the background, so a client can tell "a trouble blocks arming" from "a zone is open" right away.
- `full_state` partitions and `partition_update` gain `"troubles": true|false`, and `full_state.capabilities` gains `"partition_troubles"`.
- Panel notifications that NeoHub cannot decode are logged at Information once per command word per session, and with their payload in hex at Debug.

## Motivation

- `TroublesPresent` was decoded but unused, and the status pull runs once per connection, so any flag taken from it would go stale (the same reason `triggered` is stale).
- A rejected arm with code 1 says only "not ready". With the trouble flag, a client can tell the user to check the keypad when no zone is open.
- Trouble notifications (`Notification_Partition_Trouble_Status` and the trouble detail messages) have no message classes, so they arrive as `DefaultMessage` and are dropped without a trace at the default log level. Nobody can see what the panel sends when a trouble occurs.

## Protocol additions

```json
{"type": "full_state", "sessions": [{"session_id": "<id>", "name": "<id>", "partitions": [{"partition_number": 1, "name": "Partition 1", "status": "disarmed", "ready": true, "troubles": true}], "zones": [...]}], "capabilities": ["command_result", "partition_ready", "partition_troubles"]}
{"type": "partition_update", "session_id": "<id>", "partition_number": 1, "status": "disarmed", "ready": true, "troubles": true}
```

- `troubles` is `PartitionState.TroublesPresent`. It does not depend on the partition status, and `status` values and the meaning of `ready` do not change.
- A change of `troubles` alone sends one `partition_update`. A re-read that finds no change sends nothing.

## Behaviour of the re-reads

- Setting: `TroubleRefreshIntervalSeconds` in each connection's settings, on the Connections page next to the other per-connection settings. A settings file without the field loads with 60. 0 turns the periodic re-read and the re-read after an arm rejection off; 1 to 9 are used as 10 s (`MinimumTroubleRefreshIntervalSeconds`; the stored value is not changed), so a read is not outstanding almost all the time; a change applies within about 5 s, without a restart.
- A session's worker starts once its connect-time configuration and status pull has finished (`SessionState.IsInitialized`); the first round runs one interval later. It stops when the session disconnects or the host shuts down; a reconnect gets a new worker after its own pull.
- Only `TroublesPresent` is written. `Status`, `IsReady`, the exit delay fields and `LastUpdated` are left alone, so this does not change live `triggered` / `pending` handling or anything clients see today. The change is announced only when the flag changed, through the new `IPanelStateService.TryUpdatePartition`, which announces an entry that is still stored and never creates a session or partition entry (so a disconnect at that moment does not bring the session's state back).
- One read at a time per session. A read is skipped while a `PanelCommandService` command (arm, disarm, bypass; a bypass counts as one operation from enter to exit) is in progress on that session, while the session's `ConfigLock` is held (configuration and user operations), and while the panel reports programming mode (`SessionState.IsInProgrammingMode`, which also covers installer writes from the web UI that do not take `ConfigLock`). The check runs before each partition. A programming-mode pause logs one Information line when it starts and one when it ends, so a flag that never clears is visible.
- Each read waits at most 8 s, as `PanelCommandService` does. When the panel does not answer, the rest of that round is skipped. A failed, refused or timed-out read, an answer for another partition and an answer without the second status byte keep the last value. Per session, the first failure while no partition is failing is a Warning, every further failure is Debug, and "Trouble status reads work again" is logged once every failing partition has been read successfully; so one partition that keeps failing gives one Warning, also while another one answers. `SessionMediator` logs these reads' failures at Debug. A read that fails because the session was disconnected meanwhile is logged at Debug only. An unexpected error in the loop is a Warning the first time, then Debug until a round completes; the loop never stops on it.
- The re-read after a code-1 arm rejection is queued by an event (`IPanelCommandService.ArmRejectedNotReady`) that `ArmAsync` raises after the command stopped counting as in progress. The command's result (`command_result`, the old `error` reply, the UI snackbar) does not wait for it. It is dropped when that partition is being read at that moment, and a periodic read of the partition also serves it. If another command is waiting for the panel when it is due (for example a client retrying the arm at once), it stays queued and is tried every 500 ms until that command has finished; during a configuration operation or programming mode it is dropped and the periodic round covers it.

## Undecoded panel notifications

`ITv2Session` logs every `DefaultMessage` that is not the answer to a pending request, including sub-messages of a `MultipleMessagePacket` and the notifications discarded during the initial burst:

Illustrative lines (the payload bytes are made up; no capture of this message exists):

```
Undecoded panel notification Notification_Partition_Trouble_Status (0x023F), 3 payload bytes; later ones with this command word are logged at Debug only
Undecoded panel notification Notification_Partition_Trouble_Status (0x023F) payload: [XX-XX-XX]
```

For command words whose payload may hold a code or key material, the Debug line gives only the length: the access code and user code families, `Connection_Request_Access`, `AccessLevel_Enter`, `Configuration_Enter` (and its deprecated form), the installer section reads and writes, arm and disarm control (which arrive undecoded under their own name when their typed decoding fails), the virtual keypad words, and the pass-through and encapsulated command wrappers. Other known words and words NeoHub does not know at all get their payload in hex. Nothing is decoded or acted on.

## Changes

- TLink `ITv2/MediatR/SessionCommand.cs`, `SessionMediator.cs`: `LogFailuresAtDebug`.
- TLink `ITv2/ConnectionSettings.cs`: `TroubleRefreshIntervalSeconds` (`[Range(0, 86400)]`, default `DefaultTroubleRefreshIntervalSeconds` = 60), `MinimumTroubleRefreshIntervalSeconds` = 10.
- TLink `ITv2/ITv2Session.cs`: `LogUndecodedNotification(s)`, a per-session set of command words already logged, `MayCarrySecret` with its list of name parts; a lock around `_pendingReceivers` (`RouteToPendingReceiver` replaces `CleanupCompletedReceivers`).
- TLink `ITv2/CommandRequestReceiver.cs`: a receiver whose wait has ended (answered, timed out or disposed) matches nothing.
- `Services/Models/PartitionState.cs`: `TroublesPresent`.
- `Services/Handlers/PanelConfigurationHandler.cs`: the status pull sets `TroublesPresent`.
- `Services/IPanelCommandService.cs`, `PanelCommandService.cs`: `IsCommandInProgress(sessionId)` (per-session counts, removed again at 0), `ArmRejectedNotReady` event and its args; `PanelAnswerTimeout` is `internal` so the refresh uses the same bound.
- `Services/IPanelStateService.cs`, `PanelStateService.cs`: `TryUpdatePartition`, which announces an entry that is still stored and creates nothing; `UpdatePartition` is unchanged.
- `Services/PartitionTroubleRefreshService.cs` (new), registered with `AddHostedService` in `Program.cs`.
- `Services/ConnectionSettingsProvider.cs`: the factory-default trial copy keeps the interval.
- `Components/Pages/Connections.razor`: "Trouble Refresh Interval" field.
- `Api/WebSocket/Models/WebSocketMessage.cs`, `PanelWebSocketHandler.cs`: `Troubles` on `PartitionDto` and `PartitionUpdateMessage`, `partition_troubles` capability.

## Compatibility

- Additive. The replies to commands, with or without `request_id`, are unchanged byte for byte (other than section D's code-1 text). Clients that read `full_state` / `partition_update` strictly must accept the new `troubles` property.
- Clients should use `troubles` only when `full_state` lists `partition_troubles`.
- New traffic to the panel: one `ModulePartitionStatus` request per partition per interval (default 60 s), plus one after each arm rejected with code 1. These are the same requests the connect-time pull already sends.
- New log lines at Information: a trouble flag change ("Partition 1 troubles present" / "cleared"), the first undecoded notification of each command word per session, "Trouble status reads work again" after failures, and the start and end of a programming-mode pause. New Warnings: the first failed read while none was failing, and the first unexpected loop error.

## Test evidence

Offline only (no panel):

- `dotnet build NeoHub.sln` after every commit: 14 warnings and 0 errors, the same warnings as before (compared without line numbers).
- The throwaway harness from section D, extended. It runs the real `PanelConfigurationHandler`, `PartitionTroubleRefreshService`, `PanelCommandService`, `PanelStateService`, `PanelWebSocketHandler` and TLink `SessionMediator`, with a simulated panel behind a fake `IITv2Session`, and the real `ITv2Session` receive pump behind a fake transport:
  - All earlier checks keep their results, except the intended changes: the code-1 text, `troubles` in `full_state` / `partition_update` and the third capability. The replies without `request_id` (69 scenarios plus 5 new ones with a null session id or code 1 on partition 2) are byte-identical to the build before this PR.
  - The connect pull sets `TroublesPresent`. With the interval at 1 s and the pull held for 3 s, no extra read is sent during the pull; the first round follows one interval after it.
  - Unchanged reads send nothing; a troubles-only change sends exactly one `partition_update`; a read whose answer has other status, ready, delay and alarm bits changes only `TroublesPresent` (status, ready, exit delay fields, name and `LastUpdated` compared before and after). A live arm notification is not undone by later reads.
  - No read is sent while an arm waits 8 s for the panel or during a bypass (enter, write, exit). A read the panel never answers ends after 8.0 s, is the only request meanwhile, ends the round, and does not delay a disarm sent during it or an arm sent after it.
  - Transport failure, panel rejection, NACK, an answer for the other partition, a short answer and an exception keep the last value and give exactly one Warning for both partitions together (all categories counted) until the reads work again, and one more after that; `SessionMediator` lines are Debug. With one partition failing every round and the other answering: one Warning, no recovery line in between, one recovery line at the end.
  - No read while the session's `ConfigLock` is held or while the panel reports programming mode (one Information line when the pause starts, one when it ends; a `ConfigLock` skip during the pause does not end it); reads resume afterwards.
  - Interval 0: no reads and no re-read after a code-1 rejection; changing it to 1 at runtime started the reads (first read 2.0 s after the change). A settings file without the field loads 60; 0 and 15 load as written.
  - Disconnect stops the reads; a reconnect starts a new worker after the new pull; `StopAsync` stops everything.
  - Code-1 arm: the `command_result` (or the old `error`) goes out at once; the single re-read follows 0.50 s later, then the `partition_update`. A re-read that hangs does not delay the reply. Disarm code 1, arm code 17 and a code-1 rejection for a partition with no state trigger no re-read. A re-read requested while that partition is being read is dropped; one requested while another partition is being read runs once, 0.5 s after that read.
  - Never two reads at once on a session, and no read reached the panel while a command was outstanding there.
  - Undecoded notifications: Information once per command word per session (pre-ready burst, normal notifications and `MultipleMessagePacket` sub-messages), Debug with the hex payload every time, nothing for typed messages or for a `DefaultMessage` that answers a pending request. `Notification_Access_Code_Length` with a dummy BCD code: length only, no payload, in these lines.
  - No dummy access code appears in any log line or frame.
  - Section T lowers the 10 s floor of commit 17 in the harness, so the 1 s and 2 s intervals in the bullets above are applied as set.
  - Second review (commits 13-22), checked against the build before them as a negative control, where these checks fail: the interval floor (1 and 9 give 10 s, 0 stays off, 15 and 60 are kept; with the floor lowered to 3 s, a setting of 1 s gives the first round 3.0 s after the pull); the name list for length-only payloads (32 enum names hidden, the trouble and status words and unknown words kept); 50 commands for unknown session ids and 20 parallel disarms leave no in-progress entry behind; a code-1 rejection followed at once by an arm the panel never answers: no read while that arm waits, the re-read 0.01 s after it ends (before: no read until the next round), while a re-read due under `ConfigLock` is not retried; a timed-out `ModulePartitionStatus` receiver no longer takes the next read's answer (ack first, no ack, or as a sub-message); `TryUpdatePartition` refuses a removed session or a replaced entry and creates nothing.
  - With the real `ITv2Session` and a simulated panel that sends answers without an ack: after one dropped answer, every later read succeeds (before: every read failed until a heartbeat ack, and partition 2 was not read at all). A disconnect that disposes the session with a read in flight gives no Warning. A throwing `PartitionStateChanged` subscriber gives one Warning and the loop keeps running. A 45 s stress run with four threads sending arms: at most one refresh read at a time, no read started while a command was outstanding, no read under `ConfigLock`, no loop errors.
- A real NeoHub process (no panel), started with a settings file without the new field: it starts, `full_state` lists the three capabilities, the Connections page shows the interval as 60 (and a stored 0 and 5 as written) with the helper text naming the minimum of 10, and it shuts down cleanly.

Untested:

- Everything on a real panel: whether `PartitionStatus2.TroublesPresent` follows a real trouble (AC loss, low battery) and clears again, whether code 1 comes back for an arm blocked by a trouble, and whether the panel sends 0x023F / 0x0823 at all.
- The effect of a status request every 60 s on the panel and the communicator over days.

## Known limitations (not changed here)

- TLink `CommandRequestReceiver` matches a `ModulePartitionStatus` answer by type, not by partition. A late answer to a timed-out read therefore goes to the next read of any partition, if one is waiting; the refresh checks the partition in the answer and keeps the last value. (A timed-out receiver no longer takes later answers; see commit 13.)
- TLink `MessageReceiver`, used for commands such as arm and disarm, has the same pattern that commit 13 fixes for `CommandRequestReceiver`: after a command times out, its receiver stays registered until the next cleanup and still matches a response of the same command type. This predates this PR and is not changed here.
- A command is never held back for a refresh read: a command sent while a read is outstanding goes to the panel at once, so the panel then has two of NeoHub's transactions open. TLink routes both answers correctly (tested with simulated panels, including arm answers inside a `MultipleMessagePacket`), but whether a real panel accepts an arm while one of its `ModulePartitionStatus` requests is unanswered has not been tried. Reads are skipped while a command is in progress, but between that check and the send there is a short window in which a read can follow a command that has just started. A read takes about 0.5 s per partition on a real panel, so at the default interval a read is outstanding for about N x 0.5 s per minute.
- Commands from the Dev Console and other `SessionCommand` callers outside `PanelCommandService` are not tracked as in progress; they are only avoided while they hold `ConfigLock` or the panel reports programming mode.
- The new Debug line still writes the hex payload of undecoded messages whose command word is not on the length-only list, including words NeoHub does not know at all.
- TLink's existing Debug line `RX detail: {Message}` still writes every property of each inbound message, including the payload of an undecoded message of the access code family (seen with a dummy code in the harness). It is not written at the default Information level.
- `PanelConfigurationHandler`'s connect pull sets `IsInitialized` by session id in its `finally`. After a disconnect during the pull, or a fast reconnect while the old pull unwinds, a state can be marked initialised while a new pull is still running; the refresh's `ConfigLock` check keeps reads out of that pull (commit 22 documents this next to the check).
````

### Checklist for the owner before submitting

- [ ] The owner has given an explicit OK to open this PR.
- [ ] Sections A and D are merged upstream, or submitted first.
- [ ] Fetch upstream `master`. If it has moved past 61a1a0e, cherry-pick onto the new tip, resolve any conflicts and rebuild.
- [ ] Use a dedicated branch for the PR (not the fork's working branch), so the PR #45 and UPSTREAM_PRS.md commits stay out.
- [ ] Decide whether commits 7, 11 and 16, and commit 13 (with 14 if 7 goes too), go in their own PRs, and whether to squash, following the code each one changes: 9, 10, 12, 17, 19, 21 and 22 into 5; 18 into 6; 20 into 8; 15 into 4; 11 and 16 into 7.
- [ ] When squashing, fix two commit bodies: commit 7 says "nothing NeoHub sends, such as an access code, is part of it", which commit 11 contradicts (drop that sentence); commit 12 says "The previous commit kept the warning state per partition", which means commit 9.
- [ ] On the owner's panel, before relying on the overlap: with a short interval (for example 10 s), send an arm while a refresh read is outstanding and check that the arm and the read are both answered normally.
- [ ] Decide whether the `Co-Authored-By` / `Claude-Session` trailers stay in the commit messages sent upstream.
- [ ] Do the local test with the owner present: unplug the panel's AC power (or wait for a real trouble) and watch `troubles` turn true within the interval and false after it clears; arm during the trouble with no zone open and note the response code; check the NeoHub log for "Undecoded panel notification" lines. Update "Test evidence" and "Untested".
- [ ] Check the PR text, logs and screenshots for personal data: no names, addresses, panel or installer IDs, IP addresses, session IDs or access codes.

---

## F. An overlapping panel reconnect no longer loses the session

- **Proposed title:** `Let the newest panel connection take over its session id`
- **Base branch:** `master`. It fixes an upstream bug of the same family as PR #45 (a teardown that removes the wrong
  thing after an overlapping reconnect) and needs none of sections A, D or E.
- **Commits to cherry-pick, in this order:**
  1. `Make closing an ITv2Session idempotent and add AbandonAsync`
  2. `Let the newest panel connection take over its session id`
  The tests in both commits need `Add an xUnit test project for NeoHub and DSC.TLink`; see "Dependency".
- **Dependency:** in a scratch clone, onto upstream `master` 61a1a0e plus the test project commit, these two commits need
  three small hand merges: (1) in `ITv2Session.cs` commit 1 conflicts with the context of section E's undecoded-
  notification field (keep only the new `_disposed` field); (2) commit 2's `SessionMediator` hunk uses section E's
  `failureLevel` (use `LogLevel.Warning` instead); (3) commit 2 touches `PartitionTroubleRefreshService`, which only
  section E adds (drop that hunk). With those, `NeoHub` and `DSC.TLink` build with 0 errors and the same 14 warnings
  as 61a1a0e. The test project's helpers use section D and E members (`RedactAccessCodes`, `IsCommandInProgress`,
  `TroubleRefreshIntervalSeconds`), so without them the tests need trimming: drop the trouble refresh from the test
  host and the trouble-read test.
- **TLink is touched:** `IITv2Session` (internal) gains `AbandonAsync()`. In `IITv2SessionManager`, the internal
  member `UnregisterSession(sessionId)` becomes `UnregisterSession(sessionId, session)`, and `IsCurrentSession` is new.
  `SessionConnectedNotification` gains `bool ReplacedConnection { get; init; }`. The connection loop moves into the
  internal `ITv2ConnectionHandler.RunSessionAsync`. No public member is removed. Say this in the PR.

### PR body

````markdown
## Summary

When a panel reconnects before NeoHub notices that its previous TCP connection is gone, the new connection now takes over the session id. Before, the new connection was never registered, and the old connection's teardown then removed the session for good. The panel stayed connected, but NeoHub had no session for it until the next reconnect, which could be hours later.

## The bug (reproduced with the lifecycle code of master)

`ITv2SessionManager.RegisterSession` used `TryAdd`. For the second connection with the same id it only logged "Session already registered". When the old connection ended, the connection handler's `finally` called `UnregisterSession(sessionId)`. That removed the registration (the new connection's id) and published `SessionDisconnectedNotification`, and the lifecycle handler removed the session state. From then on:

- every client command failed with "Session <id> not found", as a `command_result` or an `error`;
- `full_state` listed no session;
- the new connection's notifications still reached the handlers. Clients got `zone_update` and `partition_update` for a session that `full_state` did not list, and a partial state was recreated (one zone, one partition, not initialised). No connect pull and no other per-session work ran for it.

A command sent while both connections overlapped went to the stale connection and failed when that connection was torn down ("A task was canceled." in our test).

A test reproduced this with two simulated connections with the same id, the real MediatR handlers and the real WebSocket handler. It ran on the fork's previous release, whose `ITv2SessionManager`, connection handler, lifecycle handler and lifecycle notifications are identical to master 61a1a0e. A real log showed the same sequence: "Session already registered", later "Session unregistered. Active sessions: 0" and "Removed session state", while the panel stayed connected on the new connection.

## Changes

- **Takeover:** `RegisterSession` replaces a registered session object with the same id (Warning "Session replaced by a newer connection"). It closes the old one with the new `AbandonAsync`, which ends its loop without sending END_SESSION; that connection is stale, and an END_SESSION on it must not reach the panel's session. It then publishes `SessionConnectedNotification` with `ReplacedConnection = true`, so the connect pull runs again on the new connection. The session state is kept, so clients see no gap; the pull refreshes it. The lifecycle handler resets the state's programming mode flag and connect time on a takeover.
- **Compare-and-remove:** `UnregisterSession(sessionId, session)` removes the registration only while that exact session object still owns it, and only then publishes `SessionDisconnectedNotification`. The old connection's teardown after a takeover removes and publishes nothing.
- **Ordered lifecycle:** lifecycle notifications used to be published from an `async void` method. They are now queued per session id, in the order of the registration changes, and each runs after the handlers of the previous one have finished (the Connected handlers include the connect pull). A Disconnected of an old connection therefore completes before the Connected of a newer one starts. `DisconnectSessionAsync` (UI) queues its Disconnected when it removes the registration, not after the dispose, which can take up to 2 s for END_SESSION.
- **Stale notifications dropped:** the connection loop publishes a notification only while its session owns the registration, so a replaced or UI-disconnected connection cannot recreate state.
- **Clean close:** `ITv2Session.DisposeAsync` was not idempotent. The handler's `await using` disposes the session again after the UI disposed it, which threw from the disposed `CancellationTokenSource` and sent END_SESSION twice. The pump and dispose both called `ChannelWriter.Complete()`, so the second call threw; from the pump, that exception sat unobserved on a discarded task. Now the first `DisposeAsync` / `AbandonAsync` does the work, both completions use `TryComplete`, and the send lock and shutdown token source are no longer disposed, so a send that reaches a closed session fails as a cancellation.
- **Quieter failures:** a command cancelled because its session closed while it waited returns `ErrorCode = Cancelled` (a failed transport send keeps `Disconnected`) and logs a Warning instead of an Error with a stack trace. Its message is unchanged.

## Compatibility

- WebSocket messages are unchanged.
- The UI "Disconnect" still disposes the session (with END_SESSION) and removes its state once.
- After a takeover, commands go to the new connection right away; the old one gets nothing more.

## Test evidence

xUnit tests (new test project) with the real session manager, MediatR, handlers, state, command and WebSocket services, and with fake and real `ITv2Session`s on a fake transport:

- **Overlapping reconnect:** the new session is registered with the same state object; the old one is abandoned and its loop ends. No `full_state` without the session is sent. The connect pull runs on the new connection. A command goes to the new connection. The old teardown removes nothing. A later normal disconnect removes the state once.
- **Takeover in the middle of the connect pull:** the state ends complete and initialised, and no Error is logged.
- **Ordering:** with a slow extra lifecycle handler, events run in the order connected, disconnected, connected, each one completing before the next starts.
- **UI disconnect:** it removes the state once. A reconnect during the slow dispose keeps the new state.
- **Clean close of a real session:** `AbandonAsync` sends no END_SESSION. A second dispose sends no second END_SESSION. The pump never faults. A send after close fails as a cancellation.
- **Soak:** 40 rapid connect / takeover / disconnect cycles with fake sessions, and 40 with real sessions. Afterwards: no session, no state, no queued lifecycle work, every session closed, every pump completed, no Error logs and no unobserved task exceptions.

## Untested

- A real panel reconnecting while its old TCP connection is still open (seen once in a real log; the exact timing cannot be provoked on purpose).
- Whether a real communicator reacts to NeoHub closing the stale TCP connection without END_SESSION. Nothing should happen, because the panel already uses the new connection.
````

### Checklist for the owner before submitting

- [ ] The owner has given an explicit OK to open this PR.
- [ ] Decide whether the test project goes in (its own small PR first, or with this one), and trim the tests as
      described under "Dependency" if sections D and E are not upstream.
- [ ] Apply the hand merges listed under "Dependency" on a dedicated branch from the current upstream `master`, and
      rebuild.
- [ ] Decide whether the `Co-Authored-By` / `Claude-Session` trailers stay in the commit messages sent upstream.
- [ ] Check the PR text for personal data (no names, addresses, panel IDs, IP addresses, session IDs or codes).

---

## G. Texts for panel response and NACK codes, and `code_kind` in `command_result`

- **Proposed title:** `command_result: say which numbering "code" uses, and give each code a short text`
- **Base branch:** `master`, after section D (it extends D's `command_result`, `PanelResponseCode` and NACK reporting).
- **Commits to cherry-pick, in this order:**
  1. `Add English texts for panel response and NACK codes`
  2. `Report code_kind and the new rejection texts in command_result`
  The tests need the test project commit and use section F's test helpers; without F, drop those tests or port the
  helpers.
- **TLink is touched:** new public static class `PanelRejectionText`. `SessionResponse` gains `int? PanelNackCode`.
  `SessionMediator` reports a response code that the enum does not define as a panel response code, where it used to
  throw while looking up the description; the error text stays the same.

### PR body

````markdown
## Summary

- `command_result` gains `"code_kind": "response" | "nack" | null` next to `"code"`. `"response"` means a `Command_Response` code (the panel rejected the command), `"nack"` the NACK code of a `Command_Error` (the panel interface refused it). The two numberings overlap with different meanings: response 1 is `CannotExitConfiguration`, NACK 1 is `InvalidCommandLength`. `code_kind` is null whenever `code` is null (success, session not found, invalid request, no answer in time).
- A NACK now carries its NACK code in `code` (it was null) and a text in `message`.
- `message` is a short English text from two maps, one entry per member of `CommandResponseCode` and of `ITv2NackCode`, for example "Invalid access code" (17), "Access code required" (18), "Panel busy" (19), "Invalid partition" (20), "Function not available" (23), "Panel command timed out" (response 25) and "Keypad locked out" (NACK 9). Values outside the enums read "Panel rejected the command (code N)" or "Panel refused the command (NACK N)".
- Response code 1 reads "Partition not ready to arm" only for arm commands (any arming mode); for disarm, bypass and others it reads "Panel rejected the command (code 1)". NACK 1 is never "not ready".
- The web UI snackbars for arm, disarm and bypass show these texts and now also report a NACK as a failure (before, a NACK showed nothing, or "bypassed").

## Compatibility

- Commands without `request_id` are answered exactly as before. The `error` frame still carries the TLink description, and a NACK still sends nothing.
- A client that treats `code == 1` on an arm as "not ready" without looking at `code_kind` would also read a NACK 1 that way, because NACK codes are new in `code`. A NACK 1 (`InvalidCommandLength`) on an arm is not expected from a working panel. Clients should check `code_kind == "response"`.
- Known mixed-version effect (fork): the Home Assistant integration up to 1.3.0 is such a client, so with this change and an older integration a NACK 1 on an arm is shown as "Partition not ready to arm". Only the text is wrong: the command still fails. Integration 1.4.0 checks `code_kind`; update the integration together with NeoHub.
- `PanelCommandResult.Success` keeps its meaning; new members are `PanelNackCode` and `Accepted`.

## Test evidence

Unit tests: every enum member has a text; the listed texts; unknown values; code 1 for arm versus other commands. Through the real WebSocket handler, with the real services and a simulated panel, exact `command_result` frames for success, code 1 on all five arm commands (and the not-ready re-read event raised), code 1 on disarm and bypass, codes 17 and 99, NACKs 1, 9 and 77 (no not-ready event), session not found and no answer in time. Replies without `request_id` for codes 1, 17 and 99 and for a NACK are byte-identical to those of the fork's previous release, which has section D's reply paths (checked against that build); 74 legacy scenarios of the fork's harness are byte-identical too.
````

### Checklist for the owner before submitting

- [ ] The owner has given an explicit OK to open this PR.
- [ ] Section D is merged upstream, or submitted first.
- [ ] Check the PR text for personal data.

---

## H. Experimental FAP command (Fire / Auxiliary / Panic), off unless enabled

- **Proposed title:** `Add an experimental, opt-in activate_fap command (ModuleControl_Activate_FAP)`
- **Base branch:** `master`, after sections D and G (it uses D's `command_result` and bounded wait, and G's texts and
  `code_kind`).
- **Commits to cherry-pick, in this order:**
  1. `Add the ModuleControl_Activate_FAP message behind a fail-closed gate`
  2. `Add the AllowFapCommands application setting, off by default`
  3. `Add the experimental activate_fap WebSocket command`
  4. `Test FAP replies that are only an ack, each gate alone, and a real close`
  5. `Reload the settings right after saving them`
  6. `Give the Settings page its own copy of the settings`
  7. `Read the FAP setting only from the saved settings file`
  8. `Check the FAP setting again right before the command is written`
  The tests need the test project commit and section F's helpers. Commit 4's real-transport test belongs to section F.
  Commits 6 to 8 came from a review: 6 fixes the upstream Settings page, which edited the live options object before
  Save (harmless upstream, where no setting was safety-relevant); squash 7 and 8 into 2 and 1 if preferred.
- **TLink is touched (commit 8):** `SessionCommand` gains `Func<bool>? MayStillSend`, `IITv2Session` (internal) gains
  `SendGuardedAsync` with a default implementation, and `SessionMediator` the constant `WithdrawnMessage`.
- **Inferred layout, not verified.** The body `[command sequence][CompactInt partition][type]` with fire 0, auxiliary 1,
  panic 2 and no access code comes from LawPaul/HA_DSC_Neo_ITv2 (GPL-3.0, like NeoHub), `dsc_itv2/messages.py`, class
  `ModuleControlActivateFAP` @776b170. Its docstring says "Layout per dsc-itv2-protocol observations" and "per panel
  manual", citing neither; that repository's README test (HS2032 + TL280) covers the integration as a whole, not FAP.
  Its service sends the message and does not wait for an answer: `CommandResponse` is logged at debug and `Command_Error`
  is dropped. Section C has the full source review. The code here is written independently and only cites that class.
- **Untested on a real panel.** The owner tests it later, with the monitoring station on test. Until then, say in the
  PR that it is experimental and off by default.

- **Research notes (not code):**
  - The 0x0908 layout rests on a single, unsourced encoder: LawPaul's `ModuleControlActivateFAP`, never revised since it was
    added. The "dsc-itv2-protocol" source its docstring names (rmilecki/dsc-itv2-protocol) has no FAP content.
  - In the same 0x09xx command family some enum-like fields are CompactInts. If the owner's Fire test times out without a
    0x0841 type 03, the unverified alternative body is `[seq] 01 01 01 00` (the type as a CompactInt). This is documented
    only; it is not implemented.
  - A remote panic follows the panel's audible option for the P keys, and an auxiliary alarm has no siren, so no siren
    after `auxiliary` or `panic` is not a failure signal. Only `fire` is expected to sound like the keypad's F keys.
  - LawPaul's reply handling is fire-and-forget: `command_sequence` is always 0, `Command_Error` is absorbed,
    `Command_Response` is logged at debug, and the service's partition defaults to 1.

### PR body

````markdown
## Summary

An opt-in, experimental WebSocket command that asks the panel to raise a Fire, Auxiliary or Panic alarm on a partition, as the keypad's F / A / P keys do (`ModuleControl_Activate_FAP`, 0x0908):

```json
{"type": "activate_fap", "session_id": "<id>", "partition": 1, "fap_type": "fire", "request_id": "<id>"}
```

**It raises a real alarm, which the panel reports to the monitoring station.** So:

- **Off by default:** a new application setting, `AllowFapCommands` ("Allow FAP commands", Settings page, "Panel control", with a warning). A settings file without it loads as off. Only the value saved in `userSettings.json` counts: moving the switch without saving does nothing, and an environment variable or command-line argument cannot turn it on (one that tries is logged as ignored). The Settings page now edits its own copy of the settings, so an unsaved change no longer shows on a later visit or gets saved with another setting; below the switch it shows whether FAP commands are in effect, and every page shows a red banner while they are.
- **Fail-closed gate in TLink:** `SessionMediator`, which every caller goes through (web UI, WebSocket API, Dev Console, background reads), refuses an `ActivateFap` unless a registered `IFapCommandPolicy` allows it. It also catches one wrapped in a request or a multiple-message packet. With no policy registered it never sends one. The Dev Console catalog does not list 0x0908.
- **Strict request:** every field is required, and before any panel traffic the request is checked in this order: `request_id` (without one, the reply is the `error` "activate_fap requires request_id"), the setting ("FAP commands are disabled in the NeoHub settings"), `session_id` (a connected session), `partition` (a JSON integer of 1 or more that is a known partition of the session), and `fap_type` (exactly `fire`, `auxiliary` or `panic`; other casing, numbers or misspellings are refused). The fields are read as raw JSON, so a wrong type gets a failed `command_result`, not a JSON error, and no enum or partition default is ever used. The FAP kind is `fap_type` because `type` is the message discriminator.
- **Sent once:** through `PanelCommandService`, with the same 8 s bound and `command_result` as arm. It is never retried, and the panel's answer is reported with G's texts and `code_kind`. Without a usable answer (no answer in time, or the session closed while waiting) the reply is "No answer from the panel: the alarm may still have been triggered". Every request and its result are logged at Warning with the client id.
- **Checked again at the write:** the setting is checked once more right before the packet is written (with the session's send lock held), so a command that waited for the session, for example right after a takeover, is not sent once the setting is off. A command that could not be written before `PanelCommandService` stopped waiting is withdrawn and can never be written later; its reply is "The FAP command was not sent: the panel session was not ready, or ended, before it could be sent".
- **Capability:** `full_state.capabilities` ends with `"fap"` only while the setting is on, and NeoHub pushes a fresh `full_state` to every client when the setting changes.
- No FAP button anywhere in the web UI.

## Test evidence

Unit and transport-level tests with a real `ITv2Session` on a fake transport:
- **Encoder:** partition 1 fire is `09 08 [seq] 01 01 00`; auxiliary and panic end in `01` and `02`.
- **Setting off:** no 0x0908 frame leaves through `activate_fap`, `PanelCommandService` or a generic `SessionCommand` (the Dev Console path), and none with no policy registered.
- **Invalid requests:** 25 invalid requests and 4 without a usable `request_id` leave no frame.
- **Valid request:** exactly one frame leaves, with the expected bytes.
- **No second frame:** neither no answer, nor a takeover while waiting, nor a rejection or a NACK leads to a second frame. Code 1 gets the generic text and does not trigger the arm not-ready handling.
- **Settings:** the setting is read from the saved settings, and an unsaved edit has no effect. Saving applies at once, also without a file watcher (commit 5). The capability follows the setting, and a change pushes `full_state`.
- **Panel replies:** a transport ack and then silence gives the "may still have been triggered" reply with one frame; an ack and then a `CommandResponse` in a later packet is a success. Each gate holds on its own: with the TLink policy allowing FAP, a command service or WebSocket handler built without FAP settings still sends nothing.
- **Real NeoHub process (no panel):** after the settings file was rewritten, `full_state` with `fap` was pushed within 0.3 s, and the Settings page shows the warning.
- **Review fixes:** through the real `Program` wiring, an unsaved switch does not show on the next load and is not saved by a later Save of the section, and an environment variable or command-line argument does not turn FAP on. On a real session that is not ready yet, a command whose setting is turned off while it waits sends no frame (positive control: one frame when it stays on), and a command that waited longer than 8 s says "not sent" and sends no frame when the session becomes ready later.

## Untested

Everything on a real panel: whether 0x0908 with this layout is accepted, which answer comes back (`Command_Response`, `Command_Error`, or only a `Simple_Ack`), whether `fire` gives the same 0x0841 type 03 and siren as the keypad, and whether `auxiliary` and `panic` are enabled in the installer's programming.
````

### Checklist for the owner before submitting

- [ ] The owner has given an explicit OK to open this PR, after the test with the monitoring station.
- [ ] Sections D and G are merged upstream, or submitted first.
- [ ] Add the real-panel result (answer codes, what the station received) to "Test evidence" and remove it from "Untested".
- [ ] Check the PR text for personal data.

---

## I. Trouble types, keypad alarms, siren and alarm memory for WebSocket clients

- **Proposed title:** `Decode trouble details, keypad alarms, bell and alarm memory notifications for WebSocket clients`
- **Base branch:** `master`, after section E (it extends E's trouble flag, connect pull and re-reads). The tests need
  the test project commit and section F's test helpers.
- **Commits to cherry-pick, in this order:**
  1. `Parse trouble detail, keypad alarm, bell and alarm memory notifications`
  2. `Pass trouble detail notifications on from the connect burst`
  3. `Keep the active trouble details per session and send trouble_types`
  4. `Send keypad alarms to WebSocket clients as keypad_alarm`
  5. `Accept several trouble detail records, state 02 and only 1 to 4 byte CompactInts`
  6. `Track the partition siren and alarm memory and send them to clients`
  7. `Clear the troubles of every partition when one that showed them reads none`
  8. the README part of `Document trouble types, keypad alarms, siren and alarm memory`
  9. `Guard the partition and zone dictionaries of a session with a lock`
  10. `Send the trouble, siren and memory values of one moment to clients`
  11. `Keep an extra trouble read requested before the refresh has started`
  12. `Clear every partition when a status read ends troubles the panel named`
  Commits 5 and 7 correct commits 1 and 3, and commits 9 to 12 came from a review; squash them for upstream if
  preferred. Commit 9's `PanelStateService` part fixes a race that upstream has too (full_state enumerates the
  partition and zone dictionaries while the connect pull adds to them), and can go upstream on its own.
- **TLink is touched:** new public message classes `TroubleDetailNotification` (0x0823, with `TroubleDetail` and
  `TroubleDetailState`), `NonZoneAlarmStatusNotification` (0x0841, `NonZoneAlarmStatus`),
  `PartitionAudibleBellNotification` (0x023B, `AudibleBell`) and `PartitionAlarmMemoryNotification` (0x023C,
  `PartitionAlarmMemory`). Each keeps the payload as received and parses it with a strict `TryParse`.
  `CompactIntegerSerializer` gains internal strict readers. `ITv2Session` passes 0x0823 on from the initial connect
  burst (marked `ReceivedInConnectBurst`) and still discards everything else in it. These four command words are no
  longer logged as undecoded notifications (section E).
- **Inferred layouts, not documented anywhere.** Every meaning below is inferred from payloads captured from one
  PowerSeries Neo panel with a TL280-family communicator (bytes only, kept in the tests), plus other open-source ITv2
  code:
  - 0x0823: one or more records `[CompactInt A][CompactInt B][CompactInt C][state]`. Shikaban/bentel-absoluta-local
    (`protocol/dsc/commands/TroubleDetailNotification.java` @2eac1a5: an array of {variable bytes device/module type,
    variable bytes trouble type, variable bytes device/module number, u8 status}) and valerix85/bentelalarm_for_ha
    (`custom_components/bentel_absoluta/itv2/client.py` `_handle_troubles` @25911da: records in a loop, status
    0 restore, 1 trouble, 2 memory) read it as repeated records; a third parser (npm `dsc-itv2-client`) was reported to
    do the same by the research step and was not re-checked here. Every capture was a single seven-byte record with one-byte
    CompactInts. The labels exist only for the three proven tuples: `(00, 09, 00)` AC failure, `(12, 81, 01)` cabinet
    tamper, `(00, 87, 00)` backup battery disconnected.
  - 0x0841: `[CompactInt partition][alarm type][state]`; type 03 came with the siren, the alarm memory and the keypad
    display of a Fire alarm; other types, such as 09, are not identified. valerix85/bentelalarm_for_ha
    reads the same command word as `[partition][type]` "blocking conditions" on Bentel Absoluta panels, so on other
    panels it also carries conditions that are not key presses.
  - 0x023B: LawPaul/HA_DSC_Neo_ITv2 documents `[CompactInt partition][flags]` without meanings; only the byte after
    the partition is used (nonzero = siren on). The rest (seen as `02 02 00 F0` and `00 02 00 00`) is not interpreted.
  - 0x023C: `[CompactInt partition][value]`, nonzero = alarm in memory, as LawPaul/HA_DSC_Neo_ITv2 reads it. Only a set
    was captured.
- **Written independently:** the sources above were read for their byte layouts only and are cited, not copied.
- **Deviations from the owner's request, intended (keep them in the PR description):**
  - 0x0823 is accepted as one or more whole records, applied in order and announced once; a payload that does not
    parse as whole records is malformed as a whole (logged with its hex, nothing applied).
  - The strict CompactInt readers accept 1 to 4 bytes and a value that fits an int; a zero length (as in the Bentel
    fixture `00 FF 01` for 0x0841, so not partition 0) or a longer one is malformed.
  - State 02 of 0x0823 ("in memory") is treated like 00 (restored) and logged as "in memory (treated as restored)";
    any other state is malformed.
  - The proven labels match the values of A, B and C; `unknown_<A>_<B>_<C>` uses the value bytes as received.
  - "Session ready" for trouble details means: the connect pull has read the partition status. A set still not empty
    at that moment turns the flags on.
  - The extra read about 3 s after a restore is also requested when the restore finds the set already empty, and it
    is kept (not dropped) while a command waits for the panel, as section E's re-read after a code-1 rejection is; it
    is skipped during configuration or programming.
  - A "no troubles" read clears the troubles of every partition only when the partition read was showing troubles,
    troubles were turned on by a trouble detail, or it empties a set that was not empty (commit 12; before, during the
    connect pull a partition could keep its flag with no trouble types for one interval). A partition that already
    showed none, with nothing in the set, does not clear the others, so partitions that disagree on TroublesPresent do
    not flap once per round. This is the decided rule for one partition, and a model test shows it on random
    sequences; with two partitions it differs from the literal rule in two bounded cases, also with partitions that
    agree but were read at different moments: a partition that still reports troubles keeps its flag (and "unknown")
    until its own next read, which is in the same round, or one interval later after a re-read of another partition
    only; with the refresh off (interval 0), until a trouble detail leaves the set empty or the panel reconnects.
  - A trouble detail from the connect burst updates the set but never keeps a status read from counting (commit 12):
    it predates the connection, and the connect pull decides.
  - An extra read requested after the connect pull has read the status but before the trouble refresh has started
    (the zone status step of a fresh connect) is kept and runs when the refresh starts (commit 11). During a takeover
    pull the refresh exists and its reads are skipped while the pull holds the configuration lock, as the skip rules
    say, so there the flag can stay on with no trouble types until the next periodic read.
  - The four values of a partition (troubles, trouble types, siren, alarm memory) are replaced together, and frames
    read them once, so a frame never mixes two moments (commit 10); `trouble_types` is `[]` whenever `troubles` is
    false.
  - The keypad alarm's kind is `alarm_type`, because `type` is the message discriminator, and the message carries
    `time` (NeoHub's clock, UTC). The last one is kept with the session state: it survives a takeover by a newer
    connection, not a panel disconnect or a NeoHub restart. 0x0841 in the connect burst is discarded like the rest of
    the burst.
  - Siren: any arm or disarm notification of the partition turns it off. A status read never undoes a bell, alarm
    memory or arm/disarm notification that arrived after the read was requested (both directions); the connect pull
    keeps a bell "on" that arrived after its own read was requested. The disagreement of a read without the siren bit
    with a bell "on" is logged once per "on".
  - 0x023B and 0x023C of a partition NeoHub does not know are logged and ignored; no partition is created.
  - Residual risk (decided rule, not changed): on a fresh connect the partitions exist only after the pull's label
    step, so a bell "on" before that is ignored, and the pull clears a bell "on" that arrived before its own status
    read was requested. A siren that starts in those seconds reads off until the next bell message, arm or disarm,
    unless the status bit shows it (never seen set on the real panel so far).

### PR body

````markdown
## Summary

NeoHub decodes four panel notifications that it used to ignore and gives WebSocket clients what they say:

- **Trouble types.** `ModuleStatus_Trouble_Detail_Notification` (0x0823) keeps a panel-wide set of active troubles per session. Every partition in `full_state` and `partition_update` gains `"trouble_types"`: the labels of that set (`ac_failure`, `tamper`, `battery_disconnected`, or `unknown_<A>_<B>_<C>` for any other trouble) in ordinal order, then `"unknown"` when a status read reports troubles that no trouble detail explains. The list is the same on every partition whose `troubles` is true and `[]` otherwise. A new trouble turns `troubles` on at once; a restore never turns it off by itself, but asks for one extra status read about 3 s later when no trouble is left.
- **Keypad alarms.** `ModuleStatus_Miscellaneous_NonZone_Alarm_Status` (0x0841) with state 01 is broadcast as `{"type":"keypad_alarm","session_id":"..","partition":1,"alarm_type":"fire","code":3,"time":"<UTC>"}`; `alarm_type` is `fire` for 03 and `unknown` otherwise; also for a partition the client does not know. `full_state` lists the last one per session as `"last_keypad_alarm"` (or `null`). The partition status does not change.
- **Siren and alarm memory.** `Notification_Partition_Audible_Bell` (0x023B) and `Notification_Partition_Alarm_Memory` (0x023C), together with the `AudibleBellSiren` and `AlarmsInMemory` bits of the status reads, give every partition `"siren"` and `"alarm_memory"`. An arm or disarm turns the siren off.
- New capabilities, in this order after section E's: `trouble_types`, `keypad_alarms`, `partition_siren_memory`. A change of any new field alone sends a `partition_update`; no change sends nothing.
- Every decoded message is logged at Information (for example "Trouble ac_failure active", "Keypad alarm fire (code 3) on partition 1 active", "Audible bell of partition 1 on"), with the bytes at Debug; one that does not fit its layout is logged at Information with its hex and ignored.

## Message layouts (inferred)

The layouts are inferred from captures of one PowerSeries Neo panel and from other open-source ITv2 code; none is documented. See the code comments of each message class for the details and sources.

## Behaviour of the trouble flag

- The connect pull and the re-reads (periodic, after a code-1 rejection, and the new extra read) record when each status request was sent. A read that reports no troubles is not used for troubles if a state 01 trouble detail arrived after its request was sent.
- A read that reports no troubles from a partition that showed troubles, or one that ends troubles named by trouble details, clears the set, `unknown` and the flag of every partition (the troubles are panel-wide). One from a partition that already showed none, with no trouble detail active, clears nothing else; a partition that still reports troubles then keeps its flag until its own next read.
- With the periodic re-read off (interval 0), the flags follow the set after each trouble detail.
- Trouble details in the initial connect burst only update the set; the connect pull decides the flag.

## Compatibility

- Additive only: existing fields, status values and `ready` are unchanged, and replies to commands without `request_id` are byte-identical. Section E's trouble flag only turns on sooner (with a trouble detail).
- Clients that do not know `keypad_alarm` ignore it; the Home Assistant integration up to 1.3.0 logs a Warning "Unknown message type" with the frame and goes on.
- A client that sends the server-only type `keypad_alarm` now gets the `error` "Unknown message type: KeypadAlarmMessage" instead of "Invalid JSON: ... unrecognized type discriminator", as for the other server-only types; no real client sends it.

## Test evidence

xUnit tests with the captured payload bytes:
- parsers: every captured payload, unknown tuples, two records, a two-record payload with a 3-byte tail, trailing bytes, bad state bytes, truncation, zero-length and five-byte CompactInts, values that do not fit an int, sub-messages of a `MultipleMessagePacket`;
- the captured trouble sequence replayed with interleaved reads, including a "no troubles" read requested before a later state 01, checking `troubles`, `trouble_types` and the frames at each step, with no transient `unknown`; the `unknown` rule; one partition and partitions that agree or disagree; interval 0; trouble details before the connect pull has read the status and in the connect burst of a real `ITv2Session`;
- keypad alarms (fire, unknown, partition 0, malformed, in a `MultipleMessagePacket`, kept across a takeover);
- siren on and off, the bit that may set but not clear, the arm/disarm clear in the same frame, alarm memory set and clear with the in-flight rule, unknown partitions, and exactly one frame per change;
- the fork's reflection harness with the real refresh service and a simulated panel: the same replay with real extra reads, and the in-process soak with a real `ITv2Session` that also receives the captured bytes;
- review fixes: arm, disarm and trouble details while partitions are being added (no failure, every arm or disarm announced), full_state while partitions and zones are added, frames that never mix two moments while troubles change on two threads, the extra read requested before the refresh has started, and a model of the trouble rules on 300 random sequences per case.

## Untested

On a real panel: two-byte CompactInts, several records in one 0x0823, state 02, a 0x023C clear, the meaning of the 0x023B bytes after the on/off byte, what 0x0841 type 09 is, and whether the troubles are really the same on every partition.
````

### Checklist for the owner before submitting

- [ ] The owner has given an explicit OK to open this PR.
- [ ] Section E is merged upstream, or submitted first; section F's test helpers are available, or the tests are ported.
- [ ] Decide whether to squash commits 5 and 7 into 1 and 3.
- [ ] Check the PR text and tests for personal data (bytes only, no dates or times of the captures).

---

## J. The entry delay as `pending`, delay details, and `arming` until the panel names the mode

- **Proposed title:** `Report the entry delay as "pending" and send the exit and entry delay to WebSocket clients`
- **Answers:** upstream issue #50 (the partition never shows `pending` during the entry delay).
- **Base branch:** `master`, after section I. The tests need the test project commit and the helpers of sections F
  and I.
- **Commits to cherry-pick, in this order:**
  1. `Decode the entry delay notification (0x0231)`
  2. `Report the entry delay as pending and keep arming until the panel names the mode`
  3. `Tests: use DoesNotContain for the check that nothing was logged at Warning` (squash into 2)
  4. `README: exit and entry delays for WebSocket clients`
  5. `Report Triggered while the siren of an armed partition sounds` (can be left out, with commits 6 and 7:
     nothing before it depends on it; without it the alarm after an entry delay shows as `siren` and
     `alarm_memory` only, and the status goes back to the armed one)
  6. `Say that the siren of a re-read can change the status` (a comment; squash into 5)
  7. `README: the triggered status for WebSocket clients`
- **TLink is touched:** new public message class `NotificationEntryDelay` (0x0231, with `EntryDelay`). It keeps the
  payload as received and parses it with a strict `TryParse`, like section I's messages. The command word is no
  longer logged as an undecoded notification (section E).
- **Inferred layout, not documented anywhere.** `[CompactInt partition][flags][CompactInt seconds]`, from three
  messages of one PowerSeries Neo panel with a 45 s entry delay: `01-01-01-01-2D` when a delay door was opened while
  armed, `01-01-03-01-0A` 35 s later, `01-01-00-01-00` when the delay expired and the alarm started. The panel sent
  no 0x0231 when it was disarmed during the delay.
- **How the flags are read, and why not with `ExitDelayFlags`.** The exit delay of the same panel sent 0x81, 0x85
  and 0x00 for the same three moments (audible + active, then + urgency, then nothing). Read with that enum, the
  entry delay's 01 would be "audible" and its 03 "audible + restarted", never "active" and never "urgency", which
  fits nothing that was seen. So the entry delay has its own reading: flags 00 with 0 seconds is the end, anything else a
  running delay; bit 02 is "last seconds" (it was set only in the 10 s message; the exit delay uses 04 for it);
  bit 01 gets no name, because the captures cannot tell "active" from "audible". `delay_audible` is therefore `null`
  for an entry delay.
- **What changes in the status handling** (`PartitionArmingService`, new; the arm/disarm, exit delay, ready status
  and connect pull handlers now call it):
  - The status is stored. Before, `Arming` was derived from the clock while an exit delay's end time lay in the
    future, and the stored status under it was whatever the last arm notification had set.
  - `Arming` lasts from the first exit delay notification until the notification that names the arm mode after the
    delay. An arm notification without a mode (`UserArm`) and the end of the exit delay set no armed status. On the
    panel this was captured from, an Away arming that nobody left through ended as Stay: master reports
    `ArmedAway` and, 2 ms later, `ArmedHome`; here it goes from `Arming` to `ArmedHome`.
  - The panel sends its first arm notification a few milliseconds before the first exit delay notification, and in
    one of the two captured sequences that first notification already named the mode. An arm notification with a
    mode that arrives while the partition is not armed is therefore held for 250 ms (`ArmSettleTime`); the exit
    delay that follows turns it into `Arming` with no armed status in between. **An arming with no exit delay shows
    its armed status 250 ms later than on master.** A mode that arrives while the partition is already armed, or
    during the entry delay, is applied at once.
  - Bounded waits, each logged at Warning when it runs out: 2 s for the arm mode after the exit delay ended or after
    a `UserArm` with no exit delay (then the last mode named since the partition was disarmed, else `ArmedAway`);
    the seconds a delay last reported plus 10 s for its end (the exit delay then like the 2 s case, the entry delay
    back to the armed status of before); 265 s for an entry delay known only from a status read.
  - `Pending` starts with a 0x0231 of a running delay and remembers the armed status. It ends with a disarm, with
    the siren (`Triggered`, next point), with the 0x0231 that says the delay ended while no siren sounds (back to
    the remembered status), or with any other status the panel reports.
  - `Triggered` (commit 5) follows section I's siren. When the siren of a partition that is armed or in its entry
    delay turns on, the status is `Triggered` and the armed status is remembered; `PartitionConditionsService`
    tells `PartitionArmingService` before it announces the partition, so one `partition_update` carries the siren
    and the status. The captured expiry packet is bell on, 0x0840, 0x0231 with flags 00, 0x0840, alarm memory: the
    bell gives `Triggered`, and the 0x0231 that follows does not undo it. It ends with a disarm or a ready status
    (`Disarmed`), an arm notification that names a mode, or an exit delay. When the siren stops, the remembered
    status is reported again 2 s later (`AlarmEndHold`), unless one of those arrived meanwhile: the panel sent the
    bell "off" 0.3 s before the disarm that stopped it, and without the hold an armed status would show between
    `Triggered` and `Disarmed`. An entry delay that starts during those 2 s gives `Pending` at once; a 0x0231 of
    a running delay while the siren sounds changes nothing (the alarm outranks the delay, as in the status read).
    A siren on a partition that is disarmed, `Arming` or `Unknown` does not change the status.
  - The re-reads of section E are no longer status-neutral. Section E's notes say they write only the trouble flag
    and leave `Status` alone; since section I they can also turn the siren on from the siren bit, and with commit 5
    a siren they turn on gives `Triggered` on a partition that is armed or in its entry delay, and one they turn off
    ends it after the hold. They still read nothing else of the status.
  - Limits of that rule. It trusts the siren flag: a bell "off" that is missed leaves `Triggered` until an arm or
    disarm or the next connect pull, like the flag itself; an alarm that does not sound the bell gives no
    `Triggered`; and a bell that the panel sounds on an armed partition for anything else (none was seen in the
    captured armings and disarmings) would give one. 0x0840 is still not decoded and not used.
  - Connect pull: a status read with the entry delay bit gives `Pending` and keeps the armed bits as the status to
    return to (master's `else if` chain lost them). A read with the exit delay bit alone still gives the armed
    status of its bits, as on master, unless NeoHub is following that exit delay from notifications. The alarm bit
    gives `Triggered`, as on master, and so does (commit 5) a set siren bit on a partition whose bits show it armed
    or in its entry delay; for that the pull now applies the conditions of the read before the status. The armed
    bits are remembered, so an alarm known from the pull ends like any other when its siren stops. What the alarm
    bit does after the bell stopped while the partition stays armed was not captured: if the panel keeps it set, a
    reconnect at that time gives `Triggered` again until an arm or disarm, as on master.
  - Timers use an injected `TimeProvider`, so the tests move the clock themselves.
- **Not done here:** the zone alarm notification (0x0840), which the captures show twice around the expiry of the
  entry delay, is not decoded, so `Triggered` does not tell which zone, and an alarm with no bell is not seen.

### PR body

````markdown
## Summary

Answers #50.

- **`pending`.** NeoHub decodes `Notification_Entry_Delay` (0x0231) and reports the partition as `pending` while the entry delay runs. It goes back to the armed status when the panel says the delay ended, to `disarmed` on a disarm, and to whatever other status the panel reports.
- **Delay details.** Every partition in `full_state` and `partition_update` gains `"delay_type"` (`"exit"`, `"entry"` or `null`), `"delay_seconds"` (what the panel last reported, not a countdown), `"delay_urgent"` (last seconds) and `"delay_audible"` (exit delay only; `null` otherwise). A change of any of them alone sends a `partition_update`. New capability: `partition_delay`.
- **`arming` until the panel names the mode.** The status is `arming` from the first exit delay message until the arm message that names the mode after the delay. Two short wrong statuses are gone: an armed status for some milliseconds before `arming`, and `armed_away` for 2 ms before `armed_home` when the panel turns an Away arming into Stay.
- **`triggered` while the siren sounds.** When the siren of a partition that is armed or in its entry delay turns on (the bell notification or the siren bit of a status read), the status is `triggered`, in the same `partition_update` as `siren`. An entry delay that runs out goes `pending` → `triggered`. A disarm gives `disarmed`; when the siren stops with no disarm, the armed status of before comes back 2 s later.

## Behaviour changes to know about

- An arming with no exit delay shows its armed status 250 ms later: the first arm message is held that long to see whether an exit delay follows.
- `arming` is now a stored status and no longer follows NeoHub's clock. If the panel never reports the end of a delay or the arm mode, NeoHub ends the wait itself (2 s for the mode, the delay's seconds plus 10 s for its end) and logs a Warning.
- Clients that already handle `pending` see it now; before, it could only come from a status read at connect.
- Clients see `triggered` for a live alarm now; before, it could only come from the alarm bit of a status read at connect. A partition that is disarmed keeps its status when the siren sounds (a fire key, for example).
- The connect pull applies the siren and alarm memory of a status read before the status, not after it.

## Message layout (inferred)

`[CompactInt partition][flags][CompactInt seconds]`, from three messages of one PowerSeries Neo panel (start, last 10 seconds, end). Flags 00 with 0 seconds is taken as the end, anything else as a running delay, bit 02 as "last seconds"; bit 01 is not given a meaning. The flags differ from the exit delay's. A payload that does not fit is logged at Information with its bytes and ignored.

## Compatibility

- Additive on the wire: four new fields per partition and one capability. Existing fields keep their meaning; `status` uses values clients already know.
- The Home Assistant integration maps `pending` and `arming` already.

## Test evidence

xUnit tests on a clock the tests move:
- the two captured sequences replayed message by message (Away from a keypad with a disarm during the entry delay; an arming with a code that the panel turns into Stay, with the entry delay left to expire), checking status and the four delay fields in every frame;
- the 250 ms hold with and without an exit delay; a mode named while armed and during the entry delay; `UserArm` alone; an exit delay with no mode after it; delays whose end never comes; a disarm while each wait runs;
- malformed 0x0231 payloads (empty, cut off, with a trailing byte), unknown partitions;
- status reads with the armed, exit delay and entry delay bits, during and outside a delay; a reconnect with no delay active (full_state shows the armed status and no delay); timers dropped with the session;
- `triggered`: the siren on a partition armed in each mode, in its entry delay, disarmed and arming; the end by a disarm, by an arm mode, by an exit delay and by the siren stopping (with the 2 s hold, a siren that sounds again within it, and an entry delay that starts within it); the arm or disarm applied before and after the siren is cleared; status reads with the alarm bit, the siren bit or both, on a fresh session and while an alarm is known; a connection whose pull reads the siren bit on an armed partition.

## Untested

On a real panel: an entry delay while armed Stay with no entry delay or Night, a second delay door, a reconnect during a delay, more than one partition, and any flags other than 01, 03 and 00. For `triggered`: only the expiry of an entry delay while armed Stay was captured (bell on, then bell off 0.3 s before the disarm), and it was replayed, not run again on the panel. Not seen at all: an alarm from an instant zone, the siren stopping at the bell time-out, a status read during or after an alarm, and whether the panel sounds the bell for anything that is not an alarm (a squawk on arming, a bell test).
````

### Checklist for the owner before submitting

- [ ] The owner has given an explicit OK to open this PR, and to mention it in issue #50.
- [ ] Section I is merged upstream, or submitted first.
- [ ] Decide whether the 250 ms hold is acceptable upstream, or should be a setting.
- [ ] Decide whether `triggered` from the siren (commits 5 to 7) goes into this PR, into one of its own, or stays in the fork.
- [ ] Check the PR text and tests for personal data (bytes only, no dates or times of the captures).

---

## K. Arm and disarm events with the user, for WebSocket clients

- **Proposed title:** `Send arm and disarm events with the user number and name to WebSocket clients`
- **Base branch:** `master`, after section J (shared files and test helpers only; the feature itself needs nothing
  from J).
- **Commits to cherry-pick, in this order:**
  1. `Log arm and disarm notifications of the connect burst at Information`
  2. `Read the user labels after the connect pull`
  3. `Send arm and disarm events to WebSocket clients as arm_disarm`
  4. `README: arm and disarm events for WebSocket clients`
- **TLink is touched:** `ITv2Session` logs a `NotificationArmDisarm` of the initial burst (also inside a
  `MultipleMessagePacket`) at Information instead of Debug. It is still discarded.
- **What it does:**
  - `ArmDisarmEventService` turns each `NotificationArmDisarm` of a ready session into an event; a handler of its
    own (`ArmDisarmEventNotificationHandler`) feeds it and throws nothing, so the status handler is not affected.
    `PanelWebSocketHandler` broadcasts it as `arm_disarm`.
  - `action`: `Disarm` → `disarm`; `AwayArm`, `AwayArmWithNoEntryDelay` → `arm_away`; `StayArm`,
    `StayArmWithNoEntryDelay` → `arm_home`; `NightArm`, `NightArmWithNoEntryDelay` → `arm_night`; `UserArm` →
    `arm`; every other value → `other`. These are the modes the status handling names an armed status for; `mode`
    carries the enum name for the rest.
  - `method`: `AccessCode` → `access_code`, `FunctionKey` → `function_key`, 0 and undefined values → `null`.
  - `user`: the user number, `null` for 0. On the panel this was captured from, an arm or a disarm with a code at a
    keypad carried the number of that code's user (AccessCode; an arm in both of its messages, `UserArm` and then
    the mode), a disarm by ITv2 command with a code carried it too (FunctionKey), and an arm by ITv2 command or
    with a one-touch key at a keypad carried user 0.
  - `user_label`: `SessionState.FindUserLabel`: the name the Users page shows when it has read the users, else the
    label in the new `SessionState.UserLabels`, which is filled by every user label notification. After the connect
    pull is complete (`Connected`, state sent to the clients), the handler sends the user label requests the Users
    page sends first (4 labels per request, no access code). `IsInitialized` is set and `ConfigLock` released only
    after this read, as they were after the pull before: answers to requests are matched by type, so the Users
    page's own label read and the trouble re-reads must not run in between. Each request waits 5 s at most, the
    first one that is not answered with labels ends the read, and so do 30 s in all. An event in those first seconds
    has no name yet.
  - Nothing is sent for the state the panel reports when it connects: the initial burst is discarded by the
    session, and the status read is not a notification.
- **Open points for upstream:**
  - The label read adds one request per 4 users after every connect (about two dozen for a Neo with all its user
    slots), 30 s at most. Meanwhile the session is not yet initialised (Users page, trouble re-reads) and its
    lifecycle queue is busy, so a takeover's pull starts after it. On a panel with many more users 30 s do not read
    all labels; a setting may be wanted.
  - A label answer that comes after its 5 s wait is stored like any label notification. A request of the same type
    that waits at that moment would take it as its own answer: requests are matched by type, as before.
  - The message is broadcast for any partition number the panel names, as `keypad_alarm` is.

### PR body

````markdown
## Summary

- New WebSocket message for every arm or disarm the panel reports while the session is ready:
  `{"type":"arm_disarm","session_id":"..","partition":1,"action":"disarm","mode":"Disarm","method":"access_code","user":7,"user_label":"Test User","time":"<UTC>"}`
- `action` is `disarm`, `arm_away`, `arm_home`, `arm_night`, `arm` (an arm message that names no mode) or `other`; `mode` is the panel's arm mode by name; `method` is `access_code`, `function_key` or `null`; `user` is the user number the panel reported (`null` for user 0); `user_label` is that user's name or `null`.
- New capability: `arm_disarm_events`. `partition_update`, `full_state` and the status handling are unchanged.
- After the connect pull, NeoHub reads the user labels (the request the Users page already sends first; no access code is involved), so the names are known without opening the Users page. Label notifications keep them current. An event in the first seconds after a connect carries no name yet.
- Arm and disarm messages of the panel's initial burst are logged at Information and, as before, discarded: a reconnect is never reported as an arm or a disarm.

## Compatibility

- Additive: one new message type and one capability. Clients that do not know `arm_disarm` ignore it; the Home Assistant integration up to 1.4.0 logs a Warning "Unknown message type" with the frame for each one and goes on.
- The label read runs after the pull is complete, so clients get the state as soon as before. It sends one request per 4 users; each waits 5 s at most, the first one that is not answered ends the read, and the read ends after 30 s in any case. The Users page and the trouble re-reads start after it.
- No access code is part of the message or of the log.

## Test evidence

xUnit tests with made-up user numbers and names: every arm mode and method mapping, also undefined values; exact frames for a keypad arming (two events), a disarm by command, user 0, a user without a name and an unknown partition; `partition_update` and `full_state` unchanged; the name lookup order, trimming and removal; label notifications; a connect to an armed panel and a reconnect to a disarmed one with a simulated panel (no event, labels read, the first live notification reported with its name); the pull complete and the state sent while the first label request still waits; a failed and a never answered label request; on a real `ITv2Session`, a label request that is not answered in time, its late answer stored as a notification and the next label request getting its own answer; the initial burst of a real `ITv2Session`, also inside a `MultipleMessagePacket`; a failing subscriber that does not stop the status handling.

## Untested

This build has not run on a real panel: the notifications it reports were read in the log of the build before it. Not seen on a panel: the label read after the connect pull (the same request works from the Users page), whether a panel sends an arm or disarm notification of its own right after the session is ready on a reconnect (it would be reported as an event), methods other than AccessCode and FunctionKey, and more than one partition.
````

### Checklist for the owner before submitting

- [ ] The owner has given an explicit OK to open this PR.
- [ ] Section J is merged upstream, or submitted first, or the commits are rebased without it.
- [ ] Decide whether the label read at connect needs a limit or a setting upstream.
- [ ] Check the PR text and tests for personal data (made-up user numbers and names only).
