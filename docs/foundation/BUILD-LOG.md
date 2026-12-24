# Foundation — build log

## 2026-11-06 — session 1

### 1. Code and packages
- Cloned `arunshivab/chuvadi-reader` (read only). `main` = **c7b9e44** "chuvadi-pdf 3.31.1 (+ Chuvadi.Fonts 1.0.0) (#10)". The Reader chat's 3.31.1 upgrade **has landed**; Foundation builds on it.
- Cloned `arunshivab/chuvadi-pdf` at tag **v3.31.1** (38c82c2). Packed with the repo's own command (`build/pack.ps1`): `dotnet pack Chuvadi.slnx -c Release -p:Version=3.31.1` → 34 packages. Working tree clean before and after (library code not touched).
  - Note: a first pack without `-p:Version` produced 0.1.0 packages; discarded. The script uses the right command.
  - Sandbox-packed DLLs are not byte-identical to the 3.31.1 DLLs committed in chuvadi-reader `ci/packages` (embedded build paths); names and versions match.
- Downloaded release assets from `github.com/arunshivab/chuvadi/releases` and checked SHA-256:

| Package | SHA-256 | vs report |
|---|---|---|
| Chuvadi.Fonts 1.0.0 | `c15a82d1caa3d70f3e2abe16dd94201ea1d3dae91764735a19ffa7398c37f5fe` | match |
| Chuvadi.Sheets 2.0.1 | `417f537f74826deeb8cd14492441800243b45df9e714cd9ce6daf9138571c253` | match |
| Chuvadi.Zip 1.0.0 | `e019f9b61d48d705e9b8e81e3ca8bcbb3114056b2127f4e9ea2af0aa51110104` | match |
| Chuvadi.Markup 1.0.0 | `3257478005d2a159e8cf9d88899876dd75a419b8d2cd7d7d6b6754f9213a4192` | match |
| Chuvadi.Docs 1.5.1 (stop-gap, not used) | `102b682a5820110cd547ea648db6d87dedbf57906ef33d2a1a26730c4df1c265` | not in report |
| Chuvadi.Print 1.0.0-rc.2 | `252b6d10204d37069a35040ea89d58e1662a452c4e05fd90a0d8b90cd1049cbf` | not in report (record lives in the Print project) |
| Chuvadi.Print.Ipp 1.0.0-rc.2 | `82304b782ce23ac5dcb3895e1fee31898abf3c22222f9f9c65c423fba68aa562` | not in report |
| Chuvadi.Print.Windows 1.0.0-rc.2 | `df1ab37a48786ca5f1822e033b2f0fd45ba7339d9850140365360defb527b375` | not in report |
| Chuvadi.Print.Remote 1.0.0-rc.2 | `973885310888f3ec683633e1e94db1950d30ab0a7c0c2a07df11678794e7ebbf` | not in report |

- `scripts/setup-feed.sh` (new) reproduces the feed into `./localpackages` (the path the repo's `nuget.config` already uses).

### 2. Working repo
- Access to `Sthraas/chuvadi-reader-platforms` arrived mid-session. Its `main` holds `README.md` + `docs/` (design handout, coordination).
- `platform/foundation` = chuvadi-reader `main` (c7b9e44) merged with the working repo's `main` (unrelated histories), keeping chuvadi-reader's `README.md`. `src/` and `tests/` are identical to chuvadi-reader `main`.

### 3. Baseline on Linux
- .NET SDK 10.0.403 (sandbox). `dotnet build` of Core, Ui, tests: **0 warnings, 0 errors**. `dotnet test`: **161/161 pass**. (The Windows host can't build here: WPF.)

### 4. Inventory and design
- `docs/foundation/INVENTORY.md`: every host-specific item in Core and Ui with file:line.
- `docs/foundation/PLATFORM-INTERFACE.md`: the draft contract and decisions F-1…F-6.
- New projects (new files only):
  - `src/ChuvadiReader.Platform` — contracts (`IPlatformInfo`, `IFileWriteBack`, `IAppPaths`, `IAccount`, `IClipboard`, `IFileManager`, `IShare`, `IAppLifecycle`, `IAppCommands`).
  - `src/ChuvadiReader.Hosting` — `AddChuvadiReader(AppStateLifetime)`, desktop defaults, key labels, command registry.
  - `tests/ChuvadiReader.Hosting.Tests` — 11 tests: every service resolves (process and per-connection), per-connection isolation, host override wins, drift guard against `Windows/App.xaml.cs`, macOS key labels, command routing.
  - `ChuvadiReader.Platforms.slnx` — programme solution; the existing `ChuvadiReader.slnx` is unchanged.
- Build of `ChuvadiReader.Platforms.slnx`: **0 warnings, 0 errors**; tests **172/172 pass** (161 + 11).

### 5. Existing-file edits — proposal only
- Made the proposed edits on a local scratch branch (never pushed); exported as `docs/foundation/proposal/foundation-edits-1.patch` (23 files, +290/−66), explained in `docs/foundation/EDITS-FOR-APPROVAL.md` (Group A diffs; Groups B/C wait for decision F-1).
- Verified with the patch applied: Platforms solution 0 warnings, 172/172 tests; WPF host **compiled** on Linux with `-p:EnableWindowsTargeting=true` (0 warnings) — running it needs Arun's Windows machine.
- `git apply --check` of the patch on `platform/foundation`: clean.
- Fixed in my own code while doing this: WPF has no `SetDataObject` retry overload (WinForms-only) → own retry loop in `WpfClipboard`; `DesktopAppPaths.WorkingFolder` now equals `Path.GetTempPath()` so moving Core onto it later changes nothing on desktop; drift test lists the two new host seams.

### 6. CI
- Existing `.github/workflows/ci.yml` (Ubuntu/macOS/Windows, `main` only) left unchanged.
- New `.github/workflows/platform-build.yml` (reusable job: runner, build, test, build-args, workloads, label, full-feed) and `.github/workflows/platforms.yml` (on `platform/**`): shared code on ubuntu x64, ubuntu arm64, macOS, Windows; the Windows app on Windows; the full feed reproduced from the tag. All builds `-warnaserror`.
- Local check of the CI restore path (`--configfile ci/nuget.config`, clean package cache) + `-warnaserror`: 0 warnings, 0 errors.

### 7. First CI run (ae24bcf) and fixes
- Passed: shared code on ubuntu-latest, ubuntu-24.04-arm, macos-latest, windows-latest; the unchanged Windows app on windows-latest (`ChuvadiReader.slnx`, `-warnaserror`, 161 tests).
- Failed: `feed` — chuvadi-pdf's nuget.config needs Chuvadi.Fonts in its git-ignored `.fonts-feed` (their `build/fetch-fonts.ps1`). It passed locally only because the package cache already had it. Fixed: `setup-feed.sh` now does the same fetch with the SHA-256 check. Re-verified with an empty package cache: 45 packages, build 0 warnings.

### 8. Signal for the UI chats
- Coordinator (6 Nov): Mobile app UI and Web portal UI chats join; they need a platform + form-factor signal.
- Added `ShellLayout` (Desktop / Tablet / Phone / Portal) + `ShellLayouts.From/Key/Shell()` to the contracts (7 new tests, 18 in the kit). Group A now also writes `<html data-shell>` and cascades `PlatformState.Shell`. Guide: `FOR-UI-CHATS.md`.
- Patch regenerated (23 files, +290/−66), re-verified: Platforms solution and WPF host compile with `-warnaserror`, 179/179 tests.

### 9. Decisions applied (coordinator, 6 Nov)
- Group A applied (aeeac43): 0 warnings incl. WPF host compile, 179/179 tests.
- Feed: `ci/packages` is the source (byte-identical to Windows); `setup-feed.sh --verify-pack` re-packs v3.31.1 only to check the package set (34/34 match). CI restores from `ci/packages`; the `pack-check` job replaces `feed`.
- Contract: F-5 (Web follows the browser: `ShellLayouts.From` gives Phone/Tablet for small browsers, `IsPortal()` for portal chrome); `SavesAsDownload`; `IAppCommands` reshaped and filled from `ShellService` by `ShellAppCommands` (kit default, 3 tests) — no Ui hook for the Mac menu bar; kit defaults for `IAppPaths`, `IAccount`, `IAppLifecycle`. `HANDOFF.md` written.

### 10. Groups B and C (proposal 2)
- `proposal/foundation-edits-2.patch` (27 files, +451/−86): write-back at every save, host folders, account name, individual Pdf packages (F4), Mac chat F1/F2/F3, About version bug fix, capability gating.
- Verified on scratch: Platforms solution + WPF host compile `-warnaserror`, 188/188 tests; save-site guard mutation-checked.
- Sheets 2.0.1 probe (throwaway): Core's only compile break is `using Chuvadi.Sheets.Excel` → `Chuvadi.Sheets.Model` in XlsxViewService.cs; then 0 errors.

### 11. chuvadi-pdf 3.31.2 (D-54)
- Tag `v3.31.2` present (commit aff17e6). Packed unchanged → 34 packages, 0 warnings; tree clean.
- `ci/packages`: 3.31.1 chuvadi-pdf set replaced by 3.31.2 (hashes in `PACKAGES-3.31.2.md`); `ChuvadiPdfVersion` 3.31.2; `tests/ChuvadiReader.Tests` umbrella 3.31.2; `setup-feed.sh` and the pack-check job point at v3.31.2.
- Empty package cache → only 3.31.2 restored. Platforms solution + WPF host: 0 warnings; 188/188 tests.
- Chuvadi.Fonts kept at 1.0.0 (the v3.31.2 tag pins it).

### 12. Combined hooks (D-26) and ReadyToRun (D-50)
- One patch for Web H0–H9, Web UI and Mobile UI hooks, D-35/37/39/42/46/48/52 and the Mac Catalyst checks (`3358b00`, `COMBINED-HOOKS.md`, `proposal/combined-hooks.patch`). H0 not added: every hook reads the existing contract.
- Pixel proof (Chromium, 6 routes × 1/1.25/1.5×): a first draft differed on Home — a conditional had merged the shelf caption's two text nodes, moving glyphs by sub-pixels. Desktop branches now keep the original markup verbatim: 18/18 identical. Library page folder path gated the same way (H9), re-proved.
- D-39 on WebKit 26.6: dividers painted at 5–9 of 10 sub-pixel positions before, 10/10 after (1–1.5×). Kept off Windows (Chromium differs at 1.25×/1.75×).
- Phone/tablet smoke: 5 routes each, no errors.
- Mobile UI, Web UI tests and the preview host added to the Platforms solution. D-48 regression test added (fails without the fix).
- Platforms solution + WPF host `-warnaserror`: 0 warnings; 206/206 tests.
- Startup re-check: ReadyToRun +1 method / +1.2 ms (noise); JIT +12 methods, time within noise.
- D-50 (`a1a4660`): Windows csproj publishes ReadyToRun (win-x64 default) only when publishing. Cross-compiled here from Linux: every ChuvadiReader DLL in the publish has native code; plain build stays IL. Publish 43 → 52 MB.

### 13. Second combined patch (7 Nov)
- Coordinator round: U-11 Web wording, Android wording, F-2, F-3, L-8, kit save-folder fallback, Chuvadi.Print packages. `aadd992` + `7c67b89`; `COMBINED-HOOKS-2.md`, `proposal/combined-hooks-2.patch`.
- L-8 via the open document (`PdfDocumentVm.AllowsPrinting`, read from the encryption dictionary at open — no second file read) + the Print card + `WpfPrintService`. Test fixture: `TestSigning.ProtectRestricted` with a no-print mask; the test fails without the fix.
- F-2 moved into Core (`GreetingText`) so it is testable; the name is never changed.
- F-3: `PendingOpen` records in a locked queue; `TryTake` hands each out once. Reader loops over them.
- Kit fallback mirrors `LinuxAppPaths`; Windows result unchanged (Documents always exists).
- Print packages copied from `platform/linux`; SHA-256s match its §18; dependency closure complete.
- Pixel proof: 9 screens × 3 scales, 27/27 identical once `~/Documents` exists. The first run differed only in the save-folder path (`/tmp/…` before, `~/Documents/…` after) — item 6 doing its job in this Documents-less sandbox.
- Preview gained `CHVD_FF=web`; checking the portal found that the Web host must register `PortalLinks` (by design; noted in HANDOFF).
- 229/229 tests; 0 warnings. Startup (ReadyToRun) 196.0 → 196.3 ms, 358 → 358 methods.

### 14. Licence, single-instance design, third patch (7 Nov)
- Licence files (drafts for legal review), shared metadata, Windows ships them; notices generated from each package's licence field with verbatim licence texts (Debian's Apache-2.0, .NET's MIT, the font package's OFL).
- Single instance: design with options (`SINGLE-INSTANCE.md`). Tested here: .NET named pipes on Linux leave the socket file after a crash (every later launch waits 500 ms) — rejected; lock file + Unix socket recovers from a crash; a frozen primary is detected in 1.5 s. Election 4.3 ms in a cold test process; socket set-up 12 ms, so it runs after the first paint.
- Third patch: Web UI Portal files (both rounds), CI on Node 24, Licences page (About row + `/licence`). Drop zone options in `DROP-ZONE-OPTIONS.md`.
- PR push to arunshivab/chuvadi-reader: still 403 (app not installed); branch kept current.

### 15. Legal documents (Arun's answers, 7 Nov)
- DPDP checked against published summaries of the Rules (notified 13 Nov 2025; core obligations from 13 May 2027; 90-day grievance limit; 72-hour Board breach report; one-year log retention for specified purposes — flagged to counsel against the portal's "nothing kept").
- Found: the portal keeps no appearance settings in browser storage (settings are per session in server memory; the Ui uses no browser storage), so the cookie notice says so and leaves a section ready.
- Found: the four display fonts in `wwwroot/fonts/google` shipped without their OFL texts; now in the notices (verbatim from google/fonts). Android declares no INTERNET permission, so Play's answer is "no data collected".
- `scripts/make-notices.py` rebuilds the notices from `ci/packages` and `legal/licenses/`.

### 16. Single instance built; host notices; fourth patch (7 Nov)
- Kit: `IAppInstance`, `IncomingFiles`, `DesktopSingleInstance` + `InstanceChannel`; Windows host wired. 13 tests (real OS paths per runner); 48/48 kit tests here, stable over 5 runs. Windows path compiled only (CI stopped).
- First-launch claim on Linux was 7.7 ms cold: culture formatting/casing (ICU), `string.Create<uint>` (JIT) and `getpwuid` removed → 1–3.5 ms, the rest is the first native open + lock; `ClaimAsync` overlaps it with host start-up.
- Wayland: the hand-over carries `XDG_ACTIVATION_TOKEN`.
- `IHostNotices` + Licences tab (preview shows it on phone/tablet only).
- P-06 and the Linux toast patch applied as given; W-1–W-4 as the Web portal UI chat worded them. 265/265; pixel-identical (one known harness artefact).

### 17. PR opened; D-90 proposal; D-89 built; Windows mutex fix (7 Nov)
- PR #11 opened on arunshivab/chuvadi-reader (4 commits, Arun sole author, no attribution). Its CI (Windows, Ubuntu, macOS) started automatically; cancelled after ~35 s to keep to "no Mac/Windows runs until confirmed".
- My 04:55 push to platform/foundation ran the old full matrix (repo now public). The Windows job failed 4 single-instance tests: an owned mutex is re-entrant on one thread. Fixed by never acquiring it.
- D-90 workflow patch on local branch `proposal/d90-workflows` (not pushed): Linux x64 per push, the rest manual, docs-only pushes run nothing, pack check only when the feed changes, cancel-in-progress, job timeouts. actionlint clean.
- D-89: `IDroppedFiles`, `PortalDropCatcher`, `portal-drop.js`, B wording; 7 browser checks; 27/27 desktop identical.

### 18. CI rules (D-93)
- Kept only D-90 (a) docs-only pushes run nothing and (d) cancel-in-progress per branch, in `platforms.yml` and `ci.yml`; the Linux-only matrix, manual Mac/Windows jobs, the pack-check split and job timeouts were dropped (repo public, minutes free). Local branch `proposal/d90-workflows` deleted.

### 19. Sixth combined patch (8 Nov)
- Mobile UI H-5 to H-12 (+ their current Phone files, the PhoneShell slot), Web UI H5 (merged by hand with H-5) and H6, D-96 touch tip. H-12 widened to every non-Windows platform (one rule, `PhaseZeroSamples`). `COMBINED-HOOKS-6.md`.
- Proof: desktop identical (Library's "1m"/"2m" relative time and the one-pixel Reader artefact aside); phone, tablet and portal smoke clean; 273/273; 0 warnings.

### 20. D-98 legal wording (8 Nov)
- Terms of Use, Privacy Notice B6 and the App Store portal text: "encrypted working area" → "kept in memory only, never written to disk" (D-28: tmpfs). Still DRAFT. Kept as accurate: the encrypted sign-in cookie (ASP.NET Data Protection) and HTTPS.
- Not changed (approved wording, D-20): PlatformText.ServerPrivacy still says "encrypted" on the portal (Settings footer, Library index hint, About › Network) — raised with the coordinator.

### 21. Seventh combined patch, part 1 (8 Nov)
- H-13 (Mobile UI), Web H7 + Portal files (PortalLegalLinks), Linux window-button layout (shared diff unchanged). 27/27 desktop identical; portal/phone smoke clean; 273/273. Part 2 waits for D-101 (live chrome event) and D-104 (drop overlay). `COMBINED-HOOKS-7.md`.

### 22. Seventh combined patch, part 2a (8 Nov)
- Portal privacy line "kept in memory only" (D-106), Android P-07, Web UI D-104 drop overlay and D-103 pitch. 27/27 desktop identical; drop checks pass; 274/274. D-101 still awaited.

### 23. Seventh combined patch, part 2b (8 Nov)
- D-101 written here (coordinator 20:22): `IPlatformInfo.ChromeChanged` (default does nothing), MainLayout redraws the top bar on non-Windows platforms. Contract test, plus the preview's Linux mode with a live-layout endpoint and `tools/PixelProof/chrome-changed.js` (6/6). 27/27 desktop identical; 276/276.
- Lesson: start the preview with `ASPNETCORE_ENVIRONMENT=Development`. Otherwise static web assets are off, `blazor.web.js` is served empty and the page never becomes interactive. Only prerender runs, so a live event finds no listener.

### 24. Eighth combined patch, part 1 (8 Nov)
- H-14 (Mobile UI: the phone opens at Fit width; desktop margin 60 px), Mobile UI's own phone and tablet files (9bb7f76), Web UI U-17 (b) Home drop zone during a drag (D-109). 27/27 desktop identical; phone fit 12 | 12 px; portal drop 7/7 plus U-17 state check; 276/276. Part 2 waits for D-112 and D-114. `COMBINED-HOOKS-8.md`.

### 25. Eighth combined patch, part 2 (9 Nov)
- The Linux chat's shared diff (B-02, B-03, B-07, B-08, B-09/B-10, B-11, B-19, B-23) without its D-101 hunks (already here), Linux host files and uitest.py. D-120 fixes WT-02, WT-09, WT-10/B-11b, B-08b, B-16 in the kit, B-22 (D-123). Mobile UI D-112 and D-114 (H-16). 295/295; Windows-layout screens identical apart from the intended Print-card text. `COMBINED-HOOKS-8.md`.

### 26. Ninth combined patch (9 Nov)
- B-07 through the library's `PasswordSupplied`; unlock card in the Password card's language; B-11a repair already shared via `RecoveryService` → `PdfRepairer.Repair`; Sheets 1.1.2 has no `XlsxReaderOptions.CancellationToken` (waits for the Sheets move). 297/297; 27/27 identical. `COMBINED-HOOKS-9.md`.
- Open questions to the coordinator: (a) `RequiresPassword` measured at the cost of a plain open, so not on the open path; (b) `PdfOpenOptions.Password` would mean the stream overload, which buffers the file, while the path overload already takes the password.

### 27. Tenth combined patch (9 Nov, D-130)
- B-24: the PDF open (existence check included) moved off the Reader's thread with a per-tab cancel; closing frees the slot at once; late results disposed; queued opens load side by side. Tests with a thread-blocking reader and a real FIFO (the old path hangs on them). 299/299; 26/27 + Home artefact. `COMBINED-HOOKS-10.md`.

### 28. Tenth combined patch, part 2 (9 Nov)
- Chuvadi.Zip 1.0.0 (release asset of `zip-v1.0.0`, commit 170bc40) into `ci/packages`, SHA-256 recorded (`PACKAGES-ZIP-1.0.0.md`), notices regenerated. Web UI Upload wording and Q-3 "this session" wording, with tests. 305/305; 27/27.

### 29. Eleventh combined patch (9 Nov, D-136)
- Chuvadi.Docs 2.0.0 and Chuvadi.Sheets 2.0.2 (release assets of docs-v2.0.0 / sheets-v2.0.2, SHA-256 in `PACKAGES-DOCS-SHEETS-2.md`), namespaces to `.Model`, table cells from `TableCell.Blocks`, whitespace shown as in the file. Library limits (Docs 20 MB / 64 MB; Sheets ForUntrustedInput) and cancellation (token, 60 s) replace Core's guard; viewers stop waiting at once. Corpus with independent expected values: old 18 wrong, new 0. 313/313; 24/27 + About (versions). `COMBINED-HOOKS-11.md`.

### 30. Eleventh combined patch, part 2 (9 Nov, D-137)
- Word limits keyed on `ServerSide`: portal 20/64 MB, desktop and mobile 100/400 MB (a 30 MB picture opens locally, is refused on the server). List markers from `Document.GetListLabels()`; Symbol/Wingdings bullets drawn as Unicode shapes. 324/324; 26/27 + Home artefact.

### 31. Twelfth combined patch, part 1 (9 Nov, D-139 item 1 + AT-03)
- chuvadi-pdf 3.32.0 from the release, 34/34 against its SHA256SUMS.txt. Stale commit stamp (aff17e6) checked: packed the signed tag, so 33/33 DLLs are identical in metadata, IL sizes and resources (`PACKAGES-3.32.0.md`). Printing follows `EncryptionInfo.EffectiveFlags` (the owner password prints; D-102 ends). LIB-1 pypdf `/P 4294965243` fixture opens (3.31.2 failed).
- AT-03: typed registrations with `DynamicallyAccessedMembers`; trim and AOT analysers on Hosting; settings JSON source-generated (byte-identical). `tools/TrimProbe` reproduced 6/53 failures before, 0 after; `trim-check` CI job. `TRIMMING.md`.

### 32. Twelfth combined patch, part 2 (9 Nov, D-142, D-143)
- W-01: the top bar's empty middle moves the window (press-stopping moved from the containers to display:contents wrappers; pixel-identical). Already in main. Test before FAIL / after PASS.
- W-02: dropped files reach the Windows host through WebView2's postMessageWithAdditionalObjects (host-drop.js and MainWindow.OnWebMessageReceived); WebView2's drop stays on. Already in main. Page-side test 5/5; host side for Arun's retest.
- D-143: the 93 Android packages MAUI 10.0.110 bundles (scripts/resolve-android-packages.py → legal/android/maui-android-packages.json) in the notices with licence and holder; Glide's BSD text; Play data-safety basis corrected.

### 33. Twelfth combined patch, part 3 (9 Nov, D-145)
- Mobile UI H-17 (desk header's small buttons in the ··· menu on touch), H-18 (Arrange keeps Document ▾ on touch), H-19 (Find scrolls the match itself into view; all platforms) from `mobile-ui-hooks-6.patch` (3e80750). 327/327; 27/27 identical; W-01/W-02 tests still pass.

### 34. AT-03 made structural (9 Nov, D-146)
- Registrations are typed `Core<TService, TImpl>` / `Seam<TService, TImpl>` calls (annotated `TImpl`, `TImpl : TService`); no `Type` tables. A new seam default such as Android P-08's `PlainPathLabels` is one `Seam` line.
- Found while proving it: the trim analyser doesn't flag a `(Type, Type)` array, so the first fix's annotated record was safe only while every entry used it. Guard test added; matrix in TRIMMING.md.
- 331/331 tests (Hosting 64); 0 warnings in both solutions; trimmed probe 53/53; StartupProbe no cost (JIT 1448 vs 1450). Windows: registrations pinned identical in order and type, and no Ui file changed.

### 35. Twelfth combined patch, part 4: Android P-08 path labels (9 Nov, D-146)
- From platform/android 4260ca4 (`docs/android/proposal/P-08-path-labels.patch`): `IPathLabels` seam with `PlainPathLabels` default (the path itself) in Platform; every path shown in the Ui (titles, chips, folder rows) goes through it; drift-guard test reads the Ui's .razor files.
- The patch's registration hunk targeted the old `(Type, Type)` table; registered instead as one typed line, `Seam<IPathLabels, PlainPathLabels>`, per §34. `TypedRegistrationTests` gains the new row.
- 333/333 tests (Hosting 66); 0 warnings in both solutions; trimmed probe 54/54; desktop 27/27 identical (Windows shows the same paths as before); drift guard proved by putting one raw `title="@entry.Path"` back: it fails naming Merge.razor:41.

### 36. Thirteenth combined patch, part 1 (9 Nov evening)
**Linux (platform/linux 2cb9c35, the f84c9ed diff rebased on c91a581):**
- B-24 reopened: the Reader no longer opens each new tab's file on the page's thread (`RefreshDocKind` / `_isXfaDoc` removed; nothing read them; the XFA notice uses the session).
- B-25: viewer errors follow WT-10. A plain sentence, the system's text under a collapsed **Details**, and one shared access sentence (`TabsService.CantRead`).
- S3 (Linux step 31b, found after D-139): the Print card gets the tab's password, so a file opened with its owner password prints. **Windows has the same fix:** before, it opened the file to print with no password and failed.

**Mac (platform/mac `docs/mac/foundation/*.patch`):**
- M-01 / M-11: the shell's own commands (Open a file…, Settings, Go to, modes, themes, tabs) reach `IAppCommands`, so the macOS menu bar has File › Open… and Settings.
  - Foundation change: published only when `Chrome.NativeMenuBar` (macOS). Other hosts have no menu bar to fill, so there's no extra render at startup and nothing changes there.
- M-08 to M-10: ⌃Tab cycles tabs, labelled ⌃Tab on a Mac (on Windows, Ctrl+Tab does exactly what it did); F11 is labelled ⌃⌘F on a Mac; the green light is Zoom in both states.
- D-132: privacy notice A2a for the macOS error log.

**Android Test (D-149):**
- AT-10 (Find drops typed characters): every typed field used `value="@x"` + `@oninput`, so each answer from the app wrote the field back to what it had seen so far. Now `@bind` / `@bind:get`/`@bind:set` with `@bind:event="oninput"` (Reader Find, viewer Find, bookmark rename, Library search and tags, Redact find, Bench search/range/bands, band editor, preferred name, Ctrl K).
  - `tools/PixelProof/find-typing.js`, with the round trip slowed: before "burstdt", "butwtt", "burwdt"; after "burstwordtest" in all three fields, 3 runs.
  - Guard: `TypingFieldsTests` fails if the old pairing comes back (proved: it names Library.razor:29 and :133 on the old file).
- AT-13 (a heavy image page sometimes never paints, CPU idle): not reproduced here, since it needs the device. Code review found a way a page stays a placeholder for good: in-flight renders were remembered by page number and never forgotten, so after the tab's document was reopened in place (Save in place, unlock) with the same page count, or a render landed in a replaced session, that page was never asked for again.
  - Now keyed by (session, page), forgotten when the render ends; a new session for the same tab re-arms the observers.
  - Still open for the device: the page render runs on the Ui thread (a 6000 × 6000 image takes 4 s and holds up the next open). Options are with the coordinator.

**Checks:**
- 342/342 tests (Hosting 75);
- 0 warnings in both solutions;
- trimmed probe 54/54;
- desktop 27/27 identical;
- StartupProbe the same (JIT 1453 both; times within noise).

### 37. Fourteenth combined patch: pages render off the Ui thread (9 Nov, D-152, AT-13)
- `ChuvadiPdfSession.RenderPageSvgAsync` draws the page on a worker thread, one page at a time per document (a per-session gate, requests in the order asked). A heavy page no longer holds up the Ui or the next open.
- **Why it's safe:** chuvadi-pdf says a `PdfDocument` is not for concurrent use. So after the open, every use of the session's document holds the same gate:
  - the render;
  - a measurement (`TryUseDocument`, which never waits: during a render it skips, and the next pointer move measures);
  - closing (`Dispose` never waits; a render in progress closes the document when it ends, and nothing new starts).
  - Layers are read once, at the open.
  - The page cache is locked.
  - A page drawn for layers that changed meanwhile isn't kept.
- Redact's lazy render keyed by (session, page) and forgotten when done, as the Reader's (§36).
- **Measured** with a 26 MB file holding one 6000 × 6000 JPEG, as AT-13: the call took 6549 ms to return before (the Ui thread blocked for the whole render); now 1.9 ms, with the page ready at 7.1 s. Its SVG is 4.0 MB after the raster fallback, from a ~35 MB vector SVG first, so the library ask (C, decode at display size) stands.
- **Guard:** `RenderOffUiThreadTests` (6 stall tests).
  - Rendering on the caller's thread fails 3 of them (caller held, two documents can't render together, measure held).
  - The other 3 pin one-at-a-time and order, closing mid-render, and dropping a stale-layer page.
- 348/348 tests (Reader 218); 0 warnings in both solutions; trimmed probe 54/54; desktop 27/27 identical; find-typing 3/3.

### 38. The osx-arm64 trimmed-launch "hang" on 556090b (9 Nov, coordinator 22:28)
- **What it was:** run 42654252893, first attempt. The osx-arm64 job has no runner name and no steps: it never got a macOS runner and sat in the queue until it was cancelled. On the re-run it also queued for 5 min before starting. Nothing ran, so nothing could hang.
  - That job runs only `tools/TrimProbe`, which builds the services and never renders a page, so D-152's code isn't on its path at all.
- **Could the render queue and a Ui dispatcher wait on each other? No.** A cycle needs the Ui thread to block on something the render side holds. Nothing on the Ui thread blocks:
  - `Dispose` and `TryUseDocument` take the gate with `Wait(0)` and never wait;
  - the render runs in `Task.Run` and never posts to the Ui;
  - its continuations use `ConfigureAwait(false)` inside the session;
  - callers only `await`; nothing uses `.Result` or `.Wait()` on a render.
- **Guard added anyway:** two tests on a one-thread dispatcher (posted work runs in order, as the WPF, Mac Catalyst, GTK and Android Ui threads do):
  - the Ui thread keeps answering (measure, cache, layer toggle, drop cache) while pages render, and each render comes back to it;
  - closing a tab on the Ui thread mid-render never blocks it.
  - Proved by making the gate block (`Wait(Timeout.Infinite)`): the suite goes red on the 5 s guard.
- 350/350 tests. Tests only; no behaviour change.

### 39. Fifteenth combined patch: fast paging (Linux on the fourteenth, platform/linux ba94dfa)
- **The finding:** every page entering the view queued a render and nothing withdrew it, and renders ran in order, so after 150 fast PageDowns the landed page waited behind the backlog (about 2 s on the CAD PDF, with memory growing).
- **Session (`ChuvadiPdfSession`):** renders wait in the session's own queue, not on the gate.
  - A render that hasn't started is dropped when its token is cancelled; nothing is drawn for it, and its task reports cancelled.
  - The worker takes the waiting page nearest the focus page (`IPdfSession.SetFocusPage`, a default no-op for other sessions), oldest first among equals. With no focus set (Bench, Redact) it's the order asked, as before.
  - Still one worker and the same gate, so D-152's guarantees stand: the document is never used by two threads, and nothing on the Ui waits.
- **Reader:**
  - one token per (session, page) render;
  - `PageLeft` (from the page observer, sent only for pages it asked for, so a long document doesn't send one message per far page) cancels it;
  - `OnPageVisible` sets the focus page;
  - a changed tab or reopened document cancels everything waiting.
- **Guard tests:**
  - 150 fast PageDowns at 40 ms a page: the landed page is drawn within the first 3, and at most 4 pages are drawn in all;
  - waiting pages drawn nearest the page in view first (exact order pinned);
  - a cancelled render never draws.
  - With the old queue (in order, not cancellable) all 3 fail.
- 353/353 tests; 0 warnings in both solutions; trimmed probe 54/54; desktop 27/27 identical (Home's relative-time artefact cleared on re-run).
- **Behaviour on every platform, Linux included:** pages render nearest the one in view first, and pages scrolled past aren't drawn.

### 40. Sixteenth combined patch: memory after closing a heavy document (Linux 36c, platform/linux-test ba94dfa note)
Measured with Linux's own CAD stand-in (`tools/linux/make-heavy-pdfs.py`, run here test-only), with a GC heap dump (dotnet-gcdump / dotnet-dump, testing tools, never shipped) after closing:

| After closing (one or two A1 sheets) | Live managed | Resident | Who held it |
|---|---|---|---|
| Before this patch | 205 MB | 1666 MB | a 134 MB `char[]` in the shared array pool, plus memory the runtime kept |
| Pool fix only | 77 MB* | 1404–1745 MB | memory the runtime kept for later use (committed, nothing alive in it) |
| Pool fix + relief | 77 MB* | 127–129 MB | — |

\* The 77 MB left was the probe's own stack slot holding its last page (gcroot: the probe's `Render` frame), not the app.

- **Our code, fixed:**
  1. The raster page's SVG was built three times over (base64, data URI, then an interpolated string that grew through `ArrayPool<char>.Shared`). The pool kept a 134 MB buffer for the life of the app, and three 77 MB copies existed at once while drawing.
     - Now `RasterSvg` writes the base64 straight into the final string, in one allocation, with the same characters as before (pinned against the old formula for 7 lengths).
  2. The runtime keeps the memory a big drawing used, even with nothing alive in it, so the app stayed near 1.7 GB after the tab closed.
     - `MemoryRelief`: when a closed document's pages held ≥ 64 MB, one aggressive collection runs on a worker 0.5 s after the close, at most once per 30 s (so a shared Web server never runs them back to back).
     - Measured: 1745 → 129 MB resident, a 74 ms pause.
- **Closing releases everything of ours:**
  - the session's page cache is cleared at close;
  - queued renders end empty;
  - an in-flight render closes the document when it ends;
  - session and document were collected (weak references dead).
- **Test (`MemoryAfterCloseTests`, run alone):** a large-format page of noise (≈ 96 MB of page SVG, the raster path the CAD sheets take). After close, live memory is within 16 MB of where it was, and memory kept by the runtime within 64 MB. It fails without the relief (563 → 655 MB kept) and with the old string building (1 → 129 MB live).
- **Left for the library (with B-27):**
  - drawing one A1 sheet of 120,000 strokes peaks at about 1.8 GB resident inside the rasteriser, and takes about 37 s here;
  - a page holding one big image first comes out as a vector SVG of about 35 MB before the raster fallback.
- 356/356 tests; 0 warnings in both solutions; trimmed probe 54/54.
- **Every platform, Linux and Web included:** that one collection after a heavy close.

### 41. Sixteenth combined patch, part 2: what allocated after the close (Linux step 47, platform/linux 64c9c16)
Reproduced in the desktop preview, which now opens real files (`CHVD_OPEN`, test-only). A cold app with the two sample PDFs and Linux's `cad.pdf` active: two sheets drawn, then Ctrl+W. Sampled with `tools/PixelProof/close-memory.js`, dotnet-counters and heap dumps (testing tools only).

1. **A sheet kept drawing for the closed tab.** The page observer had already asked for sheet 3 (1000 px ahead), and the gate drew it to the end: about 55 MB/s allocated at one core's CPU for 33 s after the close, then a burst at its PNG encode. On Linux, where a sheet takes about 0.3 s, that is the "back up within 2 s".
   - **Fixed:** the page being drawn stops when its page leaves the view and nobody else waits for it, or when the document closes. The library's rasteriser takes the token (`PageRasterizer.Rasterize(page, token)`).
   - Whoever asks for that page after the stop waits for a fresh draw.
   - Vector pages drawn by `SvgRenderer` can't be stopped inside the library: it takes no token. **Library item.**
   - After the fix, allocation and CPU drop to 0 within 1 s of the close.
2. **The relief didn't run for vector sheets** (their kept SVG is small).
   - **Fixed:** a document also counts as heavy when its renders allocated ≥ 256 MB (library included; counted on the render thread). A blank A1 sheet costs 277 MB to draw and keeps 0.1 M characters.
3. **Pooled buffers held by the Ui's transport.** After the close, about 260 MB stayed alive in .NET's shared byte pool: arrays of 8, 16, 32, 64 and 128 MB, grown while sending the pages' text to the Ui. No gcroot from our code. The pool lets go of a buffer only at a full collection after it has gone unused for about a minute.
   - **Fixed:** the relief does a second pass 65 s after the first.
   - Measured: resident memory 1198 MB before close → 623 MB at 0.5 s → **167 MB after the second pass** (cold start 114 MB, with the two sample PDFs still open).
   - The cause is page images travelling as huge strings; options are with the coordinator.

- **Tests (`MemoryAfterCloseTests`, run alone, 6):**
  - closing mid-sheet stops the drawing (well under half a sheet's time);
  - a sheet that leaves the view mid-draw stops, and the next sheet is ready within 1.4 sheet-times;
  - a costly but small-keeping document gets the relief.
  - The first two fail when the rasteriser is given no token; the third fails without the drawing-cost rule.
- 360/360 tests (3 runs of the Reader suite); 0 warnings in both solutions; trimmed probe 54/54.
- **Every platform, Linux included:** the drawing stops, and the second pass runs.

### 42. Sixteenth combined patch, part 3: the drawing line at 64 MB (Linux proposal, platform/linux 2f6a803, step 48)
- `MemoryRelief.HeavyDrawingBytes` 256 → 64 MB, Linux's one-line diff. Linux, cold 36c: memory back in 6 of 6 runs (5 of 7 before; the misses had allocated just under 256 MB). Warm full pass 121/121.
- **Paging never runs a collection** (new test `Paging_never_runs_a_collection_only_closing_a_heavy_document_does`): drawing, pages cancelled as they leave the view, the focus page, dropping a background tab's cache and a layer reset leave the relief alone, however heavy the drawing. Closing is what asks.
  - Proved by making a cache drop ask: the test fails.
  - The only caller is `CloseDocument`.
- **Ordinary documents don't qualify:** a text page costs about 0.04 MB to draw, so about 1,600 such pages would reach 64 MB.
- **No startup cost:** nothing on the startup path changed; the relief code runs only when a document closes.
- **Two drawings closed in a row** (Linux's note): the second close is skipped while the first relief runs, but that relief's second pass, 65 s later, collects for both.
- 361/361 tests (2 runs); 0 warnings in both solutions; trimmed probe 54/54.

### 43. Eighteenth combined patch (10 Nov)
1. **D-156: a second heavy close inside the gap waits for the relief instead of being dropped.** Linux's exact diff (`PROPOSAL-memory-relief-defer-10nov.md`, platform/linux ec108e7, on a203a62), applied unchanged, with its test.
   - Tests now set `MinGap` to zero in the memory class's constructor, so one test's relief never makes the next wait 30 s.
2. **B-30 (Linux Test, on 64c9c16): nothing in Core holds a closed document.** New retention test `Nothing_holds_a_closed_document_its_pages_or_its_queued_renders`:
   - a tab opened through `TabsService`, a page drawn and cached, one sheet mid-draw and one queued, then the tab closed;
   - the session, the `PdfDocument` and the drawn page's string are all collected;
   - live memory is within 16 MB of where it started.
   - It passes on add7b05 (before 4f67a4c) too, so the 680 MB that B-30 saw after a full collection on 64c9c16 wasn't a stuck reference. It was the sheets still drawing for the closed tab (4f67a4c stops them; on 64c9c16 a real-CAD sheet takes 10–13 s, so at 60 s the background sheets could still be drawing), and the shared byte pool's buffers from the Ui's transport, which go at the 65 s second pass (§41; the preview showed the heap's large arrays fall from ~423 MB to ~2 MB).
   - **For Linux Test:** measure 70 s or more after the close, past the second pass. At 60 s the pool's buffers are still there by design.
3. **B-29: the closed tab's raster pass is cancelled mid-sheet.** New test `Closing_mid_sheet_never_holds_up_the_next_file`: an A1 stroked sheet (a real `PageRasterizer` pass) closed 0.3 s in, then the next file opened.
   - The next file's page is ready within a second of its time alone.
   - The closed sheet has stopped by then (< 1 s).
   - On add7b05 it fails: the closed sheet was still drawing 5.2 s after the next file was ready.
4. **B-27 for the library list** (Linux Test): draw time is in the library rasteriser (`PaintStrokeOp` under `RasterizeInternal`). Real CAD sheet 1 takes 6–8 s and sheets 2–3 take 10–13 s, against about 1 s in Poppler; the stand-in takes 53 s. Nothing to change in the app.

- 363/363 tests (2 runs); 0 warnings in both solutions; trimmed probe 54/54.

### 44. Nineteenth combined patch: Linux's render findings (`PROPOSAL-render-findings-10nov.md`, platform/linux 8dcf4d8)
1. **A page back in view after its render was cancelled is drawn.** Linux's one-line diff, unchanged: a cancelled entry in `_rendering` counts as gone, so the page is asked for again. Pinned by a source guard. The Core side already gives a page asked for after a stop a fresh draw (§41).
2. **Moving to a page while the heights change lands on that page** (`reader.js`).
   - The view keeps an anchor: the page at the top and how far into it the view starts, or the page asked for after a jump.
   - A `ResizeObserver` on the pages puts it back whenever page heights change: the fit zoom landing, or a drawing replacing its placeholder.
   - The page box is reported once the jump's quiet time is over (it kept showing 1).
   - Gesture zooms (pinch, double-tap, marquee) still place the view themselves, and the anchor is re-read after them.
   - `tools/PixelProof/page-anchor.js` (continuous mode, with Chromium's own scroll anchoring off, as in WebKit, which has none): **before 0/3, after 3/3** (twice). Cases: jump then the fit shrinks the pages; the fit grows them mid-jump; scrolled by hand then the heights change.
   - On Windows, WebView2 already anchors natively, so its jumps behave as before. Desktop screens identical (every screen identical in at least one of 3 runs; the 1× relative-time and scrollbar artefacts move between runs).
3. **Memory after closing: the relief ran before the drawing was garbage.**
   - **Found:** Blazor keeps the render before last for diffing. One render after the document on show changes still holds the old document's page text (≈ 77 MB per CAD sheet); a second render lets it go. `PageReleaseTests` (Web Ui tests, real `PageSvg`, a minimal renderer) pins both halves: after one render the page is still alive, after a second it isn't.
   - **Fixed:** the Reader renders once more after the document on show changes, and keys every `PageSvg` by its document, so the old document's page components are disposed instead of reused. The page text goes at the close, before the 0.5 s relief.
   - **Outside the .NET heap** (Linux's ~150 MB after a full collection): none of it is ours or chuvadi-pdf's (both managed only). Here, without WebKit, resident memory comes back to within ~50 MB of a cold start (§41).
     - On Linux the rest is WebKitGTK and GLib in the app's process, and freed C memory that glibc keeps until `malloc_trim(0)`.
     - New `MemoryReliefNotice.Relieved` (Core, public static event) is raised after each relief pass, so the Linux host can call `malloc_trim(0)` there. That's the Linux chat's one line.
- 366/366 tests (2 runs); 0 warnings in both solutions; trimmed probe 54/54; find-typing 3/3.

### 45. Twentieth combined patch: the relief pass waits for the finalizer thread (D-158 part 1)
- **Linux 36c on the nineteenth patch:** 80 s after closing, the heap still held 681–807 MB that one more aggressive collection cleared.
- **Cause:** the shared byte pool lets go of idle buffers in a callback that runs on the finalizer thread *after* a full collection. The second pass collected again at once, so the buffers it trimmed became garbage just afterwards, and an idle app ran no further collection.
  - Reproduced with a test-only console program: buffers grown 8 → 128 MB on four pool threads (744 MB pooled), idle 62 s.
  - Today's pass left 248 MB live, which a later collection took down to 128 MB. With the wait, 128 MB right after the pass.
  - The pool keeps ~128 MB per long-lived thread whatever we do. D-158 part 2 (page images by address) removes the huge strings that grow these buffers in the first place.
- **Fix:** `MemoryRelief.Pass()`, used by both passes: two full collections, each followed by `GC.WaitForPendingFinalizers()`, then the aggressive one, then `MemoryReliefNotice`.
- **Test:** `A_relief_pass_also_frees_what_finalizers_release_during_it`. A stand-in drops a 96 MB buffer from its finalizer; after one pass, the buffer is gone. Without the waits it fails or passes depending on the race (1 of 2 runs failed). With them, 3 of 3 pass.
- 367/367 tests; 0 warnings in both solutions.

### 46. Twenty-first combined patch: page images by address (D-158 part 2)
See `docs/foundation/PAGE-IMAGES.md` for the design, the hooks per host and the proof.
- **Core:**
  - `PageImages` store;
  - `ChuvadiPdfReader(PageImages, IPageImageOwner)`: raster pages are kept in the store and drawn from `_chvd/pages/<token>.png`. The parameterless reader still draws inline, for tools and the existing tests.
- **Platform:** `IPageImageOwner` with `LocalPageImageOwner` (`"local"`).
- **Hosting:**
  - `PageImageFileProvider`;
  - registrations `Seam<IPageImageOwner, LocalPageImageOwner>` and `Shared<PageImages>` (one per process, whatever the lifetime);
  - a reference to `Microsoft.Extensions.FileProviders.Abstractions`, already in every WebView host.
- **Windows:** `ChuvadiWebView`.
- **Preview:** the endpoint, with the same rules as the portal's except sign-in.
- Pixel-identical raster page (1× and 2×, twice); preview memory 2354 → 438 MB with the same pages shown.
- 385/385 tests (2 runs); 0 warnings in both solutions; trimmed probe 56/56.

### 47. Twenty-second combined patch: H-20 (Mobile UI, platform/mobile-ui c5c0b7e; D-134, D-151)
- Mobile UI's `H20-tools-rail-heading.patch`, unchanged: `SideRail` gains `Label` (its `aria-label` is `Label ?? Heading`). The five tools rails show **TOOLS** and keep their mode name as the label (READ, MARK, PROTECT twice, ARRANGE), so a screen reader hears what it heard before. The view-only document's rail already said TOOLS.
- Guard: `ToolsRailHeadingTests` (all six tools rails say TOOLS; the five mode names stay as labels; the rail's aria-label reads `Label ?? Heading`).
- **Windows behaviour change (D-134):** the tools rail heading reads TOOLS instead of READ/MARK/PROTECT/ARRANGE. Desktop before/after: only the rail heading differs (≈ 40 × 6 px at 1×, at the rail's top), plus Home's clock artefact. Every other screen identical.
- 386/386 tests; 0 warnings in both solutions.

### 48. PR #13's first Windows run: a test measured its own stack (10 Nov)
- **The failure:** `Closing_a_heavy_document_brings_memory_back_near_where_it_was` failed once on windows-latest with 72 MB still live after the close (limit 16 MB). The re-run passed. Not H-20's (rail markup only).
- **Found by reproducing the pattern and taking a heap dump:** `gcroot` on the 72 MB page string led to a stack slot of the test helper's own async frame (`MoveNext` of the helper that drew the page). When the drawn page's task completes, the test method can carry on inline, on top of that frame, and measures memory while the frame still holds the page. Whether it runs inline depends on timing, which is why the failure was intermittent. Nothing in the app held it.
- **Fixed in the test:** `await Task.Yield()` after the helper and after the relief, so the measurement runs on a fresh stack. No production change.
- 386/386 tests; 0 warnings.


### 49. Twenty-third combined patch: Android Test round 5 — Mark with a finger (AT-15), the page box after opening a document, Find (AT-09) (10 Nov)
- **AT-15, found:** Android's host says `Pen` always (`AndroidHostServices.Input`: Touch | Pen | Keyboard), so `<html data-input>` has "pen" on every phone and tablet. The pen split (design 12e, D-42: the pen marks, a finger pans) then took every finger that started on the markup layer: it stopped the pointerdown and captured the pointer to the desk. That is exactly Android Test's log (pointerdown on `.mk-layer`, pointerup on `.rdesk`). **Fixed (reader.js):** the split starts only after a pen has touched the desk in this run; until then a finger marks. A host says "pen" when the system supports one, not when one is there.
- **AT-15, second point (the awaited rectangle):** every markup press (`MkDown`, the move/resize starts for text, shapes, lines and images, and Redact's `MkDown`) is now a tracked task; `MkUp` waits for a press still in flight and applies the lift point as the last move. Not reproducible in the preview (Blazor Server sends one event at a time); kept because Android's WebView may not, and it does nothing when the press is done.
- **Page box drift, found:** the desk is shared by every tab, so a document shown for the first time kept the last document's scroll offset; and since the nineteenth patch (f88f9ef) the last document's anchor page was carried into the next `init`, pulling the new one to that page as its heights changed — "page 1, then 4 of 4 two seconds later". **Fixed:** `init` takes `newDocument` (set when the active tab changes) and starts with no anchor; a document shown for the first time is put at its top before the fit.
- **AT-09 on tablet, found:** with the page taller than the view, the Find scroll was undone by a page drawn during it (the anchor still pointed at the page's top), and a match at a page's foot placed a third of the way down left the next page covering most of the view, so the page box named that page. **Fixed (scrollToMatch):** the anchor is the match's place, and the view stays on the match's page where the match allows (it ends at the page's foot instead of showing the next page). Snapping pages are left to the snap.
- **Proof:** `tools/PixelProof/touch-markup.js` (tablet preview; finger tap → text box, finger drag → rectangle, slow rectangle read, after a pen a finger pans): before 0/5, after 5/5, 4 runs. `tools/PixelProof/page-box.js` (tablet preview, Android Test's `doc-12p.pdf` and a 4-page PDF, one fresh preview per case): before 1/5 (opening after page 9, 3, 12: box 4, 3, 4; Find at fit width: match off screen), after 5/5.
- **Guards:** `TouchMarkupTests` (the split waits for a pen; every press is tracked and `MkUp` waits), `PageBoxTests` (`init` drops the anchor for another document; the first show starts at the top; Find anchors the match and stays on its page). Both fail on 846706e.
- **Windows behaviour changes:** a document shown for the first time opens at its top (it kept the last tab's scroll offset); Find on a zoomed or tall page keeps the view on the match's page and the match stays put while pages draw. The pen split never runs on Windows (no "pen"). Desktop before/after: every screen identical apart from Home's clock artefact.
- **Linux:** the same three changes apply (shared Ui); Linux declares no pen, so only the first-show and Find changes are seen there.
- AT-13 (renders off the UI thread, re-render after reopen): the render and memory tests 25 runs in a row, see the status.

### 50. Twenty-fourth combined patch: show what the file holds — Excel number formats (D-161), the CropBox everywhere (D-160 revised), the audit, and the Linux fresh-open stall (10 Nov)
- **Excel (D-161):** every cell shows Chuvadi.Sheets' display text (`Cell.GetDisplayText`) in the system culture (`NumberFormatOptions.Culture = CultureInfo.CurrentCulture`; en-IN gives 12,34,567 and ₹ 12,34,567.50), colour sections colour the text, a conditional format's number format, fill and font apply, and a `*` fill keeps an accounting symbol at the left edge. The stored value stays underneath, unchanged (`SheetCell.Value`: numbers in their shortest exact form, dates as the stored day count, TRUE/FALSE, text as written): copy all and Find use it, hovering a cell shows it, and clicking or tapping a cell shows it in a value bar above the grid. Numbers and dates align right, booleans centre. No formatting is done in the app. **The Web host must set the request's culture to the person's** (the server's own culture is not theirs).
- **What the library can't show yet** is listed as SH-L1 to SH-L10 in `FILE-FIDELITY-AUDIT.md`; the two that matter most: time-only cells show `########` and lose their value (SH-L1), and built-in date 14 shows 03-15-23 on en-IN where Excel shows 15-03-2023 (SH-L2).
- **CropBox (D-160 revised):** chuvadi-pdf 3.32.0 already draws the CropBox and nothing passes another box. But everything the Reader placed on a page still used the MediaBox, so on a cropped page it landed elsewhere. New `ShownBox` (CropBox within MediaBox, inherited ones too); redaction boxes, text, shape and image markups, page numbers, the bench's crop, margins, resize and N-up, measuring, redaction search boxes, the raster page's SVG size (it was stretched) and Properties' page size all use it. Files whose boxes are equal are unchanged, byte for byte paths included (`AtOrigin`). Library: headers/footers and watermarks still sit on the MediaBox (PDF-L1, PDF-L2).
- **Audit:** `docs/foundation/FILE-FIDELITY-AUDIT.md` — 17 Excel, 8 PDF, 5 Word and 4 Markdown/text/HTML items, each with a fix or a library item, and three questions for Arun.
- **Linux fresh-open stall (bf60da9), found by reproducing it** (`tools/PixelProof/fresh-open.js`, preview `POST /__preview/open`): when a document finished loading between a render and its `OnAfterRender`, the observers were armed with the previous render's desk element, which the loading view had already removed. `init` failed silently, so no page was ever asked for and the fit measured nothing — the portrait placeholder at the old zoom, for good. Before: 10 of 13 fresh opens never drew sheet 1. **Fixed:** armed only after a render that drew the desk for this generation, retried if arming fails; and a first page that takes longer than the fit's 2 s wait is fitted when it lands (unless the person zoomed meanwhile). After: 17 of 17 drawn and fitted.
- **Found on the way (anchor, nineteenth patch):** the anchor is taken 200 ms after scrolling stops, so a page that changed size just after a wheel or finger scroll pulled the view back to where it had been. Now a resize after the person's own scrolling takes the anchor afresh. `page-anchor.js` case 4: before FAIL (page 10, wanted 12), after PASS; cases 1–3 unchanged.
- **Tests:** `XlsxDisplayTests` (34, hand-written Excel en-IN results, and every stored value against the sheet's own XML), `OfficeViewTests` moved onto the stored value, `CropBoxTests` (11; 6 fail without the fix), `FreshOpenTests`. Three skipped tests name their library item (SH-L1, PDF-L1, PDF-L2). 438 pass, 3 skipped; 0 warnings in both solutions; trimmed probe 56 of 56; no startup cost (nothing runs before a workbook or cropped page is opened).
- **Windows behaviour changes:** Excel cells show their formats and the value bar appears on click; on PDFs with a CropBox, redaction, markups, numbering, bench tools, measuring and Properties follow the page as shown; a document opened while another loads is always drawn and fitted; scrolling is never pulled back by a page landing. Desktop screens before/after: identical (Home's known 1× artefact apart).
- **Linux:** all of the above apply. The fresh-open fix and the anchor change are the ones Linux Test should re-check (36c first run).

### 51. Twenty-fifth combined patch, parts 1–3 (D-173): AT-17, AT-16, the Android cold open (D-164), H-22, the Mac tab lock, RemoveOwner (WT-21), relief for Excel and Word (WT-19) (10–11 Nov)
- **AT-17 (Mark › Text by finger), reproduced** (`touch-markup.js`, before: the caret stayed on the page, "chuvadimark" ran one-key commands and left Mark). **Fixed:** the tap itself puts the caret in an unseen field (so a touch keyboard opens inside the gesture), and the new box takes it over when it is drawn, with anything typed in between (`focusNewText`); with a text box selected, a plain key goes into the box instead of to a one-key command (shell.js), and the Reader's bare keys stand down while the caret is in a field. After: caret in `TEXTAREA.mk-ta`, "chuvadimark 123" typed into the box.
- **AT-16 (tablet page box after Find): not reproduced here** (Chromium, `page-box.js find`, `find-width` and the new `find-keyboard` all show 3 before and after). Two ways the box could be wrong are removed: the page in view is now measured from where the pages are (halving to the first page in view), not from the observer's table, which is filled a moment late so a sliver of the page before could win; and every jump reports the page on screen when its quiet time ends (a jump that ended early sent nothing). Find's second scroll gets its own quiet time. Android Test to confirm on the tablet.
- **D-164 (A): the incoming file is not parked.** `IncomingFiles` asks for the open as the file arrives (the request queue keeps the order); only `Delivered` (bring the window forward) waits for the first render, and a launch without a file still brings nothing forward. `MainLayout` starts on the Reader when a request is waiting, so Home isn't drawn first and thrown away. The shell's own loads (folders, profile, theme, shell.js) run as before, alongside the open; their order is unchanged, so a normal start is unchanged.
- **D-164 (C), the tablet's 2 s before the first render request:** the timeline was measured before patch 24. Its length is the fit's 2 s wait for a drawn page, which only shows when the observers weren't armed — the fresh-open fault patch 24 fixed (armed with a desk the loading view had removed). On 741930b a small PDF opened into a running tablet preview was never drawn in 1 of 6 runs; now 6 of 6 draw in 34–121 ms after the page boxes. No 2 s gap seen here; Android Test to re-measure.
- **H-22** (Mobile UI `mobile-ui-hooks-9.patch`, D-163: page-tile actions in the desk menu; Bench.razor only) applied as sent. **Mac** `TabsService-overlapping-opens.patch` (a lock around tab-list changes, two tests) applied as sent.
- **WT-21:** `PageImages.RemoveOwner(owner)` frees every image a session drew; other owners' stay. Web calls it at session end.
- **WT-19:** reading a workbook or a Word file reports what it allocated (`LoadedBytes`); the viewer hands that to `ViewMemory.Released` when the view is let go (tab closed, another file, reload), and a stopped or refused open does the same; 64 MB or more asks for the relief PDFs get. Measured: a 120,000 × 6 workbook, live and committed memory back near where they were (3 runs).
- **Tests:** router (3), tab concurrency (Mac's 2), RemoveOwner, view memory (3). 446 pass, 3 skipped (library items); 0 warnings in both solutions; trimmed probe 56 of 56. Startup: nothing added to a normal start; a start with a file skips Home.
- **Windows behaviour changes:** started with a file (double-click, Open with), the app opens on the Reader instead of Home first; a new text box has the caret at once and typing with a text box selected goes into it; the page box after a jump always names the page on screen; closing a heavy Excel or Word file gives its memory back. Desktop screens before/after: identical (Home's known 1× artefact apart).
- **Linux:** the same. **Web:** call `RemoveOwner` at session end. **Waiting:** part 4 (Docs 2.1.0) for the package and hash in `docs/coordination/library/`.

### 52. Twenty-fifth combined patch, part 4: Docs 2.1.0 (D-168), and two faults the Windows runner showed (11 Nov)
- **Docs 2.1.0** (hash and tag checked, `PACKAGES-DOCS-2.1.0.md`): Word files open with the library's limits for files somebody was sent (`ForUntrustedInput`: ratio 200:1, depth 128, 1,000,000 elements a read), with the D-136 server sizes and D-137 local sizes on top (locally the file itself may be 400 MB; the library's 50 MB applies on the server). The Reader reads in one `Document.Load` call with the open's token, so the reader-lifetime token needs no change. Optional parts the library had to skip are named above the page (`WordView.LeftOut`, from `Document.SkippedParts`). A damaged protected file is shown as damaged, not as a wrong password.
- **Memory test on Windows (first item, 10 Nov), found:** not the render worker (a hand-over fix still failed 3 of 6 and 8 of 10 on the runner) and not background collection (fails with it off). The tests set `MemoryRelief.Settle` to zero, so the measuring collections ran back to back and one of them stopped a thread that still had the closed page on its stack; the page was gone 3–13 ms later. The app waits 500 ms before it collects, so it never kept a closed heavy page. **Fixed:** the three measuring tests run with the shipped settle (`MemoryRelief.ShippedSettle`); thresholds unchanged. Windows runner: 16 full runs, memory tests clean.
- **Tab saves, found in the same 16 runs** (`Overlapping_opens_from_several_threads…` failed once): each overlapping open saved the tab list from its own thread, so saves ran side by side. In the app an older list could be written after a newer one, leaving a tab out of the next start; in the tests the in-memory store is a plain dictionary. **Fixed:** `TabsService` saves one at a time, each with the list as it is when its turn comes. New test (a store that counts overlapping saves): 15 overlaps before, 0 after, and the last save holds every tab.
- **Tests:** 453 pass, 3 skipped (library items); 0 warnings in both solutions (built from an empty package cache); trimmed probe 56 of 56. Startup: nothing added.
- **Windows behaviour changes:** a Word file with a missing or damaged header, footer or picture says so above the page; a damaged protected Word file says it couldn't be read; Word files nested deeper than 128 levels, packed tighter than 200:1 or with more than a million elements are refused as too large. Desktop screens before/after: identical apart from the Docs version in About (and Home's known 1× artefact).
- **Linux, Mac, Android, Web:** the same.

### 53. Twenty-sixth combined patch (part 5, one PR, D-176 revised): /Rotate on screen (B-32), the Excel grid as the file holds it (audit E-05 to E-16, D-171, D-172), the value bar and tab fixes, text encoding (11 Nov)
- **Base:** Reader main dd7138a (Windows PR 15 brought in). One PR, a commit per step.
- **Excel value bar (H-23 and the Web portal UI diff, one fault):** the tap listener was asked for once, in a render that could run before the grid existed. Web portal UI's diff applied as sent (the script says whether it is on; asked again until it is). It replaces Mobile UI's H-23.
- **Word left-out note margins:** Web portal UI's one-rule diff, as sent.
- **WT-22, the shared Core part:** `TabsService` is disposable and closes every document it holds when its owner goes; the saved tab list stays. Keeping tabs across a page reload (D-174) is Web's: one tab service per session.
- **B-32 (`/Rotate`), found:** shared Core, not the library. The renderers have `ApplyPageRotation`, off by default; the Reader never asked for it, while redaction, shapes and measuring already allowed for the turn (so on a turned page they were also misplaced). **Fixed:** screen (SVG and the large-sheet image) and image/SVG export turn the page; page numbers, text and pictures added in Mark are drawn on the page as shown and then placed on the page's own space (`ShownBox.FromShown`), so they stay upright in their box; Properties gives the size as shown; the bench's crop, mask, margins, resize, N-up and booklet rebuild a turned page as shown (`ShownBox.ToShown`). On screen (`tools/PixelProof/page-rotate.js`): before 1 of 4, after 4 of 4. **Library items:** PDF-L6 (the rasteriser draws nothing for a picture placed with a quarter or half turn; print and image export miss it, the file and the screen are right; checked with Poppler, testing only), PDF-L7 (header/footer ignores `/Rotate`), PDF-L8 (watermark ignores `/Rotate`).
- **Excel grid, rebuilt as a window onto the sheet:** the old table drew every column and capped the sheet at 5,000 × 256. Now only what is on screen exists as elements, each cell placed from the file's own column widths (Excel's width-to-pixel rule) and row heights; headers and frozen rows and columns stay put. With that: any row and column (E-05), hidden rows and columns (E-06), merged cells (E-07), the file's sizes (E-08), text running over empty neighbours with no ellipsis (E-09), no forced bold (E-10), borders, pattern and gradient fills, strike, super/subscript, double underline, indent, rotation, on empty cells too (E-11), rich text (E-12), data bars and icons (E-13), comments and links (E-15), gridlines off, right-to-left and the sheet's zoom (E-16). **D-171:** Find matches the stored value or the shown text. **D-172:** hidden sheets are shown, dimmed and marked. A sheet's pictures and charts are counted under the grid ("2 pictures or charts aren't shown").
- **Not done, said plainly** (each in `FILE-FIDELITY-AUDIT.md`): shrink-to-fit, auto-fitted row heights and room for turned text (need text measuring), diagonal borders, exact dash patterns, Excel's own icon pictures (ours are a likeness), pictures and charts (Layout), a merged range or running text that crosses the frozen line is cut there, a number too wide for its cell is cut where Excel shows ##### (SH-L7), a link is shown, not followed. A sheet used to its very last row (1,048,576) is 21 million pixels tall at 100 %, near the largest a browser lays out; above about 150 % zoom such a sheet may not scroll to its end.
- **B-31 / SH-L1:** purely the library, and in loading, not formatting: a stored 0.75 loads as 1899-12-30 18:00, which `ToSerial` gives back as -0.25. The exact ask is `LIBRARY-ASK-SHEETS-SH-L1.md`.
- **Text encoding (T-01):** a file that isn't Unicode is read as Windows-1252 (27 characters mapped in Core; no code-page provider, nothing added to a start).
- **Proof:** `tools/PixelProof/excel-grid.js` 19 of 19 (sizes, hidden, merged, overflow, rich text, bars and icons, borders, comment, link, a cell at row 6,000 column 300 drawn when scrolled to, frozen parts stay, 278 elements drawn on that sheet, Find both ways and scrolling to a far hit, right-to-left, gridlines off, zoom). New tests: `PageRotateTests` (49, 3 skipped for PDF-L6 to L8), `XlsxLayoutTests` (16), tab disposal and encoding.
- **For other chats:** Mobile UI's `mobile.js` and `checks.py` select `td.xv-cell`; cells are now `div.xv-cell` (same `data-a`, `data-v`, `.xv-valbar`), so the selector should be `.xv-cell`. Web: `TabsService` now closes its documents on dispose.

### 54. Pinch-to-zoom on every host (Arun's Linux laptop, 11 Nov)
- **What the shared Ui did:** the PDF view zoomed on a wheel event with Ctrl held (how WebView2 and Chromium deliver a trackpad pinch) and on two fingers on a touchscreen. It had no handling of WebKit's gesture events, and the Word, Excel, Markdown and text viewers had no pinch at all.
- **Now, in the shared Ui (`reader.js`):** one piece takes a trackpad pinch three ways: Ctrl + wheel; WebKit's `gesturestart` / `gesturechange` / `gestureend` (the Mac host, Safari), stopping the browser's own whole-page magnify; and a host passing its own gesture on, `window.chuvadiPinch(phase, scale, x, y)` with phase `begin`, `change` or `end`, the scale since `begin`, and the pointer in the page's CSS pixels (left out: the middle of the view). The PDF view and the other viewers both use it; the place under the pointer stays under it. The viewers' pinch (trackpad, Ctrl + wheel, and two fingers on a touchscreen) changes their text size, 60 to 200 %, which is their zoom.
- **For the Linux host:** WebKitGTK does not give the page a trackpad pinch, so the host has to catch GTK's zoom gesture on the web view and call `window.chuvadiPinch`. (That WebKitGTK sends nothing is the Foundation's understanding, not something it could try on a device.)
- **Not covered:** an HTML file shown rendered sits in its own frame, so a pinch over it doesn't reach the Reader; its source view does zoom.
- **Proof:** `tools/PixelProof/pinch-zoom.js`: Chromium 10 of 10, WebKit 7 of 7 (Ctrl + wheel is not played there). Before: only Ctrl + wheel on a PDF did anything. A two-finger pinch on the Word viewer on the tablet preview: 100 % to 167 %. Guards: `PinchZoomTests` (3).
- **Windows behaviour changes:** Ctrl + wheel and trackpad pinch now zoom Word, Excel, Markdown and text files (they did nothing there). PDFs are unchanged.
- **Linux, Mac, Android, Web:** the same; Mac and Safari gain trackpad pinch on PDFs.

### 55. Patch 27, added to PR 18: a mark lands under the pointer on every engine (Mac Test M-27, S1); repo `global.json` (D-178, D-186) (15 Nov)
- **M-27, read:** patch 26 changed nothing in pointer-to-page mapping (in the shared Ui it touched only the Excel view, the Word note's style and the viewers' script; its `/Rotate` work is in Core, which only receives fractions of the page). A pointer becomes a place on the page one way: (pointer − the mark layer's left) ÷ the layer's width, the rectangle read by the script (code from June, the same on every host). The page is zoomed with CSS zoom, and older WebKit reports a rectangle under it in the element's own unzoomed pixels: the mark then lands at pointer times zoom, which is M-27.
- **Fixed:** the script asks the engine once, with a hidden probe, which it does, and puts the rectangle right (`screenRect`); Reader marks and Redact boxes. No change on Chromium or current WebKit.
- **Proof:** `tools/PixelProof/mark-pointer.js`, a rectangle dragged between two screen points at three zooms, checked by asking the page what is under the pointer: Chromium and WebKit pass before and after; with rectangles reported as older WebKit does, before fails, after passes. That an older WebKit is what the Mac runners have is inferred from the symptom; Mac Test proves it on them. Guards: `MarkPointerTests` (3).
- **Still to check on such an engine:** other places that measure zoomed pages (the page box, Find scrolling to a match, fit) were not changed.
- **`global.json` (D-186, strict):** SDK 10.0.403, workload set 10.0.403, roll-forward disabled. **Found while adding it:** with the workload set pinned, no project builds, not even Core, until that set's manifests are installed (`MSB4242`, "10.0.403 (not installed)"). One command per machine, once, in the repo folder: `dotnet workload update` (6 seconds here). Every workflow reads the file (`global-json-file`) and runs that command after setting up the SDK.
- **Mac:** with PR 18 in, the Mac host's own pinch handler (`cf17eff`, which forwards the pinch as Ctrl + wheel) and the shared gesture handling may both zoom; one of them should go.

### 56. Patch 28: turned pages (Mobile UI F-1, F-2), hidden Find matches named (D-188), and four patches from Mobile UI, Web portal UI and Mac (16 Nov)
- **Base:** Reader main 04d97d7. One PR, a commit per step.
- **As sent, each its own commit:** Mobile UI H-24 (AT-22: a selected mark's card has a close control on tablet and phone; Mobile UI's own fix in 5a49864 keeps Save reachable, this hook is the part in the shared Reader page); Web portal UI's D-187 (Sign with certificate stays on the portal, greyed out with its reason) and its Find-box focus; Mac's M-28 (keys bound with no PDF opened yet; Ctrl or Cmd F opens the viewers' Find). M-28 also answers Web portal UI's finding that Ctrl F did nothing on Word, Excel, Markdown and text files, so no separate task remains. Mac's own M-27 patch (`docs/mac/foundation/M-27-webkit-css-zoom-rects.patch`) is not taken: patch 27 already has that fix.
- **F-1, found:** a Find match's boxes were turned into fractions of the unturned page, while the page is shown turned since patch 26. **Fixed in Core** (`ShownBox.Fractions`): the box is where the word is shown, on its side for a quarter turn; the highlight's extra depth goes across the text. Search-and-redact uses the same boxes, so the word found on a turned page is the word covered (it was misplaced there too).
- **F-2, found:** one zoom for the whole document, measured from the first drawn page. In a file whose pages differ in shape, a turned or wider page then ran off the side (549 px in a 412 px phone). **Fixed:** while Fit width or Fit page is on, a drawn page that needs another zoom to fit gets its own (`fitEachPage`, a `--rpage-zoom` on that page); pages of the fitted shape are untouched; a zoom of the person's own puts every page back on one zoom. The fit is measured from the page on screen.
- **D-188 (U-19 a):** Find matches of the sheet on screen that are in a hidden row or column are named above the grid: "2 matches are in hidden cells: A5 (hidden row), C6 (hidden column)"; the first five, then "and N more".
- **Proof:** `tools/PixelProof/patch28.js`, before 3 of 13, after 13 of 13 (F-1 on each turn, F-2 on a phone at 412 × 915, D-188, Ctrl F and the cursor on Excel and Word). Re-run after: pinch-zoom 11 of 11, mark-pointer 9 of 9, touch-markup 9 of 9, page-anchor 4 of 4, page-box 3 of 4 (the fourth, "open after page N", reads the page box as "N" before this patch too: the proof's own reading, the page and scroll are right). New tests: `PageRotateTests` Find and search-and-redact on each turn (8), `TurnedPageUiTests` (3).
- **Windows behaviour changes:** Find's highlight on a turned page is on the word; search-and-redact on a turned page covers the word; in a file with pages of different shapes, Fit width and Fit page fit each page; Ctrl F opens Find on Word, Excel, Markdown and text files, with the cursor in the box; hidden Find matches in Excel are named. Files whose pages are all one shape, and the mark cards on desktop, are unchanged.
- **Encoding picker, measured for the Windows Reader chat's design:** `System.Text.Encoding.CodePages` is part of .NET (no package). In a trimmed build it adds one file of 0.7 MB (linux-x64 726 KB, osx-arm64 726 KB, android-arm64 715 KB; the trimmed folder grows 23.5 to 24.2 MB), no trim warnings, 109 encodings. Registering it takes about 2 ms and the first decode about 15 ms, so it is registered on first need, never at start.


### 57. Encoding picker, Core side (16 Nov)
- **What:** `TextEncodings` (Core): the list for a picker (`All`, 38 encodings in 8 groups, each a .NET code page number and a name), `Decode(bytes, codePage, out bytesNotFitting)`, and `TextViewService.Load(path, codePage)`. `TextDocument` gains `CodePage`, `EncodingChosen` and `BytesNotFitting`. No Ui change; the automatic read gives the same text as before.
- **Rules kept:** a chosen encoding is never second-guessed and never refused as binary; bytes that do not fit are still shown (U+FFFD, or for a one-byte code page the stand-in Windows gives an undefined byte) and counted once each; a byte-order mark is consumed only by its own encoding; Windows-1252 by hand uses the same table as the automatic read.
- **Count on the automatic read:** zero, except when a file falls back to Windows-1252 and holds one of the five bytes that page leaves undefined (81, 8D, 8F, 90, 9D); a picker can use that to suggest another encoding.
- **Startup:** the code-pages provider is switched on the first time a code page that needs it is asked for. `tools/TrimProbe` now fails if it is on after every service is built, or if any listed encoding is missing from a trimmed build: "38 encodings, 0 missing, code pages on at startup: False".
- **Tests:** `TextEncodingTests` (40): every listed encoding exists; 25 round trips against .NET's own encoders (Tamil ISCII, Cyrillic, Greek, Japanese, Chinese, Korean and others); counts for invalid UTF-8, a lone Shift-JIS byte, an odd UTF-16 byte and undefined one-byte values.
- **Probe note:** an incremental `dotnet publish` of TrimProbe can leave a stale deps file that hides a newly used framework file; publish it from clean (CI does).

### 58. Patch 29: marks kept with the tab, the question before closing, Excel resize, and fixes (16 Nov)
- **Base:** Reader main 814f755 (patch 28). One PR, a commit per step.
- **Confirmed by Arun on real hardware (his Windows PC, Reader main on patch 27 then patch 28):** a rectangle drawn on a PDF page at a zoom lands exactly under the pointer (the mark placement fix, M-27), and pinch zoom works well. Mac Test has verified M-27 at four zooms on all its runners.
- **The dead control Arun found (B-33):** on an Excel file the title bar's sheet arrows and number box moved the number and not the sheet. They call into the Excel view from outside it and nothing redrew the grid; the outline's sheet entries took the same path. **Fixed** (the view redraws when the sheet is changed from outside). Proof `tools/PixelProof/sheet-pager.js`.
- **Marks kept with the tab (D-186 Q3 B):** the Reader page held one set of marks and cleared it whenever the file on screen changed, so switching tabs lost unsaved marks. Marks and their undo history now belong to the tab (`ReaderTab.Marks`, an `ITabMarks`); they are still there after another tab, Home or Arrange. Memory only; they go when the tab closes.
- **The question before closing (D-190, option C part A):** closing a tab, the other tabs, all tabs or the app with unsaved marks shows each such file and asks Save / Save as / Discard / Cancel. Save writes into the file as Ctrl S does; a file that cannot be written offers only Save as. A Discard takes effect only when every file has an answer, so Cancel loses nothing. After "Save as new PDF" the marks count as saved until they change. Every close path goes through `TabsService` (`CloseGuard`), so none can miss the question.
- **Contract for hosts:** `IUnsavedWork` (Platform): `HasUnsavedWork` (cheap, any thread) and `ConfirmCloseAsync()` (any thread; true = close now). The kit registers it (`TabsUnsavedWork`). Before its window closes a host reads `HasUnsavedWork`; when true it holds the close, brings the window forward, awaits `ConfirmCloseAsync()`, and closes only on true. With nothing unsaved the close goes on at once, as before.
- **Windows host:** `MainWindow.OnClosing` (close button, Alt F4, the in-app close) and `App.OnSessionEnding` (sign-out, shutdown). **Not run on Windows here** (this machine cannot run WPF): it builds, and the same contract is exercised through the preview's stand-in; it needs Arun's check on his PC.
- **Excel resize (D-190, option A):** drag the far edge of a column letter or the bottom edge of a row number; press the edge twice to fit it (a column to its widest text, measured with the cells' own styles; a row to its tallest). Mouse, pen and finger (a finger gets a wider edge and does not scroll the sheet instead). Sizes are kept with the tab in memory (`ReaderTab.SheetSizes`), per file and sheet, and are never written to the file. A changed header carries a mark, and "File's own sizes" puts the sheet back. A hidden row or column stays hidden; a column cannot be dragged below 8 px; row heights do not re-flow when a column changes. A fit looks at the 60 cells of the column likeliest to be widest, merged cells left out as Excel does.
- **As sent, each its own commit:** Android's P-09 (AT-21: Bind all, Scatter, Export and Split name their folder through `IPathLabels`; hosts with the plain labels show the path as before) and Mac's M-24 (files opened together become tabs in the order they arrive: one run of the open loop at a time). Both reviewed and taken unchanged.
- **WT-18:** a workbook the library refuses for its size was called damaged. The library refuses an oversized part with a plain `InvalidDataException` (library item SH-L2, `docs/foundation/LIBRARY-ASK-SHEETS-SH-L2.md`; the same in Sheets 2.0.5). After such a refusal the Core reads the file's own zip table of contents with .NET's zip reader and words it "too large" when a declared size is beyond the library's limits. It never refuses a file itself.
- **WT-19, measured again (no code):** the relief for Excel and Word landed in patch 25; Web Test's figures (690 → 692 MB) are from a build before it. A 1,048,576-row workbook in the preview: 3,266 MB while open, 197 MB one second after the tab closed. A close that comes within 30 seconds of another relief on the same process waits for that gap, by design.
- **Found on the way:** `TabsService.OpenAsync` walked the tab list without its lock while another open could be adding to it; the overlapping-opens test failed once in about 23 runs. The failure's text was not captured, so the cause is read from the code; the lookup now uses the locked copy, and the test passed 25 runs in a row after.
- **Encoding picker, Core side:** see section 57 (it travels in this PR).
- **Proof:** `close-guard.js` 23 of 23; `excel-resize.js` 19 of 19 (a right-to-left sheet at 150 % and a finger included); `sheet-pager.js`; re-run: `excel-grid.js` 19 of 19, `mark-pointer.js` 9 of 9 (Chromium, WebKit, older-WebKit behaviour), `pinch-zoom.js` 11 of 11 and 8 of 8, `patch28.js` 13 of 13, `touch-markup.js` 9 of 9, `page-anchor.js` 4 of 4. `mark-pointer.js` now clears marks first, since marks outlive a page load in the preview.
- **Desktop screens against main:** 25 of 27 identical. Home at 1× is the known artefact. Library at 1× differs in 14 pixels by one colour level on the search box's corner; both renderings appear in earlier patches' runs on either side, so it is the renderer, not this patch.
- **Startup:** the first render's markup is the same length (20,462); one more method is compiled (1,461 → 1,462); times within noise over six alternating runs.
- **Windows behaviour changes:** unsaved marks survive a tab switch and a visit to Home or Arrange; closing with unsaved marks asks first; Excel's title-bar sheet arrows work; Excel columns and rows can be resized on screen; a workbook too large to open says so; the status line says "unsaved" only while marks are unsaved (not after Save as). With no marks and no resizing, screens are as before.

### 59. Patch 30: a blank page at the wrong instant, Find at a page's foot, the encoding choice remembered (16 Nov)
- **Base:** Reader main cc8134b (patch 29). One PR, a commit per step.
- **The test Mac saw fail once** (`MemoryAfterCloseTests.A_sheet_that_left_the_view_while_drawing_stops_and_the_next_page_starts`, an empty string instead of a page): a real fault in the shared Core, not the test. The render worker, on its way out, answered everything still waiting as for a closed document, and did so after releasing the lock that ends it. A page asked for in that instant (which had just started the next worker) got the empty answer: a blank page, rarely, on any host. Those left at close are now taken under that same lock. `A_page_asked_for_as_the_worker_goes_idle_is_drawn_not_answered_empty` makes the instant certain: an empty string before, the page after.
- **Encoding picker, Core part (D-191):** `TextEncodings.FirstChoices` (UTF-8, Windows-1252, UTF-16 LE, UTF-16 BE; Automatic is no code page) and `NameOf`; `RecentFilesService.TextEncodingFor` / `SetTextEncodingAsync` remember the choice with the recent entry (this machine only, never in the file, Automatic forgets it, gone when the file leaves Recents; opening the file again keeps it; Recents saved before this still load). Text, Markdown and HTML all read through `TextViewService.Load(path, codePage)`. The Windows chat builds the Ui on top.
- **Web portal UI, as sent:** the greyed "Sign with certificate" says "soon" (the follow-up patch 28 missed); the hidden-matches line in Excel sits under the sheet (D-192, U-20 a; placed by hand, the Excel resize had moved the lines around it).
- **Mobile UI hooks 12:** H-25 as sent (a two-finger pinch in Mark leaves no mark; before, a pinch with Text left a text box). H-26 as sent plus one addition (on a snapping page taller than the view, a match below the first screenful keeps its own place; that case did not arise in the runs here, where zooming turns snapping off). H-26 is not only touch: on the desktop, page at a time, a match 91 % down its page was off screen in 4 of 6 steps before, none after (`find-at-page-foot.js`, fixture `tools/PixelProof/fixtures/foot.pdf`).
- **Records:** `SKIPPED-TESTS.md` (the six, each with its library item), `CODEPAGES-MEASUREMENT.md`.
- **Read from the code, nothing changed:** other unsaved work lost without a question (Protect's redaction areas, bookmark edits, Arrange's desks); M-26 (Mac's own print path; its latest fix is newer than Mac Test's last run); F-3 (options sent).
- **Proof:** both solutions 0 warnings; 597 tests pass, 6 skipped; trimmed probe 57 of 57 and 38 encodings; desktop screens against main 26 of 27 identical (Home at 1× the known artefact); close-guard 23 of 23, excel-resize 19 of 19, excel-grid 19 of 19, patch28 13 of 13, mark-pointer 9 of 9, pinch 11 and 8, touch-markup 11 of 11 (two new), page-anchor 4 of 4.
- **Windows behaviour changes:** Find lands on the page of a match at a page's foot; the hidden-matches line in Excel is under the sheet; no blank page at the worker's idle instant. Nothing else visible until the encoding Ui lands.
- **Not in this patch:** `global.json` to workload set 10.0.401 (D-191), which waits for Android's green build and run on that set.

### 60. Patch 31: the sheet pager's second cause, the first key in a new text box, the close card's keyboard (16 Nov)
- **Base:** Reader main fc54ece (patch 30). One PR, a commit per step.
- **B-33, second cause (Linux Test, sign-off b0e5608):** the sheet arrows and number box were still dead on Linux after patch 29. Reproduced in the preview with two Excel files open: going from one to the other kept the same viewer component and only changed its file; the Reader had just cleared its reference to the viewer for the new tab, and that reference is only set when a viewer is created, so it stayed empty. The pager, the number box and the outline did nothing from then on (Word and text tabs the same). **Fix:** each viewer is keyed by its tab, and the reference is dropped only for a tab that has no viewer. Patch 29's fix was a real first cause (the grid was not redrawn) but its proof had one Excel tab open, so it could not see this. Proof `sheet-pager-two.js`. Whether this is all of what Linux saw needs Linux Test's re-run (it had four tabs open; a single file opened from the command line could not be made to fail here, with slow storage or without).
- **Seen on the way, not changed:** coming back to an Excel tab shows its first sheet again, not the sheet that was showing.
- **AT-10 reopened (Android Test round 12, tablet):** the first key typed into a new Mark text box was lost. After a finger lifts, the browser sends the tap's mouse events, and the mouse-down's own action moved the focus from the unseen field that holds the caret to the page area, until the box arrived some tens of milliseconds later; keys in that gap went nowhere. **Fix:** that focus move is stopped while the caret is held, and the field takes the focus back if it leaves another way. Reproduced and proved in Chromium's touch emulation, tablet and phone layouts, keys 0, 15 and 40 ms after the tap: 4 of 30 boxes whole before, 30 of 30 after (`first-key.js`). The gap existed before patch 29 on both layouts here; why it began to show on the tablet at patch 29 is not known. Not run on an Android device: Android Test's check decides.
- **Android's question:** an empty text box is not unsaved work, by intent: a save writes nothing for it, so there is nothing to lose.
- **Web portal UI, as sent:** the ask-before-closing card keeps the keyboard inside it (Tab and Shift Tab go round its buttons; before, they reached the page behind, where Esc no longer cancelled). A typed catch replaces the bare one.
- **Touch sizes:** the close card's buttons are 44 px on the tablet (AT-26) and "File's own sizes" is 44 px on phone and tablet (AT-25). Set in the rules, not looked at on those layouts here. AT-28 (Export card, Merge page) is Mobile UI's touch-size rule.
- **Workflows:** `platform-build.yml` takes the runner as an input, so a Mac Catalyst build passes `xcode-27`; the description and the note in `platforms.yml` now say so. Nothing else needs changing: the jobs here build no Mac Catalyst code. `global.json` stays at workload set 10.0.403 (Android answered no to 10.0.401).
- **Proof:** both solutions 0 warnings; 597 tests pass, 6 skipped; trimmed probe 57 of 57; desktop screens against main 26 of 27 identical (Home differs by the clock's minute); close-guard 24 of 24 (one new), excel-resize 19 of 19, excel-grid 19 of 19, patch28 13 of 13, mark-pointer 9 of 9, pinch 11 and 8, touch-markup 11 of 11, page-anchor 4 of 4, find-at-page-foot 0 of 6 off screen.
- **Windows behaviour changes:** with two Excel (or Word, or text) files open, the title bar pager and the outline keep working after switching between them; Tab stays inside the close question.

### 61. Patch 32: the rest of the unsaved work asks before it is lost, and the Find bar no longer covers a match (16 Nov)
- **Base:** Reader main 24b2bac (patch 31 and the encoding picker's Ui). One PR, a commit per step.
- **Arrange at app close (D-194):** closing the app (and signing out, on the portal) with desks that changed since the last save, import, bind or combine asks once: Save session / Discard / Cancel. `BenchService` keeps a signature of each desk as last kept and compares; an untouched Arrange never asks. Arrange is asked before the files, so cancelling there loses nothing already answered.
- **The portal's card (D-194):** where a host cannot write into the file it was given (`PlatformCapabilities.SaveInPlace` false, which Web already sets) the marks question offers Save as / Discard / Cancel only. `IUnsavedWork.ConfirmCloseAsync()` is the one call for a window close and for Sign out; `IUnsavedWork.Changed` tells a host when unsaved work appears or goes (Linux's hold on sign-out and shutdown).
- **Bookmarks and Protect kept with the tab and asked on close (D-195, B and A):** bookmark edits and Protect's redaction areas (drawn areas, found matches and their ticks, the search word) now stay with the file while it is open: going to another tab, Home or Arrange and coming back keeps them (before, both were dropped without a word). Closing the tab or the app asks: bookmarks, Save bookmarks / Discard / Cancel; redaction areas, Discard / Cancel only (the redacted copy is made in Protect, so Cancel takes the user back there), with Cancel the button in focus. A file opened in Protect that has no tab is asked about at app close the same way. One tab with several kinds is asked about each in turn; a Cancel on a later one discards nothing answered earlier.
- **F-3 (D-195):** the current Find match no longer comes to rest under the Find bar. Where the view scrolls freely it stops higher by the overlap; page at a time (and at the very top of a file) the bar moves to the bottom of the page area for that match and returns for the next. `find-under-bar.js`, fixture `top.pdf`: before, 8 of 16 steps covered on the desktop page at a time, 4 of 16 zoomed, 12 of 16 on the phone; after, none on desktop, tablet or phone.
- **Found on the way, in Protect on main too:** drawing one redaction area with the mouse selected the page text under it, and the next press then began the browser's own drag of that selection: no area was added. Ten areas drawn one after another kept 1 or 9 on main; 10 of 10 now (`protect-draw.js`). The drawing layer no longer selects (a style rule, Protect only).
- **Mac minimum macOS 14 / Mac Catalyst 17.0 (D-195):** no shared project file, props file or workflow states a Mac minimum (only the Windows host states a minimum, its own), so nothing here changed; it is the Mac host's project to state.
- **Proof:** both solutions 0 warnings; 606 tests pass, 6 skipped; trimmed probe 57 of 57 and 38 encodings, code pages off at startup, the same 17 trim notes; desktop screens against main 25 of 27 identical (Home differs by the clock, Library at 1× is the known 14-pixel renderer artefact); close-guard 24 of 24, close-guard-arrange 16 of 16 desktop and 4 of 4 web, close-guard-work 18 of 18, excel-resize 19 of 19, excel-grid 19 of 19, patch28 13 of 13, mark-pointer 9 of 9, pinch 11 and 8, touch-markup and page-anchor 15 of 15, first-key whole at every gap, find-at-page-foot 0 of 6 off screen, sheet-pager-two, encoding-picker 17 of 17.
- **Windows behaviour changes:** closing the window with changed Arrange desks, unsaved bookmark edits or redaction areas asks first; bookmark edits and redaction areas survive a tab switch and a visit to Home or Arrange; a Find match under the Find bar is scrolled clear, or the bar steps to the bottom; several redaction areas can be drawn in a row with the mouse. With none of those in play, screens are as before.
- **Not run here:** the Windows window-close wiring on Windows itself (Arun's check); the Find bar's bottom place on a real phone.

### 62. Patch 33: library holds until the patched libraries (D-198), Mobile UI H-27 to H-29, M-29 and AT-29 (18 Nov)
- **Base:** Reader main 6c33eab (patch 32). One PR, a commit per step. Everything held is listed in one place, `Core/Documents/LibraryHolds.cs` (and `PageOperationCheck`), so Phase 2 can undo it with one search.
- **Redaction is hidden (D-198).** The library chat found that on Pdf 3.32.0 a redacted copy can keep the text it should remove while the library's own check says it is clean (RED-16/17/18). In Protect, the rail shows one greyed "Redaction" whose reason reads "Redaction comes back with the next update." on hover and on a tap. "Redact box" and "Find & redact" stay in Ctrl K (and the Mac menu, the phone strip) greyed with the same reason, and the R key does nothing. Arrange's "Send to Redact" is gone. The redaction page itself, reached only by an old link, says when it comes back and opens nothing. Stamp, watermark, flatten, password and signing are in Protect as before.
- **Signature check: no verdict (D-198).** On 3.32.0 a signature can come back valid while the page shows what an attacker added (SIG-12). Until 3.35.1 every signature shows what it states (signer, time, reason, place, issuer, what it covers) and "Not checked", in the neutral colour: "Signed by A. Shiva · 18 Nov 2026 · not checked in this version". No green "Valid", no "changed after signing", no "not valid". No trust store is built. `SignatureCheckOptions.CheckTrust` turns the verdict back on; the tests use it so that code stays proven.
- **Page operations ask first, on every file (D-198).** Every operation that makes a new file from pages: Arrange's Bind desk, Bind all, Combine, Lift, Scatter, Impose and Export, Open in Reader from a desk, Merge, Split and Extract. They drop bookmarks, form fields, links to places in the file, page labels, language and tags (OPS-03), and can show a hidden layer (OPS-02). A card names, per file, which of these that file holds ("The new file will not have the bookmarks, page labels and the document's language of rich.pdf."). It adds a line when a file has layers. Continue goes on; Cancel and Esc stop with nothing written; Cancel is where the keyboard starts. A file agreed to is not asked about again while the app runs.
- **Excel conditional formats are not evaluated (D-200), for every file,** until the Sheets release that fixes SEC-08 and SEC-10 is taken: no `EvaluateConditionalFormats` call. Cell values and their own formatting are as before; data bars, icons and rule colours are not drawn. A sheet that has rules says "Conditional colours return with the next update" in the bar under it, beside the sheet tabs, with a tooltip saying the values are shown. **One difference in shown text:** a rule can also switch a cell's number format; such a cell now shows its own format (the test file's "CF: 7.000" shows "7.00", the cell's own format with the same value). Rare, and reported to Arun. `LibraryHolds.ConditionalFormatsHeld` is the switch. Tests and `excel-grid.js` check the held behaviour; the bar-and-icon checks (E-13) and "CF: 7.000" return with the update.
- **Mobile UI H-27 to H-29** (`mobile-ui-hooks-14.patch`, applied as sent): a pinch from an Excel edge zooms and resizes nothing (H-27); by finger an edge is taken after a 350 ms rest, a finger that moves at once scrolls (H-28, D-193); the Export and Press cards get class names, with desktop unchanged (H-29). `excel-resize.js` now rests the finger before its finger drag.
- **M-29 (Mac, macOS 15):** not an app fault as far as can be seen here. In WebKit 18.0, the engine of macOS 15, fetched for testing only, `excel-resize.js` passes all 19 checks: a column drag moves 70 px at 100 %, and on the right-to-left sheet at 150 % a 60 px drag widens the column 60 px on screen. Its one first failure was the proof's own: on that engine, positions under CSS zoom must be read the way the app reads them. The proof now does so. Mac Test's harness guesses the edge as "halfway between the two letters' frames, plus 4 px". That lands on the edge only when the two columns are the same width and the letter frames are the same on both macOS versions; the mouse's reach is 5 px. Asked of Mac Test: take the edge from the header cell's frame, and check for the resize cursor before dragging.
- **AT-29 (Android, phone):** not reproduced. Two swipes, then turning the phone after 0, 100, 300 and 700 ms, warm and right after opening: the page is kept every time (3 to 3; mid-move 2 then 3). Android Test's own R14 did not reproduce it either. Nothing changed; on watch.
- **Proof:** both solutions 0 warnings; 608 tests pass, 6 skipped. Trimmed probe: 57 of 57 services, 38 encodings, code pages off at startup, same 17 trim notes. Desktop screens against main: only Protect differs (the redaction page, and the Protect rail, at every scale), the rest identical. `library-holds.js` 13 of 13 (new); close-guard 24, close-guard-arrange 16 and 4, close-guard-work 7 (its redaction half skipped while redaction is hidden), excel-resize 19 (Chromium; WebKit 18 19), excel-grid 19, patch28 13, mark-pointer 9, pinch 11 and 8, touch-markup and page-anchor 15, first-key whole at every gap, find-at-page-foot 0 of 6 off screen, find-under-bar 0 of 16 covered, sheet-pager-two, encoding-picker 17.
- **Windows behaviour changes:** redaction cannot be used; Protect shows a greyed "Redaction" with "Redaction comes back with the next update."; the Signatures card and the strip over the page say "Not checked" and give no verdict; every page operation asks first and names what each file will lose. With none of those in play, screens are as before.
- **Not run here:** WebKit on macOS 15 itself (M-29 needs Mac Test's run); a real phone turn for AT-29.

### 63. Patch 34: Arrange kept for the next start (D-203), AT-24, B-36/AT-30, M-29, Web portal UI (18 Nov)
- **Base:** Reader main dab96c1 (patch 33 and PR 26, the Windows chat's picker follow-up). One PR, a commit per step.
- **Arrange at app close (D-203, amends D-195 B and D-194).** The close card asks only when Arrange was used in this run and its desks differ from what is kept: "Keep what you arranged? 1 desk in Arrange has changed. Save keeps your desks for the next time the app starts. Discard clears them." **Save** opens no file dialog: the desks go into the app's own data folder (`arrange-kept.json`, written to a temporary name and then put in place). **Discard** clears what is kept; **Cancel** keeps the app open. The desks come back the first time Arrange is opened (or sent a file) in the next run, never at startup, so starting costs nothing; files that moved are reported as opening a session reports them. An Arrange emptied by hand is quietly kept empty. Binding or exporting a desk, or saving or opening a session file, no longer counts as "kept": the question is about the next start. Reset clears the kept desks too, and its card now says so ("…here and the next time the app starts"). Save session stays inside Arrange as the deliberate export. Portal: the same, kept in the person's session folder, so desks survive a reload and end with the session.
- **AT-24 (phone Find on the wrong page).** Not a page-numbering fault: a match's page always came from the document's page number. In page-at-a-time each page box has `min-height: 100%`, which replaces the flex "at least its content" minimum, so where a page fitted to the width is taller than the view (the phone with the keyboard up, any phone on its side) every box shrank to the view's height and each page ran over the next. Find's highlight at the foot of page 3 was drawn over page 4, and the desk snapped there. Fixed with `flex-shrink: 0` on the page box (Reader.razor.css); the jump also stays inside the match's page when the page is taller than the view, waits for the page to be drawn, and keeps the match's place (not its page's top) while pages around it are drawn. `find-short-screen.js` with Android Test's own file (`fixtures/find-page3-foot.pdf`): 5 of 5 on the phone at 520 and 915 px high and the tablet at 700 and 1280; before, on a 520 px phone, 2 of 5 on page 3 with the match off screen and 3 of 5 on page 4.
- **B-36, AT-30 (redaction held).** Protect's "Save redacted copy" is greyed with "Redaction comes back with the next update." (it was shown and enabled). The greyed "Redaction" and "Save redacted copy" answer a tap or a click with that line. On touch shells every greyed rail tool now answers a tap with its reason, and so do the phone strip's greyed tools ("Box: Redaction comes back with the next update."); desktop is unchanged, its tooltips as before.
- **M-29 (Excel column edge on the Mac).** Mac Test's log found it: on macOS 15 Intel (and once on 26) Mac Catalyst hands WebKit the mouse drag as a `touch` pointer, so since D-193 it had to rest 350 ms first. The Excel resize now treats every pointer as a mouse where the host has no touch screen (`IPlatformInfo.Input` without `Touch`: the Mac, Linux, the portal on a desktop browser). Touch hosts keep the finger rule. `excel-resize.js` checks it: 19 of 19 (Chromium), 18 of 18 plus one skipped in WebKit 18 (it has no touch input). For the Mac chat, optional: `UIApplicationSupportsIndirectInputEvents` in Info.plist would make Catalyst report the trackpad and mouse as such everywhere.
- **Web portal UI:** `web-ui-close-card-phone-labels.patch` (the phone close card's buttons sized to their labels, one line) and `web-ui-encoding-rows-finger-size.patch` (44 px encoding rows on touch), applied as sent.
- **Proof:** both solutions 0 warnings; 609 tests pass, 6 skipped. Trimmed probe: 57 of 57 services, 38 encodings, code pages off at startup, the same 17 trim notes. Desktop screens against main: Protect's rail differs (Save redacted copy greyed), Home by the clock; the rest identical. close-guard-arrange 17 of 17 desktop and 4 of 4 web, arrange-comes-back 8 of 8 (new: kept desks come back on the next start, not asked about; after Reset nothing comes back), find-short-screen 4 of 4 (new), library-holds 13, close-guard 24, close-guard-work 7, excel-resize 19, excel-grid 19, patch28 13, mark-pointer 9, pinch 11 and 8, touch-markup and page-anchor 15, first-key whole at every gap, find-at-page-foot 0 of 6 off screen, find-under-bar 0 of 16 covered, sheet-pager-two, encoding-picker 22.
- **Windows behaviour changes:** closing with changed desks asks "Keep what you arranged?" with Save / Discard / Cancel, and Save opens no dialog; the desks come back when Arrange is next opened; binding or saving a session no longer stops the question; Reset clears the kept desks; "Save redacted copy" is greyed with its reason; a Find match at a page's foot on a page taller than the view lands on its own page.

### 64. Patch 35: save safety, unlocked files in every tool, the Windows test package's findings (25 Nov)
- **Base:** Reader main 0d3c639 (PR 28, Windows host fixes and the tab strip in the shared Ui). One PR, a commit per group, in the coordinator's order: data safety first, then BUG-19, then the rest.
- **Save safety (D-207, D-210).** Same lock in, same lock out. `SourceLock.Plan` decides what a save into a locked file needs. Opened with the owner password, the Reader locks the file again as it came (RC4 files are written as AES-128). Opened with the open password alone, a save into the file is refused with a card that asks for the owner password, or offers Save as. Before any save onto the source, `SourceGuard` checks the file is still the one that was opened (size, time and SHA-256 of the bytes taken at open). A moved, deleted or changed file is never written over silently (BUG-23, BUG-24, BUG-26, MK30). A save onto the source goes to a temporary "~name.xxxx.chuvadi-tmp" first and is then moved into place (SF12, SF13). Watermark, header/footer and flatten work from memory, with no scratch files. Tests: SaveSafetyTests (10), with an RC4 restricted fixture made with qpdf.
- **Unlocked files in every tool (BUG-19, PR15).** The password given at open is kept in memory for the run (`PdfPasswords`), and every service opens through `PdfFiles`. A tool that makes a new file from a locked source says so rather than failing; that stays until Arun answers the locked-pages question. Press keeps the lock and uses the library's `CompressToTarget`, and it says when nothing shrank (PS09, PS10). Protect refuses to re-lock without the change permission. Tests: UnlockedToolsTests (5).
- **Group 3:**
  - Files open with shared read, so one open in another app still opens (FileShare). The tools' PDF opens (`PdfFiles`, with Library, Protect and Windows printing) go through the same shared stream: the library's own path open lets only other readers in, which Windows CI caught on the first PR run.
  - A failed open's message has a Close.
  - Markdown stops at a nesting depth of 64 and says so.
  - Tabs that were opening when the app crashed are held at the next start and offered, not reopened (HO33).
  - Links out of a file ask first (BUG-01).
  - Repair works in memory.
  - Merge lists only PDFs (MG02).
  - Merged Word cells show as merged (VW01).
  - Excel hidden rows, columns and sheets stay hidden, with one switch in the View card and on the View rail to show them greyed (D-214).
  - mobile-ui-hooks-17 applied.
- **M-29 and ST15.** The Excel column drag follows either pointer of Catalyst's pair on macOS 15 Intel. Below 760 px the side bar floats and closes after a pick (D-214).
- **Text the file can't hold is refused, not garbled (D-210 Q2, BUG-11, BUG-18).** Stamps, watermarks, headers, footers, flatten and page numbers name the letters the standard fonts can't hold. D-215 wording ("language", "Read this file as…"). Saving keeps the document info (BUG-03). UTF-16 text without a byte-order mark is read as UTF-16 (VW25).
- **Group 6.** Desk images are checked before they're taken (CR70, CR71). No scratch PDFs are left behind (SC14). Properties draws its answer (RD51).
- **HO16.** A tab opens at its page on first show and keeps its place after Home.
- **PR21.** A file signed by another tool is countersigned and keeps its signature. The library names the new field "Signature{n}" whatever is asked, so the check takes the newest signature. Proved with the Windows test's F08 and S01 (CountersignOtherToolTests).
- **RD47, RD35.** To desk > New desk keeps its page when the kept desks come back. Save bookmarks on a desk's working copy asks where to save.
- **BUG-02, BUG-10.** Keys typed while a field opens land in it: Ctrl K, Ctrl B and the bookmark rename. Text already selected is typed over.
- **BUG-05, ST19.** The Shortcuts page matches the wired keys.
- **UI30, UI31.** Errors and action messages fade after 15 s and successes after 6 s; at most three show at once. Esc or a tab switch closes Press.
- **BUG-20 (memory on a long scroll).** A PDF tab kept every page it had ever drawn. It now keeps the 24 nearest the view (and at most 48 M characters of text) and frees the far pages' images. On F02 (500 pages), scrolled end to end: 24 drawings kept, app memory 171 → 249 MB and flat, 184 MB after close. Before: 264 drawings and 305 MB. Proof: memory-long-scroll.js; test: DrawnPagesKeptTests.
- **Proof:**
  - Both solutions build with 0 warnings. 641 tests pass, 6 skipped.
  - Trimmed probe: 57 of 57 services, the same 17 trim notes.
  - Desktop screens against main: 27 of 27 identical. A first run showed Home at 1x and 1.5x differing by the clock; a rerun was identical.
  - Browser proofs: close-guard 24, close-guard-work 7 plus 1 skipped, library-holds 13, excel-grid 20, arrange 25, encoding-picker 22, find-short-screen 4, type-ahead 5 (new), narrow-sidebar 7 (new), shelf-lazy (new), memory-long-scroll (new), first-key whole at every gap.
- **Windows behaviour changes:**
  - A save into a file opened with only its open password asks for the owner password or offers Save as.
  - A file changed or moved since it was opened is not saved over without asking.
  - Locked files work in every tool once unlocked.
  - Letters a stamp can't hold are named and refused.
  - Hidden Excel parts stay hidden, with a switch to show them.
  - Links out ask first.
  - Tabs held after a crash are offered at the next start.
  - Messages fade, and at most three show.
  - Typed keys land in a field as it opens.
- **Linux behaviour changes:** the same, plus the narrow-window side bar (below 760 px).
- **Open, with Arun:**
  - New files made from locked pages: the tools stop for now. Recommended: the same open password and permissions as the source.
  - Tamil page numbers: 3.32.0's DrawTextBlock refuses LiPi, so they are refused for now (D-217).
  - AR18: no change.
- **With the Windows chat:** BUG-25 (repeat on this build and record WebView2's memory) and AR51 (the Save session dialog).
- **Not reproduced:** UI32. Home's 520 MB at idle on Windows is WebView2's own, not the app's.
- **For the library:** PdfCounterSigner ignores SignatureFieldName; document dates can't be written back (BUG-03); DrawTextBlock has no LiPi.

### 65. Patch 35 top-up: locked pages keep their lock, two page numbers ask first (D-223, 30 Nov)
- **Base:** the patch 35 branch (PR 29). D-223 (1) and (3); (2) needs no change (page numbers refuse Tamil until 3.36, as built).
- **A new file from a locked file's pages keeps its lock (D-223 (1), replaces D-207's stop).**
  - **Which tools:** Merge, Split and extract, flatten, and everything Arrange writes (Bind, Bind all, Combine, Lift, Scatter, N-up and booklet, Export to PDF, Open in Reader).
  - **What the new file gets:** the source's open password and permissions (`NewFileLock`, through `SourceLock.Plan` with the passwords given in this run). Its permissions password is the source's when that was given; otherwise it gets a new one that no one holds, as Save as does (D-210).
  - **Unlocked sources** add no lock.
  - **Sources locked in different ways:** the person is asked "Which lock should the new file have?", with one option per lock, named by its files ("The lock of b.pdf") and with a line saying what it allows ("Opens with its password; no printing, copying, changes."). This is asked at the moment page operations already ask (D-198), every time, since the answer is for that operation. Cancel or Esc writes nothing.
  - **Nothing decrypted reaches the disk:** a desk's working files are written with the lock too, and their passwords are kept in memory so the next step can open them.
  - **Desk working copy in the Reader:** it opens without asking, with the open password only. The permissions password goes with it only when the source's was given, so a copy never allows more than its source.
  - **A desk that takes a locked file's pages unchanged** can hand back the source's own bytes; they are re-locked with the source's password.
- **Two page numbers ask before Bind (D-223 (3), AR18).**
  - **When it asks:** a desk has page numbering on and a footer slot showing `{page}`. Every Bind of that desk (Bind, Bind all, Combine, Lift, Open in Reader, N-up and booklet, Export to PDF) asks "Two page numbers on each page".
  - **The answers:**
    - **Both:** as set.
    - **Page numbering only:** the footer slot that shows the page number is left out, and the rest of the footer stays. The option names the slot's text.
    - **Footer only:** page numbering is left out.
  - **For that file only:** the desk keeps its settings, so the next Bind asks again. Scatter and Export to images stamp no numbers and don't ask.
- **The question card:** one card for a question with one answer to pick (`ShellService.AskChoiceAsync`, `ChoiceQuestion`). It looks like the close question: each option is a full-width button with its line under it, the keyboard starts on Cancel, Tab stays inside and Esc cancels.
- **Tests:**
  - NewFileLockTests (7): Merge keeps the lock and permissions password; Split with only the open password keeps the lock with a new permissions password; flatten keeps it; different locks write nothing until one is chosen; the same open password and permissions count as one lock; the shell asks, and Cancel stops; a desk working copy is locked, and its tab gets only the open password.
  - TwoPageNumbersTests (2).
  - UnlockedToolsTests drops the old stop.
- **Proof:**
  - Both solutions build with 0 warnings. 649 tests pass, 6 skipped.
  - Trimmed probe: 57 of 57 services, the same 17 trim notes.
  - `new-file-lock.js` 18 of 18 (new), with qpdf making the locked files and qpdf and pdftotext checking the written ones. The combined file opens with the chosen lock's password, not the other's, and keeps "no printing". Footer only gives "Pg 1" and no "NUM-1"; Page numbering only gives "NUM-1" and "Kept", and no "Pg 1".
  - The preview gets two test-only hooks: `/__preview/password` and `/__preview/desk-numbers`.
- **Windows and Linux behaviour changes:**
  - Locked sources now give locked results instead of stopping.
  - The lock question appears when sources differ.
  - Bind asks about two page numbers.
- **Found on the way, for the library:**
  1. `HeaderFooter.Apply` drops a page's own fonts when its resources hold the font list by reference (`/Font 1 0 R`). The page then shows only the band, and its text is gone. This is on main as well, in the Reader's header/footer (when no watermark runs first) and in Arrange's desk footer. The test fixtures doc-4p and doc-12p are laid out this way.
  2. A lock with printing off but the high-quality print bit on (/P bit 3 clear, bit 12 set) reads back as "everything allowed", so writing it again would allow printing. A lock made the usual way (both bits clear) reads correctly.

### 66. Patch 36: the patch 35 re-test bugs, D-225, WT-32, Web UI's diffs (D-206, AR51, D-227), Android's P-10 and P-11 (1 Dec)
- **Base:** Reader main 4ffd755 (patch 35 merged with the D-223 top-up). The work branch matched it file for file, so there was nothing to bring in.
- **B-38 (S2, Linux Test). Mark's permissions-password field couldn't be typed into.**
  - **Cause:** when Mark on a file that forbids changes stopped to ask, it cleared the page's own Mark flag but left the shell's mode at Mark. The next render brought Mark back, the check asked again, and the field was emptied with every key.
  - **Fix:** Mark is now left through the shell's mode (`LeaveMark`). The right password turns Mark on the same way.
- **B-39 (S3). Save as's note about the new permissions password wasn't seen.** The Marks card that carries a save's result was hidden behind a selected mark's card, and the note was tacked onto the 11 px status line. Now a save clears the selection (as a refused save already did, MK30), and the note has its own line in body type, in the Marks card and in the stamp card.
- **B-40 (S3). The Excel sheet pager walked into a hidden sheet (D-214).**
  - **Fix:** the title bar's ‹ ›, the number box, a swipe and the outline skip hidden sheets in the direction they were going. With no shown sheet that way, the view stays where it is.
  - **Also fixed:** the outline lists only the shown sheets, and the counter names the sheet in view when the first sheet is hidden.
  - **The number box:** it is bound both ways, so a number the view can't go to (a hidden sheet, a page past the end, a word) is replaced by the one in view, on every viewer.
- **AT-33 (S2, Android Test). A save refused for Tamil or emoji left a new file behind.** Android's save picker makes the file as soon as a name is picked, and the refusal came after. Now the text is checked before any picker opens (`StampService.TextNotHeld`, the same checks the writers make): Mark's Save as, the stamp's Save as, and every Arrange save that stamps (Bind, Bind all, Combine, Lift, Open in Reader, N-up and booklet, Export to PDF). The refusal shows where the save's result would.
- **Web UI, platform/web-ui 0365031:**
  - D-206: on the portal, Arrange's question at Sign out offers Save session… as a download, because the desks go with the session. Desktop and Android keep D-203.
  - AR51: Arrange's Session… menu sat under its own click-catcher (`.pop.bench-sessionpop { z-index: 81; }`). The Windows chat found the same line.
  - PortalWordingTests (+5).
- **Android P-10 (D-205), rewritten on patch 35:** Back while a question is on screen is Cancel, as Escape is. That covers the close question, the page-operation question and D-223's choice question. It is consumed even while a save runs.
- **D-225 (1): headers and footers are held, as D-198 holds redaction.**
  - **Why:** chuvadi-pdf 3.32.0's `HeaderFooter.Apply` drops a page's own fonts when the page keeps its font list by reference (`/Font 1 0 R`), so the page's text disappears.
  - **What changes:** `LibraryHolds.HeaderFooterHeld`. Nothing writes a header or footer. Protect's stamp card shows "Headers and footers come back with the next update" in place of its fields. Arrange's Header / footer buttons are greyed and still answer a press with the reason (D-187), and the preview draws none.
  - **Already set:** a header or footer set on a desk or tab is kept there, left out of what is saved, and said ("The header and footer were left out…"). AR18's question isn't asked while held. Watermarks and page numbers work as before.
  - **Tests:** four header/footer tests skip with the reason and come back with the library fix. HeaderFooterHeldTests proves the hold: the page's text and the numbers are written, and no footer.
- **D-225 (2): page operations on a file whose permissions forbid assembling pages ask for its permissions password first (as Mark does, D-207).** This covers merge, split and extract, and Arrange.
  - **The ask:** a password card is the first question; a wrong password asks again, and Cancel stops.
  - **Core enforces it too:** `NewFileLock.For` throws `AssembleNeedsOwnerException` and writes nothing. Flatten doesn't assemble pages and doesn't ask.
  - **The new file:** it keeps the same permissions (D-223).
- **WT-32: the lock checks come before D-198's question.** A file still locked with an open password nobody gave stops the operation at once, with "…is locked with a password. Open and unlock it first, then try again."
- **D-227 (Web UI 2e84c27):** the phone's Arrange gets Open session… in its ⋮ sheet.
- **Android P-11 (platform/android 812d645), AT-34: a refused save writes nothing, not even the working copy.**
  - **Why:** on Android the tab works on a copy, so SourceGuard can't see the person's document. The three saves into the opened file used to replace the working copy before the host refused.
  - **Fix:** `IFileWriteBack.CheckSourceAsync` has a do-nothing default, so desktop, Mac and Web are unchanged. `CheckSourceOrThrowAsync` is called right after `TabSave.Prepare(…, intoSource: true)` and before anything is written: Save with marks, the stamp into the file, and Save bookmarks into the file. These are the only saves that write over the opened file.
  - **Tests:** WriteBackCheckTests (5).
- **Fixed on the way:** B-39's note had first reused the existing `.fc-note` class and would have restyled the 9 notes that use it. It has its own class now (`.fc-savenote`), and `.fc-note` is as it was.
- **Tests:** Patch36FixesTests (AT-33), HeaderFooterHeldTests, and NewFileLockTests (+4 for D-225 (2) and WT-32). Browser proofs: `locked-mark.js` (new, B-38 and B-39), with qpdf making a file that forbids changes and one that allows them; `excel-grid.js` with three B-40 checks; `new-file-lock.js` now shows the hold and D-225 (2).
- **Proof:**
  - Both solutions build with 0 warnings. 661 tests pass, 10 skipped.
  - Trimmed probe: 57 of 57 services, the same 17 trim notes.
  - Browser proofs: locked-mark 12, excel-grid 23, new-file-lock 24, close-guard 24, close-guard-work 7 plus 1 skipped, library-holds 14, Arrange close 25, find-short-screen 4. All pass.
  - Desktop screens against main: Arrange differs only by the greyed Footer button (intended), Home by its clock, and Library by a 14 px flicker seen before. The rest are identical.
- **Windows and Linux behaviour changes:** B-38, B-39, B-40, AT-33, AR51, D-225 (1) and (2), and WT-32 as above.
- **Android:** P-10, P-11, AT-33 and D-227 change behaviour.
- **Portal:** D-206 changes behaviour.

### 67. Patch 37: WT-34 (High, security) and D-230: a session file never opens a path on the portal (1 Dec)
- **Base:** Reader main 666d28f (patch 36 merged). Kept small on purpose, as Arun asked, so it can be opened and merged on its own.
- **WT-34 (Web Test 03a11c5).** On the portal, Arrange's Open session… reopened every PDF and picture its uploaded session file named by path. That included another person's upload and any PDF on the server, and Bind then gave a copy. "Source not found" against "restored" also told anyone whether a path existed.
- **The change (Platform contract, a new seam):**
  - **`ISessionSources`:** `TrustsPaths` and `PersonsFiles()`. The host kit registers `OwnSessionSources` (paths trusted), so Windows, macOS, Linux and Android are unchanged: their session files name the person's own files on their own device.
  - **Web registers its own:** `TrustsPaths = false`, and `PersonsFiles()` returns the person's uploads in this session, newest first.
- **Where paths aren't trusted (`BenchService`):**
  - **Opening:** a session file's path is only a key its pages point at, and is never opened. Each PDF is matched by its file name (the name only, compared case-insensitively) to the person's own files; each picture page the same way. The newest of that name wins.
  - **What isn't there:** it is skipped with "Upload X again to bring its pages back." (D-230). The answer is the same whether or not some server path exists.
  - **The session file written** (Save session…, and D-206's download at Sign out) carries no paths: each source is keyed "#index/name", the pages point at that key, and a picture keeps only its file name.
- **Tests:** SessionSourcesTests (6):
  - another person's upload named by path is never opened;
  - a server PDF isn't opened, and the answer is the same whether it exists or not;
  - the person's own upload of the same name brings the pages back;
  - pictures are matched the same way;
  - the downloaded file holds no server path and opens again;
  - on the person's own device, paths are trusted as before.
- **Proof:** both solutions build with 0 warnings. 667 tests pass, 10 skipped. Trimmed probe: 58 of 58 services (one more seam), the same 17 trim notes.
- **For Web (needed before the portal is fixed):** register `ISessionSources` with `TrustsPaths => false` and `PersonsFiles()` listing the person's own upload folder for this session, newest first. Nothing changes on desktop or Android.
- **Engine step 1 moves:** it was due 2 Dec. Patch 37 came first at Arun's word, so step 1 is now due 4 Dec. Its Windows host part will be pushed as soon as it is built, for the Windows chat and Arun to prove.

### 68. Ready for the patch after engine step 1: AT-39 and D-228 (1 Dec; not in patch 37)
- **AT-39 (S2, Android Test round 20): Bind with a Tamil Bates prefix wrote the file with no page numbers and said nothing.**
  - **Cause:** Arrange's numbering (and its footer) wrapped the writer in `catch { return bytes; }`, so the D-210 refusal was swallowed.
  - **Fix:** the refusal is now a `TextNotHeldException` (still an InvalidOperationException), and those catches let it through. Bind says the sentence and writes nothing.
  - **Also:** the AT-33 check before the picker already catches it on desktop; this covers every Bind path.
  - **Test:** NumbersNotHeldTests.
- **D-228 (platform/windows b6fab2a):** the visible signature box, taken as the Windows chat wrote it (Core `SignatureBox`, the signing service, the Reader's card and box), held behind `LibraryHolds.VisibleSignatureHeld` (true).
  - **Added here:** the box's text goes through the D-210 check, so a signer name or reason the standard fonts can't hold is refused, not garbled. A reason that isn't shown in the box isn't drawn, so it isn't refused.
  - **Tests:** SignatureBoxTests (10, one new).
  - **Proof:** signature-box-place.js on the Linux preview with `CHVD_SIGBOX=1` and a made-up certificate signs the copy with the box on page 2's "Signed:" line, with no page errors.
- **Proof on this tree:** 677 tests pass, 10 skipped, 0 warnings.
- **Browser proofs, all passing:** library-holds 14, close-guard 24, Arrange close 25, locked-mark 12, new-file-lock 23, close-guard-work 7.
- **Still to do for that patch:**
  - **AT-37:** not reproduced on Foundation's code in the tablet layout with touch (6 of 6 back on page 3). It first appeared with Mobile UI 6e1d634.
  - **AT-40:** needs a decision on Back, and the Android host's part.
  - **D-226:** raster thumbnails.

### 69. Engine step 1 (D-202, D-219), piece 1: the contract, the wire and the engine program (1 Dec)
- **Contract (Platform):**
  - `IParseEngineHost` (`HasEngine`, `StartAsync(EngineStart)`), `EngineStart(HeapLimitBytes, HardLimitBytes, Purpose)` and `IEngineProcess` (Input, Output, Errors, Exited, Kill).
  - `NoParseEngineHost` is the default (no engine: read in the app, as today), so nothing changes until a host registers its engine.
- **Wire (Core, `Engine/EngineWire.cs`):** the prototype's framing ([op][length][payload]), with one request and one answer in order.
  - JSON through generated code, so trimming keeps it.
  - A drawn page is a JSON head plus its images' bytes.
  - `PasswordNeededException` (the library's own can't be made outside it) and `EngineStoppedException`.
- **Engine side (Core, `Engine/EngineServer.cs`):** the app's own `ChuvadiPdfReader` moved as it is, holding documents by id.
  - It answers Open, Render (the SVG plus the bytes of every page image it points at), Focus, DropCache, Layers and Close.
  - Failures go back by kind (password with whether one was given, damaged, notfound, io, memory, failed), so the app says them as it does today.
  - The testing requests (deep recursion, allocation, spin, crash) are honoured only with `CHVD_ENGINE_TESTS=1`.
- **The engine program (`src/ChuvadiReader.Engine`):** framework-dependent, the same .NET and library files.
  - **Windows:** `SetErrorMode` and `WerSetFlags`, so there's no fault dialog or error-reporting round.
  - **Linux:** `PR_SET_PDEATHSIG`, plus a check that the app is still its parent.
  - Requests are served on a 16 MB thread.
- **Found and proved, the stack:** `DOTNET_DefaultStackSize` does nothing. The runtime's own name, found in libcoreclr, is `System.Threading.DefaultStackSize` (`DOTNET_Thread_DefaultStackSize`). It is now in the engine's runtimeconfig, so every thread the runtime makes, the thread pool's included (the reader draws on a pool worker), has 16 MB. Recursing 12 MB deep on a pool thread: 8 MB default, "Stack overflow"; with the setting, answered.
- **Proved, the heap:** with `DOTNET_GCHeapHardLimit` at 1 GB (D-219), a 1.5 GB allocation is refused as "memory", and the engine keeps answering.
- **Proved, the crash signal:** a real stack overflow ends the engine, and "Stack overflow." is on its stderr at once, the line the crash watch will act on.
- **Tests:** EngineServerTests (4).
  - A page drawn in the engine is the same SVG, character for character, as the app's own reader.
  - Failures come back by kind, and the engine keeps answering.
  - A locked file asks for its password and says whether one was given.
  - Testing requests are refused without the switch.
- **Proof:** both solutions (the engine added to both) build with 0 warnings. 682 tests pass, 10 skipped. Trim probe unchanged.
- **Next pieces:**
  - 2: the client (`IPdfReader` over the wire) and the Windows and Linux process hosts with the job object.
  - 3: time limits, the crash watch, restart and reopen, no loops, back-off.
  - 4: the bar on the tab.
  - 5: proofs (every existing proof pixel-identical, crash checks, startup unchanged).

### 70. Engine step 1, piece 2: the client and the Windows and Linux process host (1 Dec)
- **The kit's `IPdfReader` is now `EnginePdfReader`.** With the default host (no engine) it is the app's own reader, as before: nothing changes on Android, Mac or the portal. With an engine it opens files there and returns an `EngineSession`, the same `IPdfSession` to the Ui.
  - **Pages:** each page's images move into the app's own store under the tab's owner, and the page points at them there, so D-158's image address serves them as before. The 24 nearest pages are kept (BUG-20).
  - **Layers:** the person's layer changes are kept in the app and put back after a restart.
  - **Errors read as today:** a missing file, a damaged file (the library's public `PdfCorruptionException`), a read error, and a password needed or wrong (`PasswordNeededException`, carrying whether one was given). TabsService accepts it in piece 3.
- **`EngineConnection`: one request at a time, and the app keeps the clock** (open 30 s, a page 30 s, small requests 10 s).
  - **Crash watch:** it reads the engine's stderr. On "Stack overflow", "Fatal error", "Process terminated" or "Out of memory" it ends the engine at once and fails the request with `EngineStoppedException`, without waiting for the process to finish dying.
  - **Time limit:** past it, the engine is ended ("time").
  - **Memory:** a refusal under the heap cap is reported as "memory", and that engine stays.
  - **Restart:** the next request starts a new engine, and an open session opens its file again by itself. Warm start (E1): about a second after the reader is first made, in the background.
- **`ProcessParseEngineHost` (kit, used by Windows and Linux):**
  - **The program:** `ChuvadiReader.Engine(.exe)` beside the app, with `DOTNET_GCHeapHardLimit` at 1 GB (D-219) and the app's process id for the Linux death check.
  - **Windows:** every engine goes into one job object, with kill on job close, die on unhandled exception (no error-reporting round), and a per-process memory limit of 1.5 GB (D-219's hard cap).
  - **Switch:** `CHVD_NO_ENGINE=1` reads in the app as before, for before-and-after comparisons.
- **Windows host:** registers `ProcessParseEngineHost` and references the engine project, so the build copies `ChuvadiReader.Engine.exe`, its runtimeconfig (with the 16 MB stack) and deps beside the app. Linux's host (its own branch) needs the same two lines.
- **Fixed on the way:** ending the engine could be entered twice at once (the time-out path and Dispose). It now takes the process once.
- **Tests:** EngineClientTests (6), against the real engine program:
  - pages identical to the app's own;
  - no engine reads in the app;
  - errors read as today;
  - a real stack overflow is noticed at once (well inside the 5 s bound), the open file comes back by itself on the next engine, and it draws the same;
  - a runaway request ends at its limit, and the next works;
  - 1.5 GB is refused under the 1 GB cap, and the same engine stays.
- **Proof:** both solutions build with 0 warnings. 688 tests pass, 10 skipped (Hosting four runs in a row clean). Trimmed probe 59 of 59 services (the engine host seam), the same 17 trim notes.
- **For the Windows chat and Arun (proving piece 2 on Windows):**
  1. **The setup:** build and run the Windows app. In Task Manager, `ChuvadiReader.Engine.exe` should appear about a second after the window, under Chuvadi Reader. In Process Explorer, its job should show "kill on close", "die on unhandled exception" and a 1.5 GB process memory limit.
  2. **The probe files** (c08, c09, c23, sec01, sec-s1, and the 11-million-paragraph bomb when Word moves in step 2). Each must leave the app up: the engine is ended, and the next file opens.
     - **Until the bar arrives in piece 4:** the tab says "couldn't open" with the reason under Details.
     - **The number that matters:** how long from the crash to the next file opening. It was 5.7–7.4 s in the bench without the crash watch; it should now be under a second.
  3. **Pages:** every Windows pixel proof should be identical with the engine, and identical with `CHVD_NO_ENGINE=1`.
  4. **Startup:** the time to the first window, with and without `CHVD_NO_ENGINE=1`. The engine starts after the first screen, so it should be the same.
  5. **Memory:** the app and the engine's working sets, after opening F02 and scrolling it through.
- **Still to come in step 1:**
  - 3: TabsService and the other open paths accept the engine's exceptions; no loops (a file that stops the engine twice isn't reopened); back-off after 3 deaths in a minute.
  - 4: the bar on the tab.
  - 5: the full proofs.

### 71. Engine step 1, pieces 3 and 4: no loops, back-off, and the bar on the tab (1 Dec)
- **No loops.** A session whose own file stopped the engine (time or a crash) never opens that file again by itself. Other open files still come back on the next engine as before. A memory refusal isn't a stop: that engine stays, and the tab shows the usual error.
- **Back-off.** After 3 engine deaths within a minute, the next start waits 5 s, then 20 s, then 60 s. It resets after a quiet minute. The app stays usable while it waits.
- **Counting by file.** The connection counts stops per file path. A second stop on the same file says so in the bar.
- **TabsService:**
  - the engine's `PasswordNeededException` goes to the password card, the same as the library's (wrong password text included);
  - `EngineStoppedException` sets the tab's `EngineStopped`, not the "couldn't open" error;
  - a stopped tab isn't opened again by switching to it. **Try again** (`TryAgainAfterStopAsync`) is the only way.
- **The bar (Reader.razor):**
  - **Stopped while opening:** the tab shows "This file stopped Chuvadi's reader. Your marks and changes are kept." and the reason: "It took too long.", "It needed too much memory." or "The reader stopped while reading it.". The buttons are **Try again** and **Close the file**.
  - **Stopped while drawing a page:** the same words as a banner above the pages; the pages already drawn stay.
  - **Second time:** "This file stops the reader each time. It may be damaged or made to attack the reader."
- **Left for later (noted, not in step 1):** a "the reader is resting" note during the back-off wait, and section 6's "save its marks into a new file" offer.
- **Tests:**
  - EngineClientTests: 2 new (8 in all), against the real engine:
    - a file that stops it twice is counted per path and gets the "each time" text;
    - after 3 deaths, the next start waits (scaled down in the test), and the wait after it is longer.
  - EngineStoppedTabTests (3):
    - a stop gives the bar, not the error; switching doesn't reopen; Try again does;
    - the engine's password question is the password card;
    - the plain-word reasons.
- **Proof:** both solutions build with 0 warnings. 693 tests pass, 10 skipped. Trimmed probe 59 of 59 services, the same 17 trim notes.
- **Windows (behaviour change, on top of section 70's steps):** with c08/c09/c23, the tab now shows the bar instead of "couldn't open". Try again on the same file gives the "each time" text. Opening 3 crash files in a row makes the 4th open wait about 5 s.

### 72. Engine step 1, piece 5: the proofs with the engine on (1 Dec)
- **Switches for proving (testing tools only, nothing shipped changes):**
  - the desktop preview reads files in the engine when `CHVD_PREVIEW_ENGINE` names the engine's folder, as the Windows and Linux hosts do;
  - the startup probe registers the engine host the same way with `CHVD_PROBE_ENGINE`.
- **Pixels:** the same code with the engine off (before) and on (after), all 27 desktop screens (9 screens at 1x, 1.25x and 1.5x). 26 are identical; Home at 1x differs by 25 px, which is the clock.
- **Behaviour proofs with the engine on, all pass:**
  - close-guard: 24 of 24;
  - Arrange close: 25 of 25;
  - library holds: 13 of 13;
  - locked mark (B-38/B-39): 11 of 11;
  - new-file lock: 22 of 22;
  - Find on phone and tablet (AT-24): 4 of 4;
  - AT-37: 6 of 6 rounds land on page 3.
  - Not run with the engine: Excel and Word (they don't go through the engine until step 2), and D-228 (held for the patch after step 1).
- **Crashes, against the real engine program (EngineClientTests, 8):**
  - **stack overflow:** noticed and the open file back in about 1 s;
  - **endless loop:** ended at its limit, and the next request works;
  - **memory bomb:** 1.5 GB is refused under the 1 GB cap, and the engine stays;
  - a file that stops it twice gets the "each time" bar, and the back-off waits.
- **The engine dies with its app:** ending the preview took its engine with it within 2 s (Linux's parent-death signal). On Windows it's the job object.
- **Startup (StartupProbe, 8 runs each, alternating):**
  - the page, its size and the assemblies loaded are the same;
  - the engine host adds 17 JIT methods;
  - medians are about 291 ms off and 300 ms on, within run-to-run noise on this shared box, where the ranges overlap (284–305 ms and 293–330 ms);
  - the engine program itself starts about a second after the reader is made, after the first screen, and no probe run lived long enough to start it.
  - **For Windows:** the real number is time to first window, with and without `CHVD_NO_ENGINE=1` (section 70, step 4).
- **Proof:** both solutions build with 0 warnings. 693 tests pass, 10 skipped. Trimmed probe 59 of 59 services, the same 17 trim notes.
- **Step 1 is complete on Linux, in the bench.** The Windows proof is section 70's five steps plus section 71's bar. **Linux's host** needs the same two lines as Windows: register `ProcessParseEngineHost`, and reference the engine project.

### 73. Next patch, piece 1: engine fixes from the Windows proof (2 Dec)
- **(a) The replacement engine starts at once.** When an engine dies (a crash, or a request past its time), the next engine starts in the background straight away instead of on the next request. Windows measured crash to the next file's first page at 2.4–2.7 s, of which about 1.3–1.9 s was the fresh engine's start; that now happens while the person reads the bar. The back-off still applies: after 3 deaths in a minute the replacement waits its 5, 20 or 60 s. If the app closes while it starts, the new engine is ended.
- **(b) ReadyToRun measured by Windows** (platform/windows c9115268): a fresh engine opens F01 and draws page 1 in 1,331–1,346 ms ReadyToRun against 1,880–1,903 ms plain; crash to next file 1,525–2,087 ms ReadyToRun before (a). Nothing to change on our side: the shipped installers are ReadyToRun and the engine beside the app is compiled ahead with it.
- **(c) No blank page under the bar.** A file that stops the reader before any of its pages is drawn now shows only the bar (the reason, Try again, Close the file): no blank "page 1, 1 of 1" and no pager. A file that stops it later keeps its drawn pages under the banner, as before.
- **Tests:** EngineClientTests 9 (new: after a crash the replacement is running without any request, and the next request uses it), three runs in a row clean.
- **For Windows:** crash to next file should now be about the crash-noticed time (0.5 s) plus a warm engine's open, when the next file is asked for more than about 1.3 s after the crash.

### 74. Next patch, piece 2: CR21, closing a tab stops its work (3 Dec)
- **What still ran after a tab closed, and now stops:**
  - **Pages waiting in the engine.** A tab's pages queued behind another request were still sent and drawn after the tab closed, one by one (each up to 30 s), and a closed tab could even open its file again on a new engine. Now the session has its own "closing" signal: its waiting requests are dropped without being sent, a closed session draws nothing and opens nothing, and only its close message goes out.
  - **Find.** A search ran over the whole file with nothing to stop it (and on the window's thread). Now it runs off the window's thread and stops when Find closes, the query is cleared, a newer search starts, the tab changes or closes, or the Reader goes away; a stopped search's results are dropped.
- **Already stopping, checked:** the app's own page drawing (the session's close cancels the page being drawn and drops the queue), the Excel and Word viewers' loads (cancelled when the viewer goes), and a file still opening (cancelled on close, B-24).
- **Not changed:** a page already being drawn in the engine finishes (at most its 30 s limit); ending the engine for it would restart every other tab's file. Arrange's shelf thumbnails are D-226 (next piece).
- **CR21's own steps aren't in hand yet** (the package comes from Arun). When they come, I'll run them against this build and say which of the 12.7 GB these account for.
- **Tests:** EngineClientTests 10 (new: with the engine busy, a tab asks for 8 pages and closes; all 8 are cancelled, none is sent, and a later draw on the closed tab sends nothing), three runs clean. 695 pass, 10 skipped; both solutions 0 warnings.

### 75. Next patch, piece 3: B-39 Bind and BUG-19, the shelf and a locked file (D-207) (3 Dec)
- **B-39, found and fixed: Bind from one locked file failed with "This PDF is encrypted and needs a password to open."**
  - **Cause:** with a single source file, Arrange's composer took the file's own bytes, which were still encrypted, instead of the document already opened with the password. Every later step then opened those bytes without it: page by page (a page placed twice or out of order), crop, page size and margins. With two or more sources it merged them, which decrypts, so the bug showed only with one locked file.
  - **Fix:** a locked single source is written out from the opened document, as several sources always were. Bind then puts the source's lock back on the result (D-223, unchanged).
  - **The note (D-210):** when the permissions password isn't known, Bind's line says "Bound → name" with, on its own line in body type, "The copy opens with the same password and keeps the same permissions; its permissions password is new, and no one holds it."
- **BUG-19: the shelf never asked.** A tab restored at start and not yet visited had no password noted, so Arrange's shelf failed on it with the library's "encrypted" text.
  - **Now:**
    - the tab's password goes with its file to the shelf;
    - when none is known, the shelf asks with the same password card as the other tools ("<name> is locked with a password. Enter it to put its pages on the shelf.");
    - after a wrong password it asks again, with "That password doesn't open this file.";
    - the password given is noted for every tool.
  - **Cancel** leaves the file off: "<name> wasn't added: it needs its password." When Arrange fills the shelf from the tabs, a file the person cancelled isn't asked about again in this run. Add file asks again.
  - **The same question** is used when a kept Arrange session is opened.
  - **Fixed on the way:** an error while adding files from the picker wasn't caught; each file is now said and the others still go on.
- **Tests: ShelfPasswordTests (5).**
  - Unlocked in its tab, then Bind with the page-by-page way, for three locks:
    - all permissions;
    - no changing contents;
    - print only, which forbids assembling, so D-225 (2) asks for the permissions password.
  - The bound file opens with the open password, and the note is set.
  - A wrong password is asked again, then the right one is noted for every tool.
  - Cancel, or no one to ask, gives the plain reason.
- **Proof:**
  - both solutions build with 0 warnings;
  - 700 tests pass, 10 skipped;
  - new-file lock 22 of 22, Arrange close 25 of 25, locked mark (B-38/B-39) 11 of 11.

### 76. Next patch, piece 4: D-226 thumbnails as pictures; AR59 a failing page no longer kills the interface and is logged; CR21 very long lines (3 Dec)
- **D-226 (BUG-25): Arrange's thumbnails are small pictures.**
  - **What they are:** drawn with Chuvadi's own rasteriser, at most 300 px on the longest side for the shelf and desks (sharp at twice the largest shelf size), and 1,200 px for Crop and Compare. Each is one PNG in a raster page's SVG shell: the shown box, turned as the page is, with no live text.
  - **How they're drawn:** sessions have `RenderThumbnailAsync` / `TryGetThumbnail`, kept apart from the full pages and let go with the document. The engine has a thumbnail request, so with the engine on a hostile file on the shelf stops only the engine; its thumbnail is byte-for-byte the app's own (test).
  - **Crop** now draws its large picture when it opens; before, it only showed a page already in the cache.
  - **Measured in the preview** (three text-dense files, 120 shelf pages, `tools/PixelProof/arrange-memory.js`):

    | | Before (SVG thumbnails) | After (300 px pictures) |
    |---|---|---|
    | Shelf pages drawn | 72 of 120 after 78 s | 120 of 120 in 48 s |
    | DOM nodes | 33,236 | 11,011 |
    | Live text nodes | 5,544 | 0 |
    | HTML | 12.96 MB | 0.54 MB |
    | App memory | 301 MB | 314 MB (it holds the PNGs) |

    The real WebView2 numbers are for Windows' `webview2-memory.ps1`.
  - **Fixed on the way:** Arrange's thumbnail sizing rules used `:deep(svg)`, which is Vue's syntax; Blazor's is `::deep`. All four (shelf, desk, Crop, Compare) had been dead CSS since June. Desk pages were drawn at their natural size inside the card, which is why they showed a blurred corner of the page.
- **AR59 (Critical): an error inside a page killed the whole interface, and nothing was logged.**
  - **What happened:** an unhandled error in a click handler (on Arrange, the picker's file failing with "encrypted") stopped Blazor's renderer. That gave the red strip, the clock frozen, nothing answering, and "Opening file…" left on.
  - **Now:** the page sits in an error boundary. Only the page is replaced, by "Something went wrong on this page. Your open files and unsaved changes are kept. The error was written to Chuvadi's error log." with **Go back to Home**. The side bar, tabs and files stay. Going to any other page also leaves the failed one behind.
  - Proof `page-fails.js` (the preview's picker made to fail with `CHVD_PICK_FAILS=1`): 6 of 6.
  - **The error log** gets the framework's errors through `ErrorLogProvider` (host kit): every Error, and every Warning that carries an exception, since the boundary reports what it caught as a warning. Windows adds it, and also logs every time the page's browser process stops: its kind, reason, exit code, and the app's memory at that moment. Linux can add the same provider.
  - **The picker fix itself** (each file's error said, the others go on) is in piece 3.
  - **Also fixed:** Arrange's teardown threw when its page connection was already gone. That was harmless, but noise in the log.
  - **For Windows:** a page that hangs (rather than fails) still shows the BUG-21 panel's "Keep waiting" case through WebView2's unresponsive signal, unchanged.
- **CR21: a very long line.**
  - **Before:** a line was one row, so a file of one long line was one row of millions of characters, laid out whole by the page.
  - **Now:** a line longer than 4,000 characters is shown as rows of 4,000, the later ones without a line number. The text is all there, exactly as stored, never splitting a character's two halves. Find counts on whole lines, and Go to line jumps to the line's first row.
  - **Measured** (one-line 19 MB text file, `long-line.js`): before, the renderer took 2,001 MB and showed it after 7.2 s as one row of 19 million characters. After: 160 MB, shown in 1 s, 82 rows in the page.
  - The text viewer refuses files over 20 MB, so CR21's 50 MB string isn't a plain text file. **Asked:** which file type it was, so I can check its path the same way.
- **Tests:**
  - ThumbnailTests (3);
  - EngineClient (+1: the engine's thumbnail is the app's own);
  - ErrorLogTests (2);
  - LongLineRowsTests (2).
- **Proof:**
  - both solutions build with 0 warnings;
  - 708 tests pass, 10 skipped;
  - trimmed probe 59 of 59, the same 17 trim notes;
  - against the build before this piece: 25 of 27 desktop screens identical. Home at 1x is the clock; Library at 1x is a one-pixel column of edge smoothing on the Search button (identical at 1.25x and 1.5x, and the page isn't touched).
  - new-file lock 22 of 22, Arrange close 25 of 25, library holds 13 of 13.

### 77. Next patch, piece 5: NEW-4 keys in a text box; VW19 dates in the value bar (3 Dec)
- **NEW-4: Ctrl+Shift+S was swallowed while a text box had focus, and Escape didn't let go of it.**
  - **Cause:** the shell's key handler stepped aside for anything typed in a field (except Ctrl K).
  - **Now:** Save, Save as, Open and Print (Ctrl S, Ctrl Shift S, Ctrl O, Ctrl P) reach the app from a text box too. The field's value is handed over first, so a field bound on "change" doesn't keep what was typed.
  - **Escape** in a Mark text box lets go of it: the box and its text stay, and the page's keys work again.
  - **Proof** `textbox-keys.js`: the build before this piece fails 2 of 5 (Escape keeps the box; Ctrl+Shift+S does nothing). After, 5 of 5, and the save says "Saved → saved-discharge-summary-edited.pdf".
- **VW19: a date cell showed 46034 in the value bar.**
  - **What it was:** the grid already showed dates by their format (8 date formats checked). The value bar showed the stored value (D-161), and for a date that is Excel's serial number.
  - **Now:** a date or time cell's bar, and its hover tip, show the date as its own number format writes it, e.g. "12/01/2026" for dd/mm/yyyy and "Monday, January 12, 2026" for dddd, mmmm d, yyyy. The library says which cells are dates (`FormattedValue.IsDateTime`).
  - **Unchanged:** every other cell shows its stored value as before. The stored value itself is untouched, so Find and copy still have the number (D-161's corpus test is unchanged).
  - **Proof** `date-value-bar.js`: before, A3 and A8 show 46034; after, both show the date, and a text cell shows as stored. Excel grid proof 23 of 23.
- **Tests:** OfficeViewTests +2 (every corpus date has the date in its bar and keeps its stored number; nothing else gets bar text). Both solutions 0 warnings; 710 tests pass, 10 skipped.

### 78. Next patch, piece 6: AT-40 and AT-44 Back; B-41 sheet counter; B-39 on Linux; D-232 "Saved → <file>" (3 Dec)
- **AT-40 (D-234) and AT-44 (D-236): Back.**
  - **The contract:** `IAppLifecycle` has `HomeRequested`, raised by a host after `BackRequested` when nothing on screen took the Back. It's a default member, so hosts that don't raise it need no change. Android's host (P-12) already declares and raises it.
  - **The layout answers it:** from any page Back goes Home, and a Settings section (`settings?section=…`) goes back to the list. On Home it answers false, so the host leaves, asking first about unsaved work.
  - **AT-44:** the Reader's Back closes the Find bar first (as it already closed a card or measure; sheets are the phone shell's). The next Back goes Home.
  - **The preview** raises Back the way Android does (`POST /__preview/back`).
  - **Proof** `back-home.js`, phone layout, 6 of 6: Find open, then Back closes it and stays; Back goes Home; Back on Home answers leave; a Settings section goes back to the list; the list goes Home.
- **B-41 (D-234): the sheet counter counts the sheets on show.** With hidden sheets off, the title bar's counter, its number box and arrows count only the sheets on show ("1 / 2", not "3 / 7"), and the status says "2 sheets". With the switch on, every sheet counts. Typing a number past the last shown sheet goes to the last shown sheet. Excel grid proof 26 of 26, with three new B-41 checks: 2 with the switch off, 4 with it on, 2 again.
- **B-39 on Linux (Linux Test 129ca1c, A and B):**
  - **(A)** before Save as's file dialog, a Mark text box being typed in lets go of the focus;
  - **(B)** the same box getting its focus back is no longer a new pick, so it doesn't clear the save's result and note. Picking another box still does.
  - Windows already kept the note (re-test). The preview can't show the GTK dialog's focus return; locked mark (B-38/B-39) is 11 of 11 and NEW-4's text box proof 5 of 5.
- **D-232: every save says "Saved → <file>".** Anything more goes after a dot:
  - **Arrange:** Bind, Lift and the desk's PDF export say "Saved → name"; Combine says "Saved → name · 2 desks combined"; images say "Saved 3 images → folder".
  - **Merge:** "Saved → name · 3 documents merged".
  - **Split:** "Saved → name · pages 2–5", or "Saved 4 files → folder".
  - **Reader:** the snapshot, bookmarks ("· 5 bookmark(s)"), marks saved into the file, and Export images ("Saved 3 files → folder").
  - **The password card:** "· a protected copy" or "· a copy without a password".
  - **Library's Press:** "Saved 2 pressed files · 1.2 MB to 300 KB (75% smaller)".
  - Mark, Stamp, Protect and signing already said "Saved → name".
  - The new-file-lock and library-holds proofs read the new wording (22 of 22, 13 of 13).
- **Proof:** both solutions build with 0 warnings; 710 tests pass, 10 skipped; close-guard 24 of 24.
- **For the Android chat:** with this, P-12's `HomeRequested` is answered by the shared Ui. For the test chats: the save messages now all start "Saved →".

### 79. Next patch, piece 7: M-30 option 2, the rail opens on the pointer (D-236) (3 Dec)
- **M-30 option 2: the rail opens on the pointer.**
  - **How:** the side rails (Tools and View) open when the pointer comes onto them, whether mouse, pen or touch, through one listener in the shell that sets `.open` on the rail. They close when the pointer leaves.
  - **CSS:** every `.srail:hover` / `.srail-view:hover` rule has an `.open` twin, including the tablet layout's rules that keep its rails narrow. So a Mac that doesn't report `:hover` until a first click (the macOS 15 Intel VM) still opens the rail before the click, and the first click on an item acts.
  - **Not adopted:** the Info.plist key `UIApplicationSupportsIndirectInputEvents`.
- **Proof** `rail-pointer.js`, 5 of 5:
  - the View rail starts closed (54 px);
  - the pointer coming onto it opens it (210 px);
  - the first click on Zoom in acts (70% → 95%);
  - leaving closes it;
  - a touch tap acts at once (95% → 120%).
- **Pixels:** against the build before pieces 4–7, 25 of 27 desktop screens are identical. Home at 1x is the clock. Library at 1x is the same one-pixel column at the search box's rounded edge seen in section 76; the Search button's position and size are identical to the fraction of a pixel in both builds, so it's edge smoothing caught mid-transition.
- **For Mac Test (and the other test chats):** check the rail on macOS 26, 15 and 15-Intel. Move onto the rail and it opens; the first click on any item acts.

### 80. Next patch, piece 8: PS13 "Name new files"; PR19 an expired certificate; RD39 Find takes the selection (D-236) (3 Dec)
- **PS13: "Name new files" works** (Settings › Saving & files; it was greyed "Coming soon").
  - **How:** one place, `NewFileNames`, makes every new file's name, so the setting governs every ending the Reader adds: Mark's -edited, Stamp's -stamped, Protect's -redacted, Press's -pressed and signing's " (signed)".
  - **-marked (the default):** each tool adds its own word, as before.
  - **(copy):** every new file is "name (copy).pdf".
  - **Kept exactly:** the source's own name, spaces and all; only the ending is added.
  - **Stored** under `saving.name-new-files`; the hint under the row says what the choice does.
  - **Asked, not built: "Ask".** If the save dialog suggests the file's own name, Save would land on the source, and not every tool can safely write into its own source (signing reads and writes it). Arun's answer decides what Ask does; until then the row offers -marked and (copy).
- **PR19: an expired certificate.**
  - **What's asked:** signing with a certificate that has expired, or isn't valid yet, asks first with the existing choice card. It says "This certificate has expired" and "It expired on 3 December 2026. A signature made with it will show as not valid to anyone who checks it, here and in other PDF readers.", with **Sign anyway** and **Cancel**.
  - **A valid certificate** asks nothing.
  - **Sign anyway signs:** the signed copy's own check is about its integrity, which an expired certificate doesn't affect.
  - **Tests:** an expired made-up certificate, one not valid yet, and a valid one.
- **RD39: Find takes the selection.**
  - **Cause:** the prefill was there, but it read the selection when the Find box got focus, and by then the focus had taken the selection away.
  - **Now:** the words selected on the page are read before Find opens, by Ctrl+F, the rail's Find or the command. For a PDF they replace the query and are looked for at once; Word, Excel, text and HTML viewers get the same. One line of up to 200 characters; nothing selected leaves the box as it was.
  - **Proof** `find-prefill.js`: before, the box stays empty; after, "Discharge" fills it and is found (1/1). Find proofs (AT-24) 4 of 4.
- **Fixed on the way:** CR21's engine test could, under load, let a page in before the "busy" request reached the engine. The test now waits until it has (five full runs clean).
- **Tests:**
  - NewFileNamesTests (8: each tool's word, (copy), the choice kept, Press following it);
  - ExpiredCertificateTests (2).
- **Proof:** both solutions build with 0 warnings; 720 tests pass, 10 skipped.

### 81. Engine step 2, piece 1: Word read in the engine (D-202) (3 Dec)
- **Word documents are read in the engine.**
  - **The seam:** Core has `IViewEngine` (`Core.Engine`). `DocxViewService` uses it when it's there and reads in the app as before when it isn't, or when it answers null.
  - **The host kit's `EngineViews`** sends the document to the same viewing engine as the PDFs (D-202 A2), with the app's own limits, local or shared server (D-136/D-137). The engine reads it with the same `DocxViewService` and sends the `WordView` model back as JSON, each block carrying its kind.
  - **Where it applies:** Windows and Linux, with their engine host. With no engine (Android, Mac and the portal until their steps, or `CHVD_NO_ENGINE=1`), nothing changes.
- **Errors read as before:** a refusal or a password question crosses as the same `DocumentViewException` reason and words. A file that stops the engine shows the D-202 words in the viewer ("This file stopped Chuvadi's reader…"), and with a password given it isn't taken for a wrong password.
- **The registration list** gains one entry, `IViewEngine = EngineViews`, so the trimmed probe has 60 of 60 services.
- **Tests: EngineWordTests (4), against the real engine.**
  - `discharge.docx` and `landscape.docx` give a model identical to the app's own, compared as JSON.
  - A document nested 300 deep is refused with the same reason and words.
  - A file that isn't a Word document fails the same way.
  - With no engine, nothing goes to one.
- **Pixels:** the preview with the engine off and on (`doc-identical.js`): `landscape.docx` identical; `discharge.docx` identical in the document, with 51 pixels one shade in 255 apart at the tabs' rounded corners.
- **Proof:** both solutions build with 0 warnings; 724 tests pass, 10 skipped; trimmed probe 60 of 60, the same 17 trim notes.
- **Next in step 2:** Excel by range (D-202 B1): the sheet's layout once, then the cells for the part on screen. Then text, Markdown and HTML (D-207's addition to D-202).

### 82. Engine step 2, piece 2: Excel read in the engine, in the app's culture (D-202) (3 Dec)
- **Excel workbooks are read in the engine.**
  - **The path:** `XlsxViewService` uses `IViewEngine.LoadWorkbook`. The engine reads the workbook with the same service and limits, in the culture the app shows it in (sent with the request, as Excel takes it from the system), and sends the `WorkbookView` back.
  - **Normal workbooks** cross whole: 1–3 ms (design section 7).
  - **A model over 32 MB** isn't sent whole: the engine says so and the app reads it itself, as today. Nothing that opens today stops opening.
  - **Next piece:** the viewer asks for cells by range (D-202 B1), and that fallback goes.
- **Found and fixed: the engine was culture-blind.**
  - **Cause:** piece 1 had set `InvariantGlobalization`, which is fine for PDFs but would have shown Excel's numbers and dates in invariant formatting, not the person's.
  - **The engine now has cultures.** Measured: the engine's start to its first answer is the same (median about 32 ms either way); its idle memory 28 → 32 MB.
- **The Excel viewer**, like Word's, says a stop as a stop and doesn't take it for a wrong password.
- **Tests: EngineExcelTests (8), against the real engine.**
  - Six fixtures in en-IN, de-DE and en-US give a model identical to the app's own, compared as JSON: values, formats, layout, realistic, dates1904 and the far cell at XFD1048576.
  - A model over the size asked for comes back empty.
  - A file that isn't a workbook fails the same way.
- **Pixels, engine off and on** (`doc-identical.js`): realistic.xlsx, layout.xlsx and formats.xlsx identical.
- **Proofs with the engine on:** Excel grid 26 of 26.
- **Proof:** both solutions build with 0 warnings; 732 tests pass, 10 skipped.
- **For Windows:** step 2 needs nothing new from the host. Re-run section 70's steps with a Word document and a workbook open as well: the engine's process should be the one reading them, with the same screens.

### 83. Engine step 2, piece 3: text, Markdown and HTML in the engine (D-202 with D-207's addition) (3 Dec)
- **Text, Markdown and HTML files are handled in the engine.**
  - **Text:** the file is decoded there (its size limit, BOM, strict UTF-8, then Windows-1252, and the binary check). The text comes back once and the app splits its lines, so a large file doesn't cross twice.
  - **Markdown:** rendered there.
  - **HTML:** sanitised there, including the Find highlights' pass.
  - **How:** each goes through `IViewEngine` (`LoadText`, `RenderMarkdown`, `SanitizeHtml`; default members, so other hosts need nothing). `TextViewService` takes the engine when the kit has one, and the Markdown and HTML viewers ask it before doing the work themselves.
- **Tests: EngineTextTests (2), against the real engine.**
  - Text in UTF-8 (Tamil included), with a BOM, in Windows-1252 and in UTF-16 reads exactly as in the app, lines and all; a binary file is refused the same way.
  - Markdown (with a script, a link and a remote image) and HTML (a script, `onload`, a `javascript:` link, an iframe, a remote image, with and without a Find highlight) give results identical to the app's own.
- **Pixels, engine off and on:**
  - all desktop screens identical except Home's clock and the usual Library pixel column;
  - the 19 MB one-line text file identical except a faint edge on the encoding chip (10 px).
- **Proof:** both solutions build with 0 warnings; 734 tests pass, 10 skipped; trimmed probe 60 of 60, the same 17 trim notes.
- **Left in step 2:** Excel's cells by range (D-202 B1), so a workbook whose model is over 32 MB is read in the engine too.

### 84. Engine step 2, piece 4: Excel's cells by range (D-202 B1); step 2 complete (3 Dec)
- **B1: a workbook too large to send whole stays in the engine.**
  - **What crosses:** when a workbook's model is over 32 MB, the engine keeps it open and sends the sheets' layout only (sizes, merges, frozen panes, hidden rows and columns, how many cells and how far they reach).
  - **By range:** the viewer asks for the rows it shows, 128 at a time; the kit's `EngineWorkbook` asks the engine 256 rows at a time and keeps the latest 64 blocks per sheet.
  - **Answered in the engine:** Find (D-171's match, now `SheetCell.Matches`, the same in both places), a column for a double-press fit, and "Copy all text".
  - **After an engine restart** the workbook is opened there again by itself. Closing the tab lets the engine's copy go.
  - **Normal workbooks** still cross whole (1–3 ms). **Nothing is read in the app any more on Windows and Linux**: the in-app read is only for hosts without the engine.
- **The viewer reads a sheet through it, whichever side the cells are on:**
  - `CellsInRows` for the rows drawn and a row fit;
  - `FindCells` for Find;
  - `CellsInColumn` for a column fit;
  - `WorkbookView.ToText` for "Copy all text".

  The grid's size comes from the sheet's extent, not from walking every cell, and the whole-sheet index is gone, so a cell is looked up in its row.
- **Found and fixed on the way: "Copy all text" on a workbook with a far cell ran out of memory, in the app.**
  - **Cause:** with a cell at XFD1048576 it built a grid of a million rows by 16,384 columns of tabs.
  - **Now:** each row stops at its own last cell, and an empty row is a line break. Every value is carried as stored, in its column.
- **Tests:**
  - EngineExcelTests +3: for realistic, layout and far-cell.xlsx kept in the engine, every row, Find for four queries, column 1 and the workbook's text are exactly the app's own; after a crash the workbook reopens by itself;
  - OfficeViewTests +1: copy all on far-cell finishes and keeps every value in its column.
- **Pixels, every workbook by range** (the preview's `CHVD_PREVIEW_WHOLE_MODEL_BYTES=1`) against in the app: realistic, layout, formats and far-cell.xlsx identical.
- **Excel grid proof 26 of 26** three ways: in the app, with the engine whole, and with the engine by range.
- **Proof:** both solutions build with 0 warnings; 738 tests pass, 10 skipped; trimmed probe 60 of 60, the same 17 trim notes.
- **Engine step 2 is complete on Linux, in the bench:** Word, Excel (whole and by range), text, Markdown and HTML are all read in the engine. For Windows: section 70's steps with a Word document, a workbook and a Markdown file open. A Windows-side large workbook check would be welcome (a sheet of 200,000 cells, the design's 100 MB case): it should open through the engine by range.

### 85. Engine step 3, piece 1: the small readers in the engine (D-202) (3 Dec)
- **The small readers run in the viewing engine:**
  - document properties;
  - the outline (a tab's bookmarks, and an Arrange source's);
  - the signatures check (with the default options; anything else is checked in the app);
  - what a page operation leaves out (the card before Bind, Merge and Split);
  - folder search (each file);
  - the Library's page count for each file.
- **How:** one generic request, `RunReader`, names the reader and carries its arguments as JSON with the passwords already given for its files in this run, so a locked file the person unlocked is read there too. The engine runs the same Core code and sends the answer back (`EngineReads`, `ReadJson`). Each service takes the engine where the kit has one and runs itself where there is none (other hosts, or `CHVD_NO_ENGINE=1`).
- **Tests: EngineReadTests (6), against the real engine.**
  - rich.pdf (bookmarks, labels, language), layered.pdf, the signed F08 and inherited-cropbox.pdf: properties, outline, signatures and the page-operation check identical to the app's own.
  - Folder search and the page count identical.
  - A locked file read with the password given in the app.
- **Proofs with the engine on:** library holds 13 of 13 (the page-operation card), new-file lock 22 of 22.
- **Proof:** both solutions build with 0 warnings; 744 tests pass, 10 skipped.
- **Next in step 3:** the writing jobs (Arrange's Bind, Combine, Lift and Scatter, Merge, Split, Stamp, Flatten, Press, Password, Sign, Redact, Export) in a short-lived engine per job (D-202 A2).
  - **Design point:** a job needs the app's in-memory state: the passwords given, the lock chosen for a set of files (D-223) and the files made here. A job also adds to it.
  - **Plan:** each job carries a snapshot in and brings back what it added. The library's `EncryptionOptions` inside a lock is sent as its parts (passwords, permissions, algorithm) and rebuilt.

### 86. Engine step 3, piece 2: Press, Flatten, Merge, Extract and Split in a short-lived engine per job (D-202 A2) (3 Dec)
- **Each writing job gets an engine of its own:**
  - `EngineJobRunner` starts it with the viewing engine's limits and ends it when the job is done, so a hostile file stops only its job's engine, and viewing never waits behind a job.
  - One request, `RunJob`, names the job and carries its arguments as JSON. The engine runs the same Core code. With no engine (other hosts, or `CHVD_NO_ENGINE=1`) the job runs in the app, as before.
- **So far:** Press (Make smaller), Flatten, and Merge, Extract and Split (Tools).
- **The app's state goes with the job and comes back (`JobState`):**
  - the passwords given (BUG-19), the lock chosen for a set of files and the files made here (D-223);
  - what the job adds (a working copy's passwords, say) is merged back.
  - A lock crosses as its parts (`LockWire`): the passwords, the algorithm, metadata, and the permissions as the actions they grant. They are read back from the /P mask with the library's own `PermissionMask`, so the engine's `WithPermissions` writes the same mask.
- **Refusals cross as themselves:** a job the file's permissions forbid is the same exception, with the same message, as in the app.
- **Tests: EngineJobTests (7), against the real engine:**
  - Press and Flatten write a file byte for byte the app's own;
  - Merge with a locked file keeps the lock as in the app;
  - Split and Extract write the same pages;
  - a refused Extract is the same exception;
  - a lock and the app's state cross and come back the same.
- **Proofs with the engine on:** new-file lock 22 of 22; desktop 27 of 27 identical with the engine off and on.
- **Proof:** both solutions build with 0 warnings; 751 tests pass, 10 skipped; trimmed probe 61 of 61 (the job engine added), the same 17 trim notes.
- **Next in step 3:** Arrange's Bind, Combine, Lift and Scatter; Stamp; Password; Sign; Redact; Export, each as a job the same way.

### 87. Engine step 3, piece 3: Arrange's Bind, Lift, Combine, N-up and Booklet in a job's engine (D-202 A2) (3 Dec)
- **Arrange's composer runs each composition in a short-lived engine of its own:**
  - composing a desk's pages (Bind, Lift, Bind all, and each desk of Combine);
  - writing pages straight to a file (one page out, the working copy);
  - merging the bound desks into one file (Combine);
  - N-up and Booklet.
  The watermark, header and footer, numbering and bookmarks are then laid on the composed bytes in the app, as before. They work on the app's own composed file; a source's bookmarks are already read in the engine (section 85).
- **The composed bytes come back over the wire, not through a file:**
  - Compose in the app never writes a locked source's pages to disk (only blanks and pictures go to scratch), and the job keeps it so.
  - A job's reply is now `[head length][the reply as JSON][the job's bytes]`, as a drawn page is sent.
  - The viewing engine's frames stay at 256 MB at most. A job's engine may send up to the largest array .NET allows, so any desk the app could bind in memory itself binds in a job too.
- **Platform contract kept:** a job's engine now starts with Purpose `"tool"`, the contract's name for it (it said `"job"`).
- **Tests: EngineJobTests +3 (10), against the real engine:**
  - a desk with a turned page, a coloured blank, a cropped page and margins, made A4, composes to bytes identical to the app's own;
  - a locked source's pages are written locked, opening only with its password, in the app and in the job;
  - Combine, N-up and Booklet write files byte for byte the app's own.
- **Proofs with the engine on:** new-file lock 22 of 22, library holds, close-guard Arrange and Arrange comes back: 60 checks, 0 failures. Two engines run at once during a Bind: the viewing engine and the job's.
- **Proof:** both solutions build with 0 warnings; 754 tests pass, 10 skipped; trimmed probe 61 of 61, the same 17 trim notes.
- **Next in step 3:** Stamp, Password, Sign, Redact and Export as jobs.

### 88. Engine step 3, piece 4: Password, Export, Sign and Redact in a job's engine (D-202 A2) (3 Dec)
- **Now in a short-lived engine per job:**
  - setting a password and removing it;
  - exporting pages as pictures;
  - signing with a certificate file (the .pfx is opened there too);
  - redaction, boxes and patterns in one pass.
- **How they cross:**
  - a signature's time zone in its serialized form, so the local zone and a custom one arrive the same;
  - a redaction pattern as its regex, options, time-out and pages. A pattern with a validator (none today: the Redact page's patterns have none) is applied in the app.
- **Failures in a job's engine are now the exceptions the tool throws in the app**, so the Ui says them as before:
  - a wrong or missing password is the library's own `PdfPasswordRequiredException`. Before this, Merge (piece 2) said "The password is wrong." where the app says "One of the files is locked with a password…";
  - a tool's own sentence (`InvalidOperationException`) stays one;
  - any other failure stays not one, so Merge says "Merge failed: …" as in the app.
  The viewing engine's mapping is unchanged.
- **Job counting:** a refused or failed job counts as run in its engine.
- **Tests: EngineJobTests +5 (15), against the real engine:**
  - a password set with print and copy off grants the same actions;
  - a removed password writes the app's own bytes;
  - a refused removal is the same exception and message, and a wrong password is the library's exception, in both;
  - a wrong password in Merge is the library's exception;
  - Export's pictures are byte for byte the app's;
  - Redact with a box and a pattern writes the app's own file;
  - a signature with a box, reason, place and a custom time zone verifies with the same signer, and a wrong .pfx password says the same.
- **Proofs with the engine on:**
  - signature box: place, then cover over the engine-signed copy, the same as before;
  - locked mark 11 of 11.
  Two engines run at once while signing.
- **Proof:** both solutions build with 0 warnings; 759 tests pass, 10 skipped; trimmed probe 61 of 61, the same 17 trim notes.
- **Next in step 3:** Stamp (its source is the tab's bytes in memory, so the job takes bytes in as well as out).

### 89. Engine step 3, piece 5: Stamp in a job's engine; a job's request carries bytes (D-202 A2) (3 Dec)
- **A tab's Stamp (watermark, and header and footer when the library's hold lifts, D-225) is laid in a short-lived engine of its own:**
  - its source is the tab's bytes in memory, read through its lock (D-207). They go with the request, and the stamped bytes come back locked the same way;
  - nothing is written to disk on the way, as in the app.
- **A job's request now carries bytes as its reply does:** `[head length][the request as JSON][the bytes]`.
  - The engine accepts a `RunJob` frame up to the largest array .NET allows, and every other frame still at 256 MB at most.
  - `IJobEngine.RunJob` takes the bytes (Core and Hosting both changed; no other host implements it).
- **The app's culture goes with a stamp**, so a header's date reads as it does in the app.
- **Tests: EngineJobTests +1 (16):** a locked tab's watermark laid in the engine gives the same text as the app's, and the result opens only with the tab's password. (The footer waits for the library in both.)
- **Proofs with the engine on:** new-file lock, library holds, close-guard Arrange, Arrange comes back and locked mark: 71 checks, 0 failures.
- **Proof:** both solutions build with 0 warnings; 760 tests pass, 10 skipped; trimmed probe 61 of 61, the same 17 trim notes.

### 90. Engine step 3, piece 6: Recovery and the bookmark editor's save in a job's engine (D-202 A2) (3 Dec)
- **Recovery** ("Try to repair (new copy)", "Try recovery") repairs a damaged file in a short-lived engine of its own. That is where a damaged file most needs to be kept away from the app. The result card, and the refusal "This file couldn't be repaired. Nothing was saved.", are as before.
- **The bookmark editor's save** writes the tab's bookmarks into its source (its bytes in memory, through its lock, D-207) in a job's engine. The new `OutlineService.WriteThrough` holds the read-write-lock steps the Reader page did itself.
  - **Shared Ui:** Reader.razor now calls it (one line) and injects the job engine (for the coordinator: no change to what anyone sees).
- **Measure stays as it is:** it only reads, through the page's session, which is already the engine's.
- **Tests: EngineJobTests +2 (18), against the real engine:**
  - a file with its trailer cut off is repaired to the app's own bytes and result, and a hopeless file is refused with the same message;
  - bookmarks written through a locked tab's lock give the app's own outline, and the file still opens only with its password.
- **Proofs with the engine on:**
  - locked mark 11 of 11;
  - desktop off against on: 25 of 27 identical. Home differs by 31 sub-pixels in the animated library chart, and Library by a 2-pixel sliver at the search box's edge. The same content is seen side by side; the home one has come and gone since section 84.
- **Proof:** both solutions build with 0 warnings; 762 tests pass, 10 skipped; trimmed probe 61 of 61, the same 17 trim notes.

### 91. Engine step 3, piece 7: Mark's save and Protect's save in a job's engine (D-202 A2) (3 Dec)
- **Found while taking stock of what still opens a file in the app:** Mark's save (Save and Save as from Mark) and Protect's save flatten what was drawn into the source through `RedactService.FlattenAsync` / `FlattenToFileAsync`. Those are the most used saves, and they now run in a short-lived engine per save:
  - **Mark:** the tab's bytes go with the request and come back flattened, with the same lock (D-207). Nothing is written to disk on the way.
  - **Protect:** the source is read and the file written there.
- **What crosses:** each page's redaction boxes, text boxes, pictures (their bytes) and shapes. A freehand line's points are value tuples, so the job's JSON now includes fields.
- **"Nothing to save — …"** is still said in the app before any job starts.
- **Tests: EngineJobTests +1 (19):** a locked tab with a redaction, a text box, a picture, a rectangle and a freehand line flattens in the engine to the app's own document (compared opened with its password). It still opens only with that password. The same drawing into a plain file writes the app's own bytes, and the refusal is the same.
- **Proofs with the engine on:** locked mark (its Save as is Mark's save) 11 of 11, new-file lock 22 of 22. Two engines run at once while saving.
- **Proof:** both solutions build with 0 warnings; 763 tests pass, 10 skipped; trimmed probe 61 of 61, the same 17 trim notes.
- **Still read in the app (next piece):**
  - the Redact page's text search and "is this file tagged" check;
  - Arrange's search in a source;
  - a tab's save reading its source's lock (`TabSave`: which password, may it change).

### 92. Engine step 3, piece 8: Redact's search, the tagged check and Arrange's search in a job's engine (D-202 A2) (3 Dec)
- **These readers run in a job's engine, not the viewing engine:**
  - the Redact page's text search;
  - its "is this file tagged" check;
  - Arrange's search in a source.
  A search can take a while on a long file. The viewing engine answers one request at a time, so a search there would hold up the pages being drawn; in a job's own engine it doesn't. A file that can't be read is still "not tagged", as in the app.
- `BenchService` takes the job engine (an optional last constructor argument; the kit's registration fills it).
- **Tests: EngineJobTests +2 (21):**
  - Redact's search for three queries (plain, case and whole word, nothing found) gives the app's own matches, boxes and snippets;
  - the tagged check agrees;
  - Arrange's source search gives the app's pages.
- **Proofs with the engine on:** library holds, close-guard Arrange and Arrange comes back: 38 checks, 0 failures.
- **Proof:** both solutions build with 0 warnings; 765 tests pass, 10 skipped; trimmed probe 61 of 61, the same 17 trim notes.
  - `SingleInstanceTests.Second_launch_hands_its_files_to_the_running_copy` failed once under the full suite's load ("Standalone" where "HandedOver" was expected). It passed 17 of 17 three times on its own right after. Noted as a timing flake to watch; this piece doesn't touch it.
- **One thing still read in the app, for Arun's decision:** before a tab's save, `TabSave` opens the tab's source bytes to read its lock (which password opened it, whether it may change, the lock to keep). That parses the file's trailer and encryption dictionary, not its pages. Options:
  - **(a) Leave it in the app.** Small, and it reads only the lock. But a hostile cross-reference table is still parsed in the app.
  - **(b) Ask the viewing engine, which already has the tab's file open**, for its lock. No bytes cross, and nothing is parsed twice. Needs one new viewing request and a change to how the save plans its lock.
  - **(c) Plan the lock inside each save job** (the bytes already go there). The Ui keeps calling as now, and the lock questions come back as the same exceptions. But the password checks ("is this the owner password") still need (a) or (b).
  - **Lean: (b).** It removes the last parse of a tab's file in the app with the least moved, and the questions stay where they are.

### 93. Patch 42, piece 1: WT-35, the portal's Settings hide the desktop-only items (D-239 4) (3 Dec)
- Web UI's proved diff, taken into the shared Ui unchanged: `docs/web-ui/proposal/web-ui-wt35-portal-hides-desktop-settings.patch` on platform/web-ui (9c3de784), 6 files.
- Where processing is on a shared server (`Capabilities.ServerSide`: the portal), Settings leave out what belongs to the desktop app: kiosk, local sign-in and roles, the audit trail, crash drafts, and a diagnostics file on the Desktop. A new `PlatformText.HidesDesktopOnlySettings` decides it. Desktop and Android are unchanged.
- Tests: Web UI's PortalWordingTests +5 (56).
- Proof: both solutions build with 0 warnings; Web UI 56, Mobile Ui 16, Core's Settings and Platform tests pass.

### 94. Patch 42, piece 2: AT-47 and AT-48, Arrange's touch targets (3 Dec)
- **AT-47:** the shelf tools ("Collapse all", "Interleave") are `min-height: 44px` in the tablet shell (and the phone's).
- **AT-48:** Arrange's cards meet the phone's 44 px rule, as the other cards do (AT-25): the close button, Light / Balanced / Strong, the foot's buttons, and "change…" for the folder with a 44 px hit area. That is the Press card, and Numbering, Export and Scatter, which share its parts.
- All in `mobile.css`, scoped to the tablet and phone shells; desktop is unchanged.
- **New proof `tools/PixelProof/touch-targets.js`:**
  - **tablet landscape** measures every shelf tool;
  - **phone** opens the Shelf with a tap, opens a file's Press card and measures its controls.
  - Before: tablet 0 of 2 (18 px in the preview, 43 on the device), phone 0 of 6. These are AT-48's own numbers: Close 26, the strengths 29, "change…" 14, Press → 34.
  - After: tablet 2 of 2 and phone 6 of 6 at 44 px. The card still fits the phone (412 × 915).

### 95. Patch 42, piece 3: AT-45, the D-198 question only when a file would lose something (D-239 5) (3 Dec)
- `ShellService.ConfirmPageOperationAsync` (Merge, Split and extract, and everything Arrange writes) asks D-198's question only when at least one file would lose something: a thing in its lost list (bookmarks, form fields, links to places in the file, page labels, language, tags), or layers whose hidden ones may show (`PageOperationFile.LosesSomething`).
  - Otherwise the operation goes straight to the save picker, after the lock questions as before (WT-32, D-225 (2), D-223).
  - When the question is asked it still names every file, so a plain file beside a layered one says "none of what is left out" as before.
  - A file that went through without a question is not inspected again while the app runs.
- **Tests:**
  - PageOperationAskTests: two plain files go straight on, a plain and a layered file are asked about together, and Cancel and Continue behave as before;
  - NewFileLockTests: the lock still comes before the question, now with a file that loses something.
- **Proofs:**
  - library holds reworked: a plain file binds with no question, and rich.pdf is asked about first, with the keyboard, Esc, Continue and once-only checks. 13 of 13;
  - new-file lock, close-guard Arrange, Arrange comes back and locked mark: 58 of 58.

### 96. Patch 42, piece 4: PS13 "Ask" in "Name new files" (D-239 1) (3 Dec)
- **Settings › Saving & files › Name new files** now offers -marked, (copy) and Ask. Ask is saved as "ask"; the hint reads "The save dialog offers the file's own name for you to change".
- **Under Ask:**
  - every save dialog suggests the file's own name: Mark's Save as, Stamp, Sign with a certificate, and Redact (still held, D-198);
  - choosing the source itself is refused with "Choose another name" (a notice in the Reader, the page's status in Redact), and nothing is written. The comparison is on the full path, ignoring case on Windows and macOS.
  - Press has no dialog, so it keeps its word (-pressed): there is nobody to ask.
- **Under -marked and (copy) nothing changes.** Mark's Save as onto the file itself still saves into the source with its checks, as before.
- `NewFileNames`: `Ask`, `ChooseAnother`, `RefusedAsSource`, `WithoutDialog`.
- **Preview only:** `CHVD_PICK_SAVE_DIR` makes the save picker answer with the suggested name in that folder, as pressing Save on the suggestion does.
- **Tests:** NewFileNamesTests +1 (9): Ask's suggestion, the refusal (and not under -marked), the choice kept, and Press's word under Ask.
- **New proof `tools/PixelProof/ps13-ask.js`** (desktop): 7 of 7.
  - The setting offers three choices.
  - Under Ask, Mark's Save as on the suggestion is refused with "Choose another name", and the file is byte for byte unchanged.
  - Back on -marked, the same Save as writes letter-edited.pdf.

### 97. Patch 42, piece 5: a tab's lock is read in the viewing engine before a save (D-239 2) (3 Dec)
- **Arun's lean (b), as decided:** before a tab's save, the app no longer opens the tab's file to read its lock.
  - The viewing engine reads it from the tab's path and answers with the facts (`LockFacts`): locked, opens without a password, algorithm, permissions, what the reading password allows, metadata, which password it was read with, and the kind of each password asked about.
  - SourceLock's decisions are now plain logic over those facts (`SourceLock.Plan(LockFacts, …)`, `ChangesForbidden(LockFacts)`), the same code the app ran before, so every answer is the app's own.
- **Covered:**
  - the plan before every save: Mark, Stamp, the bookmark save, Save, Save as;
  - "may it change" before Mark;
  - the checks on a permissions password or an open password given for a tab.
- **No bytes cross to the viewing engine:** the request carries the path and the passwords, as piece 1's readers do.
- **A file changed on disk since it was opened** (its stamp differs) is read from the tab's own copy in a job's engine instead, so Save as after an outside change still plans the lock of what was opened, without parsing in the app.
- With no engine (other hosts), it is read in the app as before.
- **Tests: EngineLockTests (8), against the real engine:**
  - six lock cases plan the same lock in the app and through the engine, including the two questions (the open password, the permissions password), and the engine was asked;
  - "may it change" and both password checks give the app's answers;
  - a file changed on disk is read in a job's engine from the tab's copy, not the viewing engine, with the same plan.
- **Proofs with the engine on:** locked mark 11 of 11, new-file lock 22 of 22, PS13 7 of 7, library holds 13 of 13, close-guard Arrange and Arrange comes back 25 of 25. Desktop off against on: 25 of 27 identical; Home's clock differs between runs.
- **Proof:** both solutions build with 0 warnings; 779 tests pass, 10 skipped; trimmed probe 61 of 61, the same 17 trim notes.

### 98. Patch 43, piece 1: H-35 (AT-42) and H-34, every Reader command redraws the Reader (3 Dec)
- Mobile UI's proved diff, taken into the shared Ui unchanged: `docs/mobile-ui/proposal/mobile-ui-hooks-19.patch` on platform/mobile-ui (94c48628).
- **H-35:** the Reader's commands also run from outside the Reader: the phone's ⋮ sheet and floating button, a shortcut through the shell, a native menu bar. Nothing redrew the Reader after those, so what a command changed waited for the next redraw. On the phone, Save as new PDF with letters the file can't hold yet (D-217) was refused without a word (AT-42). Each document-menu item and registered command now redraws the Reader after it runs. This replaces H-33.
- **H-34:** FEATURES.md, the viewers' section (hidden rows, columns and sheets stay hidden in Excel, as shipped).
- **Proof:** Mobile UI's `markrefuse.py` run here on the preview, a fresh preview each:
  - phone before (patch 42): FAIL, the floating Save as says nothing;
  - phone after: 4 of 4, "These letters can't be saved into the file yet" within 2 s, on top, inside the screen, with the mark kept and ✕ closing it;
  - tablet 4 of 4 before and after.
  - Run here from a local copy with one step added: on this base, adding a text box opens its Text box card over the floating button, so the copy closes the card first, as a person would.

### 99. Patch 43, piece 2: H-36 (AT-44), Back also closes a viewer's Find (3 Dec)
- Mobile UI's proved diff, taken unchanged: `docs/mobile-ui/proposal/for-pr39/H36-back-closes-a-viewers-find.patch`. It stays in patch 43 rather than going into patch 39, so 39 to 42 stay as Arun is about to open them.
- With Find open in a Word, Excel, text or web file, Android's Back closes Find and stays on the Reader, as it does for a PDF's Find (D-234, patch 39's lifecycle). The next Back goes Home.
- **Proof:** Mobile UI's `backorder.py` on the phone preview:
  - before (patch 42): the Excel Find check FAILs, Back went Home;
  - after: 5 of 5 (PDF Find, Home next, the ⋮ sheet, Excel Find, no script errors).
  - The copy run here skips the "View options" step when the phone's ⋮ sheet has no such row for a workbook, as on this base. That step isn't part of H-36.
- Web UI 56 and Mobile Ui 16 tests pass.

### 100. Patch 43, piece 3: Linux's engine findings (patch 38): 36a, 36b, 36c, and the flaky tests (3 Dec)
From `docs/linux/FINDINGS-PATCH38-FOR-FOUNDATION.md` on platform/linux.
- **36a, a jump to the last page after fast paging never drew:**
  - Linux's exact diff (`PROPOSAL-engine-keep-near.md`), taken unchanged: `EngineSession` keeps the pages near the one just drawn, as the app's own reader does, not near the focus page. After a jump the page script holds back its "page in view" report, so the new page was being dropped as the farthest of 25.
  - Test (theirs): EngineClientTests' `A_page_drawn_far_from_the_focus_page_is_kept_as_in_the_app`.
- **36b, closing a heavy drawing mid-draw made the next file wait 9–10 s.** Linux's option A:
  - a new control frame, `Cancel` (22), that the engine reads on its own thread beside the request it is answering, and never answers, so requests and answers stay in step;
  - a page's render takes a token per request, and closing an engine session sends Cancel before Close, so the closed document's render stops, as in the app's own reader (D-152);
  - every write to the engine takes one lock, so the Cancel can go while a render waits for its answer;
  - a stopped render answers "cancelled" (an `OperationCanceledException` in the app).
- **36c, the app kept ~100 MB after a drawing closed with the engine on:**
  - the engine session counts what its pages and thumbnails brought into the app, and its close asks for the same memory relief as the app's own reader on a heavy close;
  - the one heaviness test both readers use is `ReaderMemory.AfterClose`;
  - Core's internals are now visible to the Hosting tests (tests only), for the relief's test hooks.
- **Finding 3:**
  - the crash test once read the engine's dying line before it arrived. The connection now lets the engine's error stream finish (at most 1 s) when it exits, before deciding why it stopped. This was also a product bug: a memory death could be named "stopped".
  - The time-out test starts its clock after a Ping, so a slow runner's cold start isn't counted.
- **Finding 6:** SingleInstanceTests join the engine tests' collection, so they no longer run beside real engines starting, crashing and filling memory on a 2-core runner.
- **Found here and fixed:** the engine's new reading thread could crash the engine when a Quit arrived. The worker left and disposed the request queue while the reader was completing it. The queue is no longer disposed, and completing it can't throw. One full-suite run in three showed it (an in-process server test); three clean runs after.
- **Tests: EngineMemoryTests (2), against the real engine:**
  - a heavy sheet's close asks for the app's relief, and a light file's doesn't;
  - closing a sheet mid-draw lets the next file draw within 2 s. Without the Cancel it waited 3,260 ms here (the sheet draws in about 4.3 s); with it, under 2 s, the closed sheet's render ends cancelled, and the engine answers in step after it.
- **Proof:**
  - both solutions build with 0 warnings; the full suite three times in a row: 782 pass, 10 skipped, none failed or aborted;
  - trimmed probe 61 of 61, the same 17 trim notes;
  - desktop off against on 27 of 27 identical; locked mark and new-file lock with the engine on 33 of 33;
  - an idle preview with the engine on keeps one engine.
- **Not here:** finding 4 (B-43, an escaped link on Windows) is in the Windows host, for the Windows chat.

### 101. Patch 43, piece 4: Linux Test's B-42 (contained by the engine) and HO33 (a PDF still opening comes back held) (3 Dec)
- **B-42, a deep form-field tree:**
  - Linux Test's k11 (a field tree 100,000 levels deep, `tools/mkcrash.py`) took the app to 4–5 GB in the signature check and could crash it. That was on patch 38, where the check ran in the app.
  - Since patch 41 (build log 85) the Reader's automatic check runs in the viewing engine. Here a 25,000-deep tree, which took the app's own check to 3.1 GB for Linux Test, is checked in the engine in 3.3 s: no stop, the app's heap and peak unchanged, the tab drawing afterwards.
  - **Still open for hosts without an engine (Android, Mac, the portal):** the library's check still grows with depth. In the app here, a 10,000-deep tree allocates 576 MB (Linux Test measured 610). An app-side guard would be a workaround for a library gap (D-161), so this goes to the library chat as an ask: bound the field-tree walk in `SignatureReader` and stop its growth with depth (Linux Test's option C).
  - Test: EngineMemoryTests' `A_deep_form_field_tree_is_checked_in_the_engine_and_the_app_stays_small` builds k11's shape itself.
- **HO33, a PDF still opening when the app dies isn't offered at the next start:**
  - `TabsService.OpenAsync` saved the tab list only after the open, so the "opening" mark pointed at a tab the list didn't have. Linux Test's option A: the list is saved once before the open starts. A PDF still opening now comes back held ("Chuvadi closed while opening this file last time…", with Open it anyway), as a viewer file already did.
  - Test: Patch35FixesTests' `A_pdf_still_opening_when_the_app_dies_comes_back_held`, with an open that never finishes. Without the line the list comes back empty; with it the tab is held and not opened.
- **Proof:** both solutions build with 0 warnings; 784 tests pass, 10 skipped.

### 102. Patch 43, piece 5: D-240, NEW-1's hand-over (2) and AT-46, "opened" against a drop (4) (3 Dec)
**NEW-1 (D-240 2, option a), shared Hosting:**
- **Waits:** the running copy waits up to 5 s for its window to take a hand-over (`UiWait`, was 1.0 s), and the new launch up to 6 s for the answer (`AckWait`, was 1.5 s). A busy running copy (a heavy page drawing, a save) still takes the file instead of a second, windowless copy appearing. A frozen copy still never takes it late (5 s < 6 s).
- **The listener that could stop for good:**
  - `ServeAsync` reads a hand-over with a 2 s time-out through a linked token. When it ran out, its `OperationCanceledException` reached the loop's `catch (OperationCanceledException) { return; }`, which was meant only for the app closing, and the listener ended. Any error outside the few expected (from delivering to the window, say) ended it too.
  - From then on every launch waited, got no answer and opened its own window.
  - Now only the app's own shutdown ends it; anything else is logged and the listener goes on serving. Both the Windows pipe and the Unix socket loop.
- **One log line per launch:**
  - `Claim`/`ClaimAsync` take an optional log and write `LaunchLine`: "Chuvadi launch: the running copy (0 files, 2 ms)", "…handed over 2 files to the running copy in 31 ms", or "…the running copy didn't answer in 6 s; opening 1 file in this window".
  - A first launch writes it off the start-up path.
  - The listener logs a failed hand-over ("…; still listening") and a socket it can't open.
  - Windows passes its error log (`App.LogText`). The Linux host passes its own to `ClaimAsync` (`docs/foundation/SINGLE-INSTANCE.md`).

**AT-46 (D-240 4, option a), platform contract and shared Hosting:**
- **New contract enum `IncomingWay { Dropped, Opened }`** (ChuvadiReader.Platform), passed to `IncomingFiles.Receive(paths, way)`.
  - `Opened` (Open with, Share, a Finder or file-manager open, a launch with files, a second launch's hand-over) always opens Reader tabs, whatever screen is showing. A .txt is no longer refused with "Only PDF files can be added to the shelf."
  - `Dropped`, the default, keeps the shelf rule while Arrange shows, so a host that doesn't say behaves as before.
- **Done here:** the kit marks a second launch's hand-over `Opened`, and Windows marks its launch files `Opened` (a drop on its window stays a drop).
- **For the other hosts (SINGLE-INSTANCE.md lists each call):**
  - Android: `DocumentImport` passes `IncomingWay.Opened` (one line);
  - Linux: its launch files `Opened`, its drops unchanged;
  - Mac: `MacFileArrivals` `Opened`.

**Tests (SingleInstanceTests +4, 21):**
- a launch that sends half a hand-over and goes quiet past the 2 s read no longer stops the listener: the next launch is handed over, and the failure is logged. With the old catch it opened its own window;
- a hand-over that fails in the running copy opens its own window, and the next is still handed over;
- each launch writes one line;
- on Arrange, an opened PDF and .txt and another launch's file open as tabs, and a drop goes to the shelf;
- the frozen-copy test now gives up after 5–6 s.

**Proof:** both solutions build with 0 warnings; 788 tests pass, 10 skipped.

### 103. Patch 43, piece 6: the engine memory tests' sheet sized for a busy runner (4 Dec)
- On the patch 43 branch, the 36b test's first full drawing of its 3125 × 2917 noise sheet ran out of the engine's 1 GB heap once, while the other test assemblies ran beside it ("It needed too much memory"). That's the engine refusing as designed, so the fix is the test's.
- Both engine memory tests now use a 2400 × 2240 sheet. 36c draws it five times (~80 MB over the wire, still a heavy close). 36b first checks the sheet takes over 2 s to draw, so the test can't pass trivially.
- **Proof:**
  - the full suite three times in a row: 788 pass, 10 skipped, none failed;
  - without the Cancel the 36b test still fails (the next file waited 3,235 ms; the sheet draws in 4,025 ms).

### 104. Patch 43, piece 7: AT-50, Arrange's desk menu is a bottom sheet on the phone and tablet (D-245) (4 Dec)
- **Arun chose (b):** on the phone and tablet, a desk's ⋯ opens its actions as a bottom sheet, the shared `PhoneSheet` the phone's other menus use. It has the desk's name as its title, Done, the grab handle and a tap on the scrim to close (and Android's Back, as before), and a body that scrolls.
- **Same items, every one reachable:** the same 24 items with their 44 px rows and their held and disabled states. The items are written once (a Razor template) and shown in the sheet on touch shells or in the menu on desktop. Desktop's menu is unchanged.
- The tablet's sheet is centred and at most 560 px wide.
- **New proof `tools/PixelProof/desk-menu-sheet.js`:** it opens the first desk's ⋯ and, for each item, scrolls it into view and checks it is on screen, not covered and at least 44 px tall.
  - Before (patch 43 piece 6): phone portrait 14 of 24 reachable, phone landscape 4 of 24, tablet portrait 23 of 24, tablet landscape 24 of 24 but no sheet, as AT-50 found.
  - After: a bottom sheet with 24 of 24 reachable at 44 px in all four; desktop's menu as before.
- **Proof:** both solutions build with 0 warnings; 788 tests pass, 10 skipped.

### 105. Took Reader main 38c40fe (patch 43 merged, PR #37, D-246) (4 Dec)
- **Merged into platform/foundation with a plain merge** (9b81597b); it replaces c3d8452 and includes patches 39–43. The work branch's code (src, tests, tools, FEATURES.md, SINGLE-INSTANCE.md, global.json, the package versions) is identical to main's. What only this repo has is its own: the workflows, this log, the coordination and design-handoff docs, and the .gitignore rule for the D-228 proof's shots.
- **Proof on main's code:**
  - both solutions build with 0 warnings; 788 tests pass, 10 skipped; trimmed probe 61 of 61, the same 17 trim notes;
  - with the engine on: locked mark, new-file lock and library holds 46 of 46;
  - the desk menu sheet (AT-50) 5 of 5.
- **Open on Foundation's side:** nothing. Pdf 3.37.0 (D-240 3) will bring the held library items in one move. The B-42 library ask for hosts without an engine stands.

### 106. Patch 44, piece 1: a job's "made here" entries are keyed as they're looked up (Windows CI) (13 Dec)
- **Found by the Windows chat:** `EngineJobTests.The_apps_state_crosses_to_a_job_and_what_it_adds_comes_back` failed on Windows only.
  - `NewFileLock.Merge` (the state a job's engine sends back, step 3) stored the "made here" entries under the path as given, while `MadeHere` looks them up with `Path.GetFullPath`. The test's `/x/copy.pdf` is `C:\x\copy.pdf` on Windows.
  - Users weren't affected (a job's paths are already full), but Windows CI went red.
- **The fix (Windows' one line):** `Made[Path.GetFullPath(k)] = v` in `Merge`, keyed as `MadeHere` and `WriteBytes` key them.
- **Proof:** the Hosting tests 178 of 178, NewFileLockTests 11 of 11.

### 107. Patch 44, piece 2: Microsoft.AspNetCore.Components.Web 10.0.16, for a new high-severity advisory (13 Dec)
- **Every build now fails at restore** (here, and on every chat's CI): NuGet's audit flags `Microsoft.Extensions.Validation` 10.0.0 with GHSA-rqwp-67g9-2w53 (an ASP.NET Core denial of service, high), and the repo treats audit warnings as errors (NU1903).
  - The package comes in through `Microsoft.AspNetCore.Components.Web` 10.0.0 (the Ui), by way of `Components.Forms`.
  - Checked with NuGet's own audit: 10.0.0 and 10.0.15 are flagged; 10.0.16 is not.
- **The fix:** the Ui's `Microsoft.AspNetCore.Components.Web` goes from 10.0.0 to 10.0.16, a patch in the same .NET 10 line (no new package, no external).
  - The Windows host keeps its `Components.WebView` 10.0.15 pin beside `WebView.Wpf` 10.0.130. It now resolves through the Ui's 10.0.16 without a warning.
- **Proof:** both solutions build with 0 warnings; 788 tests pass, 10 skipped; trimmed probe 61 of 61, the same 17 trim notes.

### 108. Patch 44, piece 3: an engine-read file's view error keeps its Details (Linux 34f, WT-10) (13 Dec)
- **The fault (Linux's 34f):** since engine step 2, Word and Excel files are read in the engine. A file that won't read shows the sentence, but the system's own text under **Details** is gone. The engine's view-error answer didn't carry the inner exception's message.
- **The change (Linux's exact diff, `docs/linux/PROPOSAL-engine-view-error-details.md` on platform/linux):** `ErrorReply` gains an optional `Detail` (older answers still read); `EngineServer.Describe` fills it from the view error's inner exception; `EngineConnection.ToException` rebuilds the inner exception from it.
- **Proof:** `EngineExcelTests.A_file_that_isnt_a_workbook_fails_as_it_does_in_the_app` now also compares the inner messages; the engine Word and Excel tests 15 of 15; Platforms solution builds with 0 warnings.

### 109. Patch 44, piece 4: the Linux engine caps itself at D-219's 1.5 GB (E-1, D-240 1) (13 Dec)
- **Why:** on Windows each engine sits in a job object capped at `EnginePdfReader.Desktop.HardLimitBytes` (1.5 GiB), native memory included. On Linux only the managed heap was capped, so memory a library takes outside .NET wasn't.
- **The change (Linux's exact diff, `docs/linux/PROPOSAL-engine-hard-cap-linux.md` on platform/linux):**
  - `ProcessParseEngineHost`: off Windows, passes `HardLimitBytes` to the engine as `CHVD_ENGINE_HARD_LIMIT` (the same number the job object uses).
  - `ChuvadiReader.Engine/Program.cs`, Linux branch beside `PR_SET_PDEATHSIG`: `setrlimit(RLIMIT_DATA, limit, limit)`. A request past the cap fails as "memory" and the engine stays up. Mac keeps the heap cap only (it doesn't enforce `RLIMIT_DATA` this way).
  - Test hook `EngineWire.TestNativeAllocate` (64 MB `malloc` blocks, test engines only).
- **Linux's measurement:** the engine's peak `VmData` on the heaviest UI steps is 786 MB without the cap, 823 MB with it, about half the cap, every step the same.
- **Proof:** new test `On_Linux_memory_outside_the_heap_is_refused_under_the_hard_cap_and_the_engine_stays_up` (the engine's `/proc/<pid>/limits` shows 1610612736; 2 GB outside the heap is refused as "memory"; the same engine answers after). Hosting tests 179 of 179; Platforms solution 0 warnings.

### 110. Patch 44, piece 5: the phone's Excel footer fits beside a held-feature note (Web UI N-1) (13 Dec)
- **The fault:** on the phone, the Excel footer's Grid / As printed switch ran off the screen beside a "comes back with the next update" note (D-200) or the pictures note. The switch has nothing to switch yet (As printed waits for the Layout library).
- **The change (Web UI's diff, `docs/web-ui/proposal/web-ui-phone-excel-footer-fits.patch`):** one shell.css rule, `html[data-shell="phone"] .xv-mode { display: none; }`. It outranks the viewer's scoped `.xv-mode[b-…]` rule (one more element in the selector). Desktop, tablet and the portal on a wide screen are unchanged.
- **Proof:** Web UI's before/after in WebKit (`docs/web-ui/screenshots/webkit-phone-excel-footer-before-after.png`); a shared Ui change, so the coordinator is told.

### 111. Patch 44, piece 6: the Windows CI engine-test reports from Linux and Web UI (13 Dec)
Checked each against the code as it is now:
- **`EngineJobTests.The_apps_state_crosses_to_a_job_and_what_it_adds_comes_back`** (Linux finding 7): fixed in piece 1 (section 106).
- **`EngineClientTests.A_request_past_its_time_ends_the_engine_and_the_next_one_works`** (Linux finding 3, again): already fixed; the clock starts after a Ping, so the engine's cold start isn't counted.
- **`SingleInstanceTests`** (Linux finding 6, Web UI N-3): already covered by D-240 (2). The hand-over waits 6 s, and the tests share the engine tests' collection.
- **`EngineClientTests.A_crash_ends_only_the_engine_is_noticed_at_once_and_open_files_come_back`** (Linux finding 7, Web UI N-3): on the Windows runner the engine's "Stack overflow" text never reaches its error stream. It was empty on every run since patch 43, even with the 1 s wait. The app's notice doesn't depend on it: the reason is "stopped" either way, and the line only tells "memory" apart, which Windows' job object decides.
  - **Options:**
    - (a) Check the dying line only off Windows; the quick "stopped" notice and the reopen are still checked everywhere.
    - (b) Add the engine's exit code to the platform contract (`IEngineProcess`) and accept 0xC00000FD on Windows. That is a contract change for every host, for a test.
    - (c) Leave it red.
  - **Took (a)**, as Linux suggested ("or accepting the exit code as the notice on Windows" is the other half: (b), if the Windows chat wants it).
- **Proof:** EngineClientTests 13 of 13 here; Windows CI on the next push is the real check.

### 112. Patch 44, piece 7: a failed exchange is an engine stop (B-46, D-247 A) (13 Dec)
- **The fault (Linux Test's B-46):** Press with its job engine killed mid-job ended 2 runs in 7 with "Press failed: One or more errors occurred. (Broken pipe)". The engine died while the app was still writing the request (Press sends the whole file, so the window is wide). The write failed first, and `exchange.Result` rethrew its AggregateException to the card.
- **The change:** `EngineConnection.SendAsync` reads the answer only when the exchange completed successfully. A faulted one goes the way of a death: the engine is ended, the stop is counted (so the usual back-off applies), and `EngineStoppedException("stopped")` carries the file's name. The faulted task's error is observed, so it never surfaces as an unobserved task exception later.
- **Proof:** new `EngineFaultedExchangeTests.A_request_whose_write_fails_is_an_engine_stop` (an engine whose input says "Broken pipe" before anything else notices). It fails without the change ("not an exact match") and passes with it. Hosting tests 180 of 180.

### 113. Patch 44, piece 8: the E-1 test finds its own engine (13 Dec)
- **Found while proving piece 7:** `On_Linux_memory_outside_the_heap_is_refused_under_the_hard_cap_and_the_engine_stays_up` (piece 4) failed 1 full run in 5. It took the newest engine of the test process. The other engine test classes (Excel, Word, Text, Job, Lock, Read) run beside it and start their own engines, so it sometimes read theirs.
- **The change (test only):** the test's host gets a unique `CHVD_TEST_MARK`, and the test reads the limits of the engine whose `/proc/<pid>/environ` carries it.
- **Proof:** Hosting tests 180 of 180 on 5 full runs in a row.

### 114. Patch 44, piece 9: each host registers its engine's limits and start time (W-13 (a), D-247) (13 Dec)
- **Why (Web's W-13):** `EnginePdfReader` always used the desktop's limits and always started its engine about a second after the first screen. The portal needs 768 MB heap under a 1 GB cap, and a start on the first document: 40 signed-in people who opened nothing would otherwise hold about 27 MB each.
- **The change (platform contract and kit):**
  - `ChuvadiReader.Platform`: `EngineProfile(EngineStart Limits, EngineStartsWhen Starts)` with `EngineProfile.Desktop` (D-219: 1 GB heap, 1.5 GB hard cap, soon after the first screen) and `EngineProfile.Portal` (768 MB heap, 1 GB cap, first document).
  - `IParseEngineHost` gains `EngineProfile Profile => EngineProfile.Desktop`, a default member, so no host has to change.
  - `ProcessParseEngineHost.Profile { get; init; }`, Desktop by default. The portal registers `new ProcessParseEngineHost { Profile = EngineProfile.Portal }`.
  - `EnginePdfReader` takes the limits from the host's profile and warms up only for `SoonAfterFirstScreen`. With `FirstDocument` the engine starts with the first request. `EngineJobRunner` uses the same limits, as "tool".
  - `EngineLimits.Desktop` stays, now the profile's number (one copy of 1.5 GiB).
  - On Linux the portal's 1 GB cap is also the engine's own `RLIMIT_DATA` (E-1, piece 4), beside Web's memory group (W-1).
- **Not in this piece:** Web's note item 7 (the engine's process id, or an after-start callback, so the portal can move each engine into its own memory group). It wasn't in D-247; it's in the coordinator note.
- **Proof:** new `EngineProfileTests`, 4 of 4:
  - the numbers;
  - the desktop starts its engine without a document;
  - the portal starts none in 3 s;
  - a real portal engine starts with the first PDF, under `DOTNET_GCHeapHardLimit=30000000` and a 1073741824 data limit.
  - Hosting 184 of 184; Platforms solution 0 warnings.

### 115. Patch 44, piece 10: a host seam for appearance settings kept only in the browser (W-10 (b), D-247) (13 Dec)
- **Why (Web's W-10, Web Test's WT-36):** the portal has no server storage, so each visit started with default settings, while the footer said "Changes save automatically". Arun's (b): keep the appearance settings in the person's own browser, nothing on the server.
- **The seam (platform contract):** `IAppearanceStorage { bool KeepsAppearance; GetAsync; SetAsync }`, with the kit's default `NoAppearanceStorage` (KeepsAppearance false). Desktop hosts change nothing.
  - The contract says the store may be asked before the page's scripts are reachable (Settings loaded first); it answers null then, never throws.
- **The kit:**
  - `Core.Storage.AppearanceSettings` holds the one list of appearance keys: `theme`, `ui-scale`, `reduce-motion`, `reading.default-fit`, `page-stepper`, `bench.perRow`, `greeting.tamil`.
  - `AppearanceSettings.Route` sends those keys to the host's appearance store, and only there, when it keeps one. Every other key stays in `IAppStorage` as before.
  - `ThemeService` and `PreferencesService` take the seam as an optional second parameter.
  - The kit registers the default seam (62 registrations).
- **Left out of the list on purpose:**
  - the greeting name (personal, and a shared computer's browser keeps it);
  - folders, recent files and paths (never in a browser);
  - how new files are named (a saving choice);
  - the splash setting (the desktop host reads it before Blazor);
  - the left bar's open/closed state (MainLayout reads `IAppStorage` directly).
  - If the coordinator wants the name or the left bar in too, each is one more key.
- **With it, Web UI's footer diff (`web-ui-d247-settings-footer.patch`, exact):** Settings says "Saved in this browser" on the portal and "Changes save automatically" elsewhere (`PlatformText.SettingsSaved`, keyed on `PlatformKind.Web` as Web UI wrote it).
  - A thought for the coordinator: keying it on the seam (`KeepsAppearance`) would keep the words true on a portal build that hasn't registered its browser store yet. Lean: keep Web UI's as written, since Web registers the store with this patch.
- **For Web:** register an `IAppearanceStorage` (a small browser-storage bridge, `KeepsAppearance => true`) in the portal's services. Nothing else is needed from the kit.
- **Proof:**
  - new `AppearanceStorageTests`, 4 of 4: appearance goes to the browser and nowhere else; a new visit reads it back; the desktop keeps everything in its state; the key list; a host-registered store reaches the services through DI.
  - `TypedRegistrationTests` lists the new default.
  - Web UI's `PortalWordingTests` 61 of 61.
  - Hosting 188 of 188; Platforms solution 0 warnings; trimmed probe 62 of 62, the same 17 notes.

### 116. Patch 44, piece 11: Try again for a Word, Excel or text tab whose file stopped the reader (B-44 A, D-247) (13–14 Dec)
- **The fault (Linux Test's B-44):** when the engine stopped while a Word, Excel or text file opened, the tab's card said "This file stopped Chuvadi's reader. Your marks and changes are kept." with Details and Close this tab only. A PDF in the same state gets Try again and Close the file (patch 38). These viewers have no marks or changes.
- **The change (shared Ui; the coordinator is told):**
  - `EngineStop.ViewerText`: "This file stopped Chuvadi's reader." (the each-time text is unchanged). A PDF's bar keeps its line.
  - `ViewerBase.Describe` (now an instance method) notes when the load failed because the file stopped the reader. `RetryCallback` gives the card Try again then, and `RetryAsync` is each viewer's own load:
    - Word, Excel, Markdown, web page: `LoadAsync`;
    - text: the same path and encoding, read again.
  - The engine connection has already started a new engine, so Try again reads on a fresh one. Its "stopped twice" count and back-off work as for PDFs.
  - `ViewerMessage` gains `OnRetry`. With it, the card shows **Try again** and **Close the file**, the PDF bar's two choices. Every other failure keeps its **Close this tab**.
- **Proof:** new `ViewerTryAgainTests`, 7 of 7 (the words; each of the five viewers wires Try again; the card's buttons). Hosting 195 of 195; Platforms solution 0 warnings.
  - The live check is Linux Test's planned `t_patch38.py vkill` and `vstall` re-test. I couldn't drive the UI here: this workspace was reset and the proof runners are gone.

### 117. Patch 44, piece 12: the app reads a viewer file's bytes, with a cancel; the engine only parses them (B-45 B, D-247) (14 Dec)
- **The fault (Linux Test's B-45):** since patch 40, Word, Excel and text files were read from disk inside the engine, one request at a time. A file that never delivers (a hung network share, a dying USB drive; Linux Test's `/tmp/chvd-stall` pipes) held the engine until its 30 s limit.
  - A PDF opened beside it waited 27–28 s.
  - Closing the stuck tab didn't help.
- **The change (D-247 B, the real fix):**
  - `Hosting.Engine.ViewerFile.Read` reads the file in the app, on its own thread, with the tab's cancel and a 30 s limit.
    - A cancel (the tab closed, Stop opening, the viewer's own limit) returns at once.
    - Past the limit it is an `IOException` the viewer words as "couldn't read this file". The detail says the drive or share may not be answering.
    - A read stuck in the system is left on its thread; nothing waits for it.
  - `EngineViews` sends the bytes with the request, packed as a job's are (`[4-byte head][JSON][bytes]`).
    - The engine parses them with the same readers and limits (`DocxViewService.ReadHere(path, bytes, …)`, `XlsxViewService.LoadBytes`, `TextViewService.FromBytes`). It never opens the file.
    - Those three requests may be as large as a job's (`EngineWire.CarriesFile`).
  - A large workbook kept in the engine is reopened after a restart from bytes the app reads again.
  - **Size limits before anything is read whole or sent:**
    - text: the viewer's 20 MB, with its own "too large to view here" words and its not-found and can't-read words;
    - Word: the library's package limit (50 MB on the portal, 400 MB on a person's own computer), refused in the library's words;
    - Excel: the library has no file limit, only what the workbook unpacks to (1 GB), so that is the cap.
  - With no engine, reading is unchanged (in the app, from the path).
- **Proof:** new `EngineStuckReadTests`, 5 of 5:
  - a .docx, .xlsx or .txt that is a pipe nobody writes: a PDF opens beside it within the 10 s the test allows (27–28 s before), with no engine stop, and closing the stuck tab frees it at once (under 2 s);
  - an unstopped read gives up at its limit with "couldn't read";
  - an oversized text file is refused before it is read whole.
  - The engine Word, Excel and text comparisons (the app's own output, byte for byte) still pass.
  - Hosting 200 of 200, twice; Core 538 of 538 (10 skipped); Platforms solution 0 warnings.

### 118. Patch 44, piece 13: one click is one click on the macOS 15 Intel VM; the rail stays still under a touch (M-30, M-31, D-248 (a)) (14 Dec)
- **The cause (Mac Test's event log, run 49157078211, `docs/mac-test/evidence/M-30-event-log-49157078211.md`):** on the 15-Intel VM one physical click arrives as a touch pointer plus a twin mouse pointer (M-29), and can deliver **two** `click` events (ids 1 and 161222398).
  - A toggle such as "Show hidden rows, columns and sheets" goes on and straight back off.
  - Patch 43's rail fix opened and closed the rail as designed; the touch lift's `pointerout` also closed it mid-click.
  - macOS 26 and 15 deliver one mouse-only click. M-31 on 26 is very likely the same doubled click.
- **The change (shared Ui, `shell.js` `watchRails`; D-248 (a)):**
  - A touch hover makes no visible change: the rail opens on `pointerover` for a mouse or pen only.
  - It closes when a mouse or pen leaves it, or on a press anywhere outside it, never on a touch lift.
  - A second `click` on the same control within 400 ms **from a different pointer** is the twin's, and is dropped (capture phase, app-wide, so every toggle is covered: Wrap lines, Show source, Hand/Loupe, …).
  - A real double-click comes from one pointer, and keyboard clicks have no pointer type, so neither is touched. Systems with one pointer per click never see a difference.
  - The CSS `:hover` rules are unchanged. The tablet already keeps the rail's look under a finger (`mobile.css` 131–134), and on the VM the mouse move doesn't hover.
- **Proof:** `tools/PixelProof/m30-rail-twin-click.mjs` replays Mac Test's three logs against the real `shell.js` in Chromium. The WebKit and Firefox builds aren't installed in this workspace; it runs them where they are.
  - The 15-Intel miss log: before, the toggle flipped twice and ended off (fails, as on the VM); after, it acts once and stays on, and the rail doesn't move under the touch.
  - The 15-Intel working log and the macOS 26 log: one toggle each, and the rail opens for the mouse.
  - Controls: a real double-click on Zoom in zooms twice; a key press then a click both act; two pointers 450 ms apart both act; the mouse leaving closes the rail; a touch lift keeps it and a press outside closes it.
  - 9 of 9 checks pass after the change; 3 of them fail without it.
  - Platforms solution 0 warnings; Hosting 200 of 200.
  - The live check is Mac Test's P26 and m30 variants on 15-Intel and 26.

### 119. Patch 44, piece 14: two CI tests that judged the runner, not the code (14 Dec)
- **Found on this branch's CI.** Everything else was green, including the two Windows fixes (pieces 1 and 6) on windows-latest.
  - `EngineMemoryTests.Closing_a_heavy_drawing_mid_draw_lets_the_next_file_draw_at_once` (36b) failed twice, on ubuntu-latest and on windows-latest: "the sheet drew in 1874 / 1887 ms: too quick to show the wait". Faster runners draw the noise sheet in under the 2 s the test required before it starts.
  - `EngineProfileTests.A_portal_engine_runs_under_the_portal_limits_from_its_first_document` (piece 9) failed on macOS: "nothing yet" found an engine. Off Linux the test can't tell its own engine from the other engine tests' running beside it.
- **The change (tests only):**
  - 36b: the sheet must take over 1 s, and the next file must draw within 2 s **and** within half the sheet's own draw time. Without the stop, the next file waits for most of the draw. The test still fails without the Cancel.
  - The portal test looks for its own engine (by its marker) on Linux only. On other systems it checks that the first document opens under the portal profile.
- **Proof:** Hosting 200 of 200, twice here; CI on the push is the real check.

### 120. Patch 45, piece 1: a rail button whose label isn't shown holds only its icon (M-34) (14 Dec)
- **The fault (Mac Test's M-34, S2, accessibility):**
  - On macOS 26, VoiceOver's press on a collapsed rail button is turned into a click at the centre of the button's accessibility frame.
  - A collapsed button reported the frame of its expanded layout (Rectangle 179×38 against a 46 pt rail), because its label (`min-width: 120px`) and key stayed in the layout at opacity 0 and overflowed the button.
  - So the press landed on the View rail: the flyout opened, the next drag drew nothing, and sometimes WebKit's content process ended.
  - It failed P26 and P29 on macOS 26 (run 49183539292). Web UI found the same overflow on the portal desktop and the Windows profile: all 20 buttons, in three browsers.
- **Decision:** D-249 (2), option (a), the first piece of patch 45.
- **The change (shared Ui, shell.css, 5 lines):** while the label isn't shown (the rail collapsed, or narrow beside a card), the label and key take no room and the button clips its own overflow. Its box, and so its accessibility frame, is what is on screen. The open rail is unchanged, label fade included.
- **Proof:**
  - `tools/PixelProof/m34-rail-button-frame.mjs`: a collapsed Rectangle button's content reached x=961 against the rail's 854 before; 834 after. Open, the label still shows.
  - Web UI's `test/rail_frames.py` on the portal: 20 of 20 buttons outside before, 0 of 20 after, in Chromium, Firefox and WebKit. Its 63-screen sweep: 0 screens move.
  - The real check is Mac Test's Accessibility-press probe on macOS 26.

### 121. Patch 45, piece 2: the library's deep work runs on threads with a stated 16 MB stack, on every runtime (D-249 (5), Mac's D-198 §0b item 2) (14 Dec)
- **Why (Mac's finding, checked in the code):**
  - Opening a PDF, drawing a page and drawing a thumbnail left the engine's 16 MB thread for the thread pool (`ChuvadiPdfReader`).
  - On desktop .NET the engine's `System.Threading.DefaultStackSize` gives pool threads 16 MB. Mono (Mac, Android) ignores it, so a deeply nested page could overflow a small pool stack: in the Mac engine, and in the whole app where there is no engine yet (Android today).
  - Word, Excel, text, markup and writing jobs already stayed on the engine's own thread.
- **The change (Core, one code path on every host, in the app and in the engine):**
  - `Core.Reader.DeepWork`: up to 2–4 threads made with `new Thread(…, 16 MB)` as work arrives, fed by a queue, with `RunAsync(Func<T>)`. Each worker runs an item in its own frame, so nothing of a closed document stays referenced from the thread (`MemoryAfterCloseTests` caught that in the first version).
  - `ChuvadiPdfReader.OpenAsync` reads the file itself, cancellable as the library's own buffer fill was. The library then opens it from memory on a deep-work thread: from memory its open never waits, so all of it runs there.
  - Page drawing (`RenderInGate`) and thumbnails (`DrawThumbnail`) run on a deep-work thread. The gate, the queue order, keep-near (36a), the stop (36b), the generation checks and the render-allocation count stay where they were.
  - The engine's `TestDepth` hook now recurses on a deep-work thread, so Mac's smoke measures what the reader uses.
- **Proof:**
  - new `DeepWorkTests`, 4 of 4: 8 MB of stack on a deep-work thread; answers and exceptions come back; two pieces of work run side by side; a page and a thumbnail are drawn.
  - Every engine comparison test (the app's own output, byte for byte) still passes.
  - Debug: MobileUi 16, Hosting 200, WebUi 61, Core 542 (10 skipped). Release: the same 819 pass, 0 warnings.
  - The Mono check is Mac's smoke `TestDepth` on its runners.

### 122. Patch 45, piece 3: a hook that places each engine right after it starts (D-249 (6), Web's W-1 / note item 7) (14 Dec)
- **Why:** the portal must move each engine into its own memory group right after it starts and before it reads anything (W-1). `IEngineProcess` gives streams, `Exited` and `Kill`, but not the process, and copying the kit's start code would split it in two places.
- **The change (host kit only; the platform contract is unchanged):** `ProcessParseEngineHost.AfterStart` (`Action<Process>`, init-only).
  - It is called with each engine's process right after it starts (after the Windows job object, on Windows), before the first request is written.
  - If it throws, that engine is ended and its start fails as any failed start does, so the request that wanted it says why. A misplaced engine never runs.
  - The portal: `new ProcessParseEngineHost { Profile = EngineProfile.Portal, AfterStart = p => MoveIntoGroup(p.Id) }`.
- **Proof:** new `EngineAfterStartTests`, 2 of 2:
  - the hook gets the live engine before its first request;
  - a hook that throws ends that engine within 5 s and the start fails with the hook's error.
  - Hosting 202 of 202.

### 123. Patch 45, piece 4: a second launch's hand-over can't hang on a frozen running copy's pipe (D-249 (7), Windows' finding) (14 Dec)
- **The fault (Windows):** `InstanceChannel.TrySend` wrote the files and called `Flush()` with no time limit, and only the reply read had `ackWait`. On Windows a pipe's Flush waits for the reader, so a running copy frozen hard enough not to read held the new launch for good. That blocks proving the D-240 fallback copy.
- **The change:** the whole exchange (write, flush, the one-byte reply) runs together under `ackWait` (6 s). Past it the stream is closed, which ends the blocked call, and the launch opens its own window as D-240 intends. A failure inside the exchange is reported as before (false), never thrown.
- **Proof:** `SingleInstanceTests` 21 of 21, among them the frozen running copy (the new launch opens its own window in 5–6 s and the file isn't taken). A Flush that blocks can't be made on Linux's sockets, so Windows' fallback proof is the real check.

### 124. Patch 45, piece 5: the privacy notice's line for the Mac's Local Network prompt (D-148, D-249 (9)) (14 Dec)
- **Why (Mac's M-22 / D-148):** on macOS the system Print panel looks for network printers inside the app, so macOS asks once whether Chuvadi may find devices on the local network. The Mac app's `NSLocalNetworkUsageDescription` says why (Mac, 55bf376); the privacy notice needed the same line.
- **The change:** Mac's exact diff (`docs/mac/foundation/D-148-privacy-notice-mac-printers.patch` on platform/mac): `legal/PRIVACY-NOTICE.txt` gains A2b. The app's Legal page reads the notice from that file (embedded as `Chuvadi.Legal.PRIVACY-NOTICE.txt`), so every host shows it.
- **Proof:** the patch applies as written. Platforms solution 0 warnings; WebUi 61 of 61 (licence and legal texts).

### 125. Patch 45, piece 6: the Find boxes take a word as typed (AT-49, Mobile UI's H-37) (14 Dec)
- **The fault (Android Test AT-49, tablet API 35, Gboard):** typing `burstwordtest` in Find gave "Burstwordtest". The keyboard capitalises the first letter of a field it takes for a sentence. Find is case-insensitive today, so results didn't change, but the box showed what the person didn't type.
- **The change (Mobile UI's exact diff, `docs/mobile-ui/proposal/H37-find-boxes-no-autocapitalize.patch`; shared Ui):** `autocapitalize="off" autocorrect="off" spellcheck="false"` on both Find boxes (a PDF's and a viewer's) and on the shelf's "Search this file…". On the desktop the Find box no longer draws spell-check squiggles.
- **Proof:** new `FindBoxTypingTests`, 2 of 2: every Find box asks for no capitals, corrections or spell-check. The live check is Android Test's AT-49 step.

### 126. Patch 45, piece 7: Split's own "Choose file…" says why a locked file wasn't taken (AT-43, WT-32) (14 Dec)
- **The fault (Android Test AT-43, phone and tablet, 2 of 2):** Split › Choose file… with a file locked by an open password nobody gave left the page saying "Choose a PDF to split.", with no message.
  - The page count failed, as it should, and Split set its status ("Couldn't open that PDF: …").
  - But it drew its status line only once a file was in, so nothing showed.
- **The change (shared Ui, `Split.razor`):**
  - Split's empty state shows its status line too.
  - A file locked with an open password gets WT-32's sentence, the same one the other page operations use: "<file> is locked with a password. Open and unlock it first, then try again." (`ShellService.LockedFirstText`).
  - Other failures keep "Couldn't open that PDF: …".
- **Proof:**
  - new `SplitChooseLockedTests`: a locked file's page count stops with the library's password question, and the words are Android Test's expected ones.
  - new `SplitStatusTests`: the empty state draws the status, and the lock is named. It fails on the old page.
  - The live check is Android Test's AT-43 step.

### 127. Patch 45, piece 8: Find's Enter lands on the match even when its scroll is cut short (AT-37) (14 Dec)
- **The fault (Android Test AT-37, tablet only, R19 1 of 5, R20 3 of 5):**
  - Find a word on page 3 only, swipe a few pages down, type it again and press Enter: the bar says "1/1", but the view stays where the swipes left it.
  - Mobile UI couldn't reproduce it in the preview (6 of 6), so it is the Android WebView's own scroll handling: a smooth scroll on a touch screen can be cut short, by the fling of the swipe before it or by the WebView.
- **The change (shared Ui, `reader.js`):** after `scrollToMatch`'s smooth scroll, the desk waits until it is quiet (at most 1.5 s). If the current match isn't on screen then, it goes there at once (`behavior: 'auto'`) and reports the page as usual. A jump that lands is untouched.
- **Proof:** `tools/PixelProof/at37-find-lands.mjs` (Chromium) puts the match on page 3, the view on page 6, presses Enter, and cuts the smooth scroll short 60 ms in.
  - Before: the match off screen (scrollTop 3518).
  - After: on screen (1979), the same place as an uninterrupted jump.
  - Hosting 202 of 202. The live check is Android Test's AT-37 step on the tablet.

### 128. Patch 45, piece 9: Find's highlight turns with a page the view turns (WT-37) (14 Dec)
- **The fault (Web Test WT-37, Medium):** on a page turned with Rotate page (view only), Find "Line 5:" found 1/13, but the highlight lay at the far left across lines 37–40, drawn as if the page weren't turned. The page's picture is turned (`PageSvg`), but the highlights over it were placed in the unturned page's fractions.
- **The change:**
  - `Core.Documents.ViewTurn.Turn(NormBox, degrees)` maps a box in top-left page fractions to the page shown turned clockwise by 0/90/180/270. It is the same turn `PageSvg` gives the picture: a quarter is `translate(h,0) rotate(90)`, so (x, y) goes to (1−y, x).
  - The Reader's Find highlights go through it with the page's view turn (`RotationFor`). The F-1 extra depth is added first, in the page's own direction.
  - Find's jump measures the highlight on screen, so it follows.
- **Proof:** new `ViewTurnTests`, 3 of 3: unturned unchanged; a quarter puts a top-left line at the right, running down the screen ("the fifth column from the right", as Web Test expects); a half and three quarters; a quarter each way is no turn. Hosting 205 of 205 (`TurnedPageUiTests` follows the new markup, in a second commit). The live check is Web Test's WT-37 step.

### 129. Patch 45, piece 10: the page-operation card's list reads "nothing is left out" (WT-29) (14 Dec)
- **The fault (Web Test WT-29, Low):** in the D-198 card's list, a file that loses nothing read "layered.pdf: none of what is left out", which is hard to read.
- **The change (shared Ui text, `MainLayout.razor`, Web Test's words):** "layered.pdf: nothing is left out". The one-file sentence is unchanged.
- **Proof:** new `PageOpCardWordingTests`.

### 130. Patch 45, piece 11: keys typed straight after Ctrl K keep their order (WT-33) (14 Dec)
- **The fault (Web Test WT-33, Low):** Ctrl K and "layer" typed at once now and then gave "alyer" or "elayr". WebKit did it 2 times in 20 at 30 ms between keys; the portal made it likelier, because the key that opens the bar goes through the server.
- **The cause (Web Test's reading, confirmed):** BUG-02/BUG-10 hold the keys typed while the field opens and put them in a `setTimeout(0)` after it takes the focus. A key typed in that gap went into the field natively first, ahead of the held ones.
- **The change (shared Ui, `shell.js`):** the held keys stay held until they are put in, so a key typed in that gap joins them, in order. The keydown handler hands it to them even though the field already has the focus. Everything else is as before (Backspace and Escape while held, typing over a field that opens with its text selected).
- **Proof:** `tools/PixelProof/wt33-typeahead-order.mjs` (Chromium; WebKit and Firefox aren't installed here) opens the field 40–100 ms into "layer", typed 12 ms apart, 20 tries. Before: 16 of 20, with "rlaye" and "elayr" among the misses. After: 20 of 20. Hosting 206 of 206, WebUi 61 of 61. Web Test's `typeahead_probe.py` in WebKit is the live check.

### 131. Patch 45, piece 12: a page left as its stand-in is asked for again (Mac: "the last of ten files opened at once is never drawn") (14 Dec)
- **The fault (Mac build log, 16 and 18 Nov, three sightings on macOS runners):** ten files handed over at once. The tab on screen (many10.pdf) never drew its page: the "page 1" stand-in, zoom left at 1.000 because the fit was never applied, no error logged, for 20 s.
- **What the code shows:** the page observer asks for a page once, when it comes into the render zone. A request lost on the way was never made again, because the page never leaves and comes back. It can be lost if the document is still opening, or if another tab is active for that moment while ten tabs arrive. The page then stays a stand-in for good. I could not reproduce the exact loss here; this makes the Reader recover from it whatever its cause.
- **The change (shared Ui, `reader.js`):**
  - While the observers are armed, every 1.5 s, a page in the render zone that is still its stand-in is asked for again, up to 3 times per page.
  - A page drawn, or already being drawn, costs nothing: the Reader answers at once (`EnsureRendered`).
  - A page that can't be drawn (damaged) is asked for at most 4 times in all.
  - The timer stops with the observers.
- **Proof:** `tools/PixelProof/page-ask-again.mjs` (Chromium) loses the first request for page 1, and makes page 3 never draw.
  - Before: page 1 never drawn (one request).
  - After: drawn by the second request; page 3 asked for 4 times, then left.
  - Hosting 206 of 206. The live check is Mac's several-files smoke phase on the runners.

### 132. Patch 45, piece 13: the Split status test reads Windows' line endings (14 Dec)
- **Found on this branch's CI (windows-latest only):** `SplitStatusTests` looked for the page's `else` block by a `\n`-joined string. Windows checks out CRLF, so the search missed and the test failed (`length ('-715')`).
- **The change (test only):** the page is read with its line endings made `\n` first.
- **Proof:** the test and its neighbours pass here; Windows CI on the push is the check.

### 133. Took Reader main 5b1efb8: patch 44 merged (PR #38, D-250) (14 Dec)
- **The merge:** a plain merge, no rebase or force. Reader main's code equals this branch's patch 44 state (2f12320a) file for file, so every conflict resolved to this branch: the build log, and `ProcessParseEngineHost` where patch 45's `AfterStart` sits beside patch 44's profile. The merge changes no code here.
- **Patch 45's PR branch** (platform-foundation-45) takes 5b1efb8 the same way, so it opens against main showing only patch 45.

### 134. Patch 46, piece 1: the greeting name is kept with the appearance settings (D-251) (14 Dec)
- **Decision (D-251, as D-247 said):** on the portal the greeting name lives in the person's browser with the appearance settings, not with the session.
- **The change:**
  - `AppearanceSettings.Keys` gains `name` (`UserProfileService.StorageKey`).
  - `UserProfileService` routes its storage through `AppearanceSettings.Route` with the host's `IAppearanceStorage` (an optional parameter, as `ThemeService` and `PreferencesService` have).
  - Desktop hosts are unchanged: their store isn't apart, so everything stays where it was.
- **Proof:** `AppearanceStorageTests`: the key list now includes `name`, and a greeting name set on a host that keeps appearance apart goes to the browser store and not to the session's. Hosting 206 of 206; the profile tests 6 of 6.

### 135. Patch 46, piece 2: the portal's Settings footer says what is kept, "Appearance is saved in this browser" (Web UI N-7 (b), D-250 (1)) (14 Dec)
- **Why:** the footer shows under every Settings page, but on the portal only appearance (and, from piece 1, the greeting name) is kept in the browser. "Saved in this browser" read as if every setting were.
- **The change (Web UI's exact diff, `docs/web-ui/proposal/web-ui-n7-settings-footer-appearance.patch`; Web UI owns the text):** `PlatformText.SettingsSaved` reads "Appearance is saved in this browser" on the portal; the desktop apps keep "Changes save automatically".
- **Proof:** `PortalWordingTests` (Web UI's update), WebUi 61 of 61; Platforms solution 0 warnings.

### 136. Took Reader main 172d177: patch 45 merged (PR #39, D-252) (14 Dec)
- **The merge:** a plain merge. Reader main's code equals this branch's patch 45 state (5d759a11) file for file, so only the build log conflicted; it resolved to this branch. Patch 46's pieces 1 and 2 sit on top unchanged.

### 137. Patch 47, piece 1: an engine document's close counts what it held in the app, as the app's own reader does (Linux finding 8, 36c) (14 Dec)
- **The fault (Linux finding 8, CI x64 on patch 45):** 36c failed. The app kept 102 MB 91 s after closing the 5-sheet drawing, against its 100 MB line, with no memory relief pass.
  - `EngineSession` asked for relief when the bytes it *received* reached 64 MB.
  - The app keeps the drawing as .NET text (two bytes a character) plus its pictures, so a drawing received as somewhat under 64 MB held about 100 MB, and nothing was asked.
- **The change (Linux's option A, its lean):** `EngineSession` counts each page and thumbnail as the app's own reader counts it, the drawing's characters × 2 plus its pictures' bytes. A heavy close asks for the same relief as before; light files stay well under the line.
- **Proof:** new `EngineMemoryTests.A_closed_engine_document_is_measured_as_the_app_holds_it`. Under the old count (the bytes received, about one byte a character) it fails. Hosting 207 of 207. Linux's 36c on CI is the live check.

### 138. Patch 47, piece 2: deep work makes a thread whenever more work waits than threads are free (CI, macOS) (14 Dec)
- **The fault (CI run 49233528618, macos-latest, piece 1):** `DeepWorkTests.Several_documents_can_draw_at_once_up_to_the_limit` failed, "two pieces of work didn't run side by side".
  - `DeepWork` made a new thread only when no thread was idle. A thread just made, or just back from work, counted as idle while the queue held more than it could take, so a second piece of work could wait behind a busy one with a thread to spare.
  - The test also used the shared threads, which every other test's pages keep busy on a loaded runner.
- **The change:** the threads move into `DeepWorkPool`. It makes a thread while more work waits than threads are free, up to the limit (2 to 4, as before); `DeepWork` keeps one shared pool and the same 16 MB stack. Each piece of work still runs in its own frame (MemoryAfterCloseTests).
- **Proof:** the side-by-side test uses a pool of its own, and a new check runs five pieces through a one-thread pool. Core 546 of 556 (10 skipped as before), Hosting 207 of 207, WebUi 61, Mobile 16; Platforms solution 0 warnings.

### 139. Patch 47, piece 3: a VoiceOver press's stand-in mouse pointer neither opens a rail nor keeps capture (M-34, macOS 26, the remaining path) (14 Dec)
- **The fault (Mac Test, diagnostic run 49232918547, event log on c622892b):** this is the path patch 45's frame fix didn't cover.
  - On macOS 26 an Accessibility press on Rectangle arrives as a touch on the icon (over, down), then a stand-in *mouse* pointer at 0,0 (id 1). Its `pointerover` opened the Tools rail (watchRails only ignored touch hovers) and it took pointer capture. The press's pointerless click then selected the tool.
  - macOS 15 then sends a `pointerout` for the stand-in and the rail closes. macOS 26 never does, so the rail stays out and the next real mouse drag on the page (also pointer id 1) never arrives: nothing is drawn.
- **The change (Mac Test's suggestion, shell.js `watchRails` only):** a stand-in is a mouse pointer at 0,0 with no movement that comes within 300 ms of a touch on the same rail.
  - It doesn't open the rail.
  - Any capture it takes is released.
  - Once the press's pointerless click has acted (pointer id -1, no pointer type), the rail is put away.
  - A real mouse is never taken for one: even at 0,0 it has no touch just before it. A keyboard press has no stand-in before it and leaves the rail as it was.
- **Proof (Chromium):**
  - New `tools/PixelProof/m34-stand-in-pointer.mjs` replays the macOS 26 log in order. It fails before this piece (the rail opens at the stand-in and stays open, nothing is released) and passes 5 of 5 after: macOS 26 press, a still mouse with no touch, a real mouse, a mouse moving in the corner, a keyboard press.
  - The M-30 twin-click replays stay 9 of 9, and WT-33 stays 20 of 20.
  - Platforms solution 0 warnings. Core 546 of 556 (10 skipped as before), WebUi 61, Mobile 16, Hosting 207 of 207. One full run had a single `SingleInstanceTests` stalled-launch timing miss under load; it passed on two full reruns and on its own, and nothing it touches changed.
- **Live check:** Mac Test's P26 control step on macOS 26, both variants. Whether WebKit still holds the stand-in pointer down after the release is Apple's side (FB-1 family).

### 140. Patch 47, piece 4: an engine's last words are its own (Android's P-14) (14 Dec)
- **The fault (Android's engine proofs, run 113):** after an engine ended for memory, every later crash of a new engine read "memory" ("it needed too much memory") instead of "stopped". `EngineConnection.LastDyingLine` was kept from the engine before and decided the reason for the next stop. Every host has it (a desktop job-object or RLIMIT stop that writes "Out of memory", then a crash); Android saw it first.
- **The change (Android's exact patch, `docs/android/proposal/P-14-dying-line-per-engine.patch` on platform/android fba6e6ce):** `LastDyingLine = null` when a new engine starts.
- **Proof:** Android's `EngineReasonPerEngineTests` (a memory stop, then a crash; the second reads "stopped"). It fails without the line (Expected "stopped", Actual "memory") and passes with it. Hosting 208 of 208, Core 546 of 556 (10 skipped as before), WebUi 61, Mobile 16; Platforms solution 0 warnings. Android's composition can drop its copy once patch 47 lands.

### 141. Patch 47, piece 5: the command bar's box takes a word as typed too (AT-49 reopened on tablets, Android Test R30) (14 Dec)
- **The finding (Android Test round 30, run 49236843589):** phones pass AT-49 with patch 45's piece 6. On both tablets the box F-03 typed into had `spellcheck="false"` but no `autocapitalize` or `autocorrect`, and it showed "Zephyrine".
- **Why it's this box:** Android Test's `command("Find")` on a tablet taps the smallest visible control whose label starts with "Find". Besides the side bar's "Find (Ctrl F)", that includes the top bar's "Find or do anything (Ctrl K)", which opens the command bar. The command bar's `cmd-in` is the only text box in the Ui with exactly `spellcheck="false"` and neither of the other two. Enter there runs "Find … in this document". A person reaches Find the same way, so the box should behave like the others whichever one the test hit.
- **The change:** `CommandBar.razor`'s input gets `autocapitalize="off" autocorrect="off"`.
- **Proof:** `FindBoxTypingTests` now covers `cmd-in`. Without the change it fails; with it, 3 of 3. Hosting 209 of 209, Core 546 of 556 (10 skipped as before), WebUi 61, Mobile 16; Platforms solution 0 warnings.
- **Still to see (Android Test 30b, which records every visible input's class):** which box the tablets really typed into, and why the count stayed "…" after Enter. If it is the command bar, the Find opened from it is the path to look at.

### 142. Patch 47, piece 6: P-14 without the race: the reason comes from the dying engine's own words (CI, ARM) (14 Dec)
- **The fault (CI run 49256982895, ubuntu-24.04-arm, on piece 5):** `EngineClientTests.A_crash_ends_only_the_engine_is_noticed_at_once_and_open_files_come_back` found `LastDyingLine` empty. Piece 4 cleared it when an engine started, and after a crash the replacement starts at once in the background, so on a quick runner it cleared the line before anyone read it.
- **The change:** `LastDyingLine` goes back to being what the last engine to die said (for the bar's detail and the logs). The reason is now decided from this engine's own dying task (its dying line, or "exited"), which no other engine can touch. P-14's fault stays fixed.
- **Proof:** `EngineReasonPerEngineTests` (Android's), `EngineClientTests` and `EngineMemoryTests`, 18 of 18 three runs running. Hosting 209 of 209, Core 546 of 556 (10 skipped as before), WebUi 61, Mobile 16; Platforms solution 0 warnings.

### 143. Patch 47, piece 7: portal contract items 1 and 2: the engine-death event, and seeding at worker start (Web's W-3 and W-4; coordinator 14 Dec 15:22) (14 Dec)
- **What Web asked (`docs/web/PARSE-PROCESS-NOTES-FOR-FOUNDATION.md` section 4 on platform/web):**
  - Item 1: an event when an engine dies, with the reason, the request and the file it was reading.
  - Item 2: a way to seed the kit at worker start with its back-off state and the refused fingerprints, so a worker that replaces a dead one carries on rather than giving a hostile file fresh tries.
- **The change: `EngineLedger` (Hosting/Engine), one per process.** It's registered `Shared` like `PageImages`, so it stays per process even under the portal's per-connection lifetime. The viewing engine (`EnginePdfReader`, and `EngineViews` through it) and every writing job's engine (`EngineJobRunner`) report to it.
  - **`Died` (item 1):** an `EngineDeath` with when, the reason ("time", "memory", "stopped"), the purpose ("view" or "tool"), the file name, the path, how many times the file has stopped an engine here, and its fingerprint (SHA-256 of the whole file, lower-case hex, as Web's item 6 asked). It is raised off the request's path, after the fingerprint is worked out; a listener that throws is ignored.
  - **`Seed(recentDeaths, refusedFingerprints)` (item 2):** deaths in the last minute count toward the back-off at once (`RecentDeaths` gives them back to hand on); a refused fingerprint (any case) stops its file before it reaches an engine, with the second-stop bar ("This file stops the reader each time…") and no engine started. A file that stops engines twice here joins the refused list too (D-202).
  - The back-off and the stops per file move from each `EngineConnection` into the ledger. So the viewing engine and a job's engine count together, and a job's short-lived engine no longer starts its count at zero. `EngineConnection.RestBeforeStart` and `StopsOf` read the ledger, as before. A connection made without a ledger (tests) gets one of its own.
- **One gap, flagged:** a writing job's request doesn't carry its source path (`IJobEngine.RunJob` takes the file name only), so a job's death has the name but no path or fingerprint. Closing it means the path in `RunJob` and every job's caller in Core; asked of Web whether W-4 needs it now.
- **Proof:** new `EngineLedgerTests` (7):
  - a death is told with reason, purpose, file, times and fingerprint;
  - view and tool engines count on one ledger (the second stop reads 2, and the file is refused after);
  - a refused file never reaches an engine (no start, no stop) while another file still does;
  - a new worker carries on the back-off (3 recent deaths give the 5 s rest; one 5 minutes old doesn't count);
  - a throwing listener doesn't reach the reader;
  - one ledger per process under both lifetimes.
  - `TypedRegistrationTests` lists the new per-process registration. Hosting 216 of 216 (engine tests three runs clean), Core 546 of 556 (10 skipped as before), WebUi 61, Mobile 16; Platforms solution 0 warnings.

### 144. Patch 47, piece 8: a pointer capture taken at 0,0 on a rail is let go, whatever the pointer (M-30 on 15-Intel, with M-34) (14 Dec)
- **The finding (Mac Test, diagnostic run 49253385084, rail event log on c622892b; coordinator's list item 3):** M-30 is back on 15-Intel, intermittently (P26 today 7 passes, 1 fail: run 49238110754). The diagnostic run didn't miss. Its log of a working press shows the VM's two pointers again: a mouse pointer id 1 arriving already pressed, and the **touch** pointer taking capture at x=0, y=0 on the rail button, then one click that passes the M-30 guard. Mac Test's suggestion: the miss and M-34's remaining case share a shape, a capture taken at 0,0 on a rail control with the next real clicks lost, so let go of any capture taken at 0,0.
- **The change (shell.js `watchRails`, on top of piece 3):** `gotpointercapture` also lets go when the capture is taken at 0,0 with no movement on a rail, by any pointer type. Piece 3 only let go of a stand-in *mouse* just after a touch. A real finger or mouse taking capture where it actually is keeps it.
- **Proof (Chromium):** `tools/PixelProof/m34-stand-in-pointer.mjs` gets two more cases, 7 of 7:
  - the 15-Intel shape: the touch's capture at 0,0 is let go and the click still acts. It fails with piece 3 alone.
  - a real touch's capture where it landed is kept.
  - The M-30 replays stay 9 of 9 and WT-33 20 of 20.
- **Live check:** Mac Test offered a runner-only trial before merge. P26 on 15-Intel over several runs, since the miss is about 1 in 5. This is a shared Ui change, so Mobile UI and Web UI should know: touch and real mouse captures are unchanged.

- **14 Dec 16:12, piece 5 is Mobile UI's H-38:** Mobile UI sent the same one line as H-38 (`docs/mobile-ui/proposal/mobile-ui-hooks-22.patch` on platform/mobile-ui 1f7a9621), and the diff is identical. It confirms the tablet's `command("Find")` reaches the top bar's "Find or do anything (Ctrl K)" first. In its preview the command bar's Enter finds 1 of 1 on page 3, so a count that stays "…" on the device would be the command bar's Find on Android; Android Test's 30b decides. CI for pieces 7 and 8 (run 49267252105 on 645f0031): green on every leg, trimmed Release launches included.

### 145. Patch 47, piece 9 (proposed, not on the coordinator's list yet): keys typed straight after Ctrl F wait for the Find box (M-36, 15-Intel) (14 Dec)
- **The finding (Mac Test, NEW-4 in run 49264851389, platform/mac-test 64551dab):** on 15-Intel, ⌘F, a 1.5 s wait, then four key presses 80 ms apart left `ge` in the Find box, twice; macOS 15 kept `page`. The Find bar was already on screen, so the box takes the focus later than it shows, and the first keys went to the page, where they can also be one-key commands.
- **The cause in the Ui:** `OpenFind` draws the bar, yields, then focuses the box from .NET (`_findBoxRef.FocusAsync()`); on a slow machine that round trip is long. Ctrl K and Ctrl B already hold keys typed in that moment (BUG-02, BUG-10, WT-33); Ctrl F didn't.
- **The change (shell.js only):** on a document (`.rdesk` present), Ctrl F calls `expectTyping(FindTypeAheadMs)`, 3 s, because the VM took over 1.5 s. Keys typed before the box takes the focus are held and put in, in order, when it does; the hold ends at that focus, so typing after it is untouched. If no box takes the focus within 3 s, those keys are dropped rather than taken as one-key commands, as with Ctrl K.
- **Proof (Chromium):** new `tools/PixelProof/m36-find-typeahead.mjs`, real shell.js, the box drawn at once and focused 30 ms to 2.4 s later, "page" typed at 80 ms from 0 to 2 s after Ctrl F. Before: 0 of 5 (e.g. "e" in the box and "pag" to the page, the Intel shape). After: 5 of 5, nothing to the page. Typing after the focus is unchanged. WT-33 20 of 20, M-30 9 of 9, the rail proof 7 of 7; Platforms solution 0 warnings, WebUi 61.
- **Not on the coordinator's 15:22 list:** it's a proposal for patch 47. Mac Test's judged case (suite m36, all three runners) is the live check.
- **14 Dec 17:01, Mac Test's judged case changes the picture (run 49270689812 on c622892b):** 15-Intel fails 6 of 6 and macOS 26 and 15 pass 6 of 6. The losses don't depend on the wait: `ge`, `ge` after 0.3 s; `e`, `ge` after 0.8 s; `eg`, `ge` after 1.5 s. Once the letters even came out of order. So a late focus (what piece 9 covers) is at most part of it: letters that reached the box seem to be replaced afterwards, and the reorder points at the box's value being set again while typing goes on. The Mac chat confirms it isn't the host (⌘F isn't a menu command there; the Ui opens the bar and focuses the box).
- **Found while reading the box's handlers, added to piece 9:** `OnFindFocus` checks that nothing has been typed, then awaits the page's selection, then wrote it into the box without checking again, so letters typed during that wait could be replaced. It now checks again after the wait. Test `FindFocusKeepsTypingTests`; Hosting 217 of 217, Core 546 of 556 (10 skipped), WebUi 61, Mobile 16; 0 warnings.
- **Asked of Mac Test, through the coordinator:** an event log of the Find box on 15-Intel. For each key: `document.activeElement` at keydown, the box's value at each `input` event, and the box's value sampled every 10 ms for 2 s. That shows whether the first letters never reach the box (focus, piece 9) or reach it and are overwritten (a render setting the value; the fix would then be in how the box binds). The trial can run on e215a064 or later.

### 146. Took Reader main 52ad1de: patch 46 merged (PR #40, D-253, 18:11 IST) (14 Dec)
- **The merge:** a plain merge. Main's code is patch 46 (platform-foundation-46 38ed5fa9), which this branch already held, so only the build log conflicted; it resolved to this branch. Patch 47's pieces 1–9 sit on top unchanged. Patch 47's PR branch is now based on 52ad1de.

### 147. Patch 47, piece 10: an engine's dying words are recorded before it is ended (P-14, found on the PR branch's test run) (14 Dec)
- **The fault:** on platform-foundation-47's first full test run, Android's `EngineReasonPerEngineTests` failed once (the memory stop read "stopped"). `WatchErrors` ended the engine, then recorded its dying line. Ending it closes its pipe, and the request can see that first. Since piece 6 the reason is read from that engine's own record, so a closed pipe arriving first meant no words to read. The old shared `LastDyingLine` was set before the kill, which is why it never showed.
- **The change:** the line is recorded (`dying.TrySetResult`), then the engine is ended.
- **Proof:** `EngineReasonPerEngineTests` and `EngineLedgerTests` 30 runs each way: 1 failure before, 0 after; then `EngineReasonPerEngineTests`, `EngineLedgerTests` and `EngineClientTests` 60 more runs, 0 failures.
- **D-254 (Arun, 18:13): N-8 (b)**, highlight the words Ctrl F puts in the Find box so typing replaces them. Web UI sends the exact diff with proofs; it lands as the next piece of patch 47.

### 148. Patch 47, piece 11: Find's count shows as soon as the search has its matches (AT-53, and AT-49's count that stayed "…"; coordinator's list item 4) (14 Dec)
- **The finding (Android run 119, platform/android 6cfe0419):** Enter to Find's count on a 12-page file took 4.3–4.9 s on the emulators (harness polling included), the same with and without the engine. So it isn't the engine. My first guess, a fresh writing-job engine per search, was wrong; Android's numbers show it.
- **Measured here:** the search itself (`RedactService.SearchAsync`, in the app, 12 A4 pages of text) takes 107 ms cold and 31–48 ms after. Not the search either.
- **The cause:** `RunFindSearch` kept the count at "…" until `JumpToFindMatch` returned. `scrollToMatch` waits for the match's page to be drawn (up to 1.5–2 s) and then for the smooth scroll to land, which on the emulators is seconds. Android Test's F-03 looked at the count 2 s after Enter, so it saw "…" (AT-49's "the search never finishes").
- **The change:** the count is shown (`_findSearching = false`, a render) the moment the matches are in, before the jump.
- **Proof:** `FindCountShowsAtOnceTests` (the count is set and drawn before the jump; fails without the change). Hosting 218 of 218, Core 546 of 556 (10 skipped), WebUi 61, Mobile 16; 0 warnings. Live check: Android Test's F-03 count after 2 s, and Android's AT-53 timing.

### 149. Patch 47, piece 12: Ctrl F's words from the selection are highlighted, so typing replaces them (N-8 (b), D-254; Web UI's diff) (14 Dec)
- **The decision (Arun, D-254, 18:13):** when Ctrl F fills the Find box from the selection, the words are highlighted, so typing replaces them; Enter still searches the selection.
- **The change (Web UI's exact diff, `docs/web-ui/proposal/web-ui-n8-find-highlights-selection.patch` on platform/web-ui c3d3f03f; Web UI owns it):** reader.js `focusSelect(el)` focuses and highlights in one step. The PDF's Find (`OpenFind`) and the viewers' Find (Word, Excel, Markdown, text) use it when the box was filled from the selection, and the plain focus otherwise. Keys held after Ctrl F (piece 9) go in once the box has the focus with its words highlighted, so they type over them too.
- **Proof:** Web UI's `FindFromSelectionHighlightsTests` (2) and its browser check `find_selection.py` 9 of 9 on the portal (with type-ahead, command bar and rails unchanged, 843 checks). Here: Hosting 220 of 220, Core 546 of 556 (10 skipped), WebUi 61, Mobile 16; 0 warnings.
- **Reported by Web UI with it:** piece 9's held keys cover the PDF's Find only. The viewers' Ctrl F isn't held, because shell.js asks for a document's `.rdesk`. N-9 (the viewers' text can't be selected, so their Find is never filled from a selection) is with Arun.

### 150. Patch 47, piece 13 (held on platform/foundation; not on PR #41 until the coordinator says): deep work looks again once a thread has counted itself busy (Mobile UI's 2-core flake) (14 Dec)
- **The finding (Mobile UI, platform/mobile-ui 12d85153, patch 47 trial):** `DeepWorkTests.Several_documents_can_draw_at_once_up_to_the_limit` failed once in three full runs on a 2-core box (5 of 5 alone).
- **The cause, a race in piece 2's `DeepWorkPool`:** a thread takes its work, then counts itself busy. Work added in between sees that thread still counted free, so `Grow` makes no new thread, and the new work waits for the first piece to end. In the app that's a second document drawing after the first instead of beside it; under the test's barrier it fails.
- **The change:** `RunNext` calls `Grow` again right after counting itself busy, so whichever comes last, the arriving work or the thread's count, sees the true state. At most `MaxThreads` threads, as before. Each piece of work still runs in its own frame (MemoryAfterCloseTests).
- **Proof:** new `DeepWorkTests.Work_that_comes_while_a_thread_is_taking_its_own_gets_a_thread_too` holds a thread in that gap (an internal test hook) while the second piece arrives. Without the re-check it fails (the second piece waits the full 10 s); with it, it passes. Core 547 of 557 (10 skipped as before), Hosting 220, WebUi 61, Mobile 16; full runs clean twice; 0 warnings.
- **Also reported today, both timing on loaded runners and left for patch 48:** Windows `EngineClientTests.A_request_past_its_time…` (4 s line; Web UI) and the Intel VM's `MemoryAfterCloseTests.A_sheet_that_left_the_view_while_drawing…` (20.9 s against 8.2 s for a sheet; Mac, re-run pending).

### 151. Took Reader main 263d085: patch 47 merged (PR #41, D-255, 00:13 IST 15 Dec) (15 Dec)
- **The merge:** a plain merge. Main's code is patch 47 (platform-foundation-47 063d6844) file for file, so only the build log and the two files of held piece 13 (section 150: `DeepWork.cs`, `DeepWorkTests.cs`) conflicted; they resolved to this branch, which is patch 47 plus piece 13.
- **Patch 48 (coordinator, 00:14):** based on 263d085: piece 13 (deep work), M-34's macOS 26 remainder, and M-30 once Mac Test's event log with patch 47 says more. Arun is asleep: the overnight rule applies (questions in this chat with options and a lean; carry on with the lean).

### 152. Patch 48, piece 2: two tests judge against what they measure under the same load (Mac's Intel VM, Web UI's Windows run) (15 Dec)
- **Taken overnight on the lean I gave (b): these go in patch 48, not 47.**
- **`MemoryAfterCloseTests.A_sheet_that_left_the_view_while_drawing_stops_and_the_next_page_starts`:**
  - **Failure (Mac, macOS 15 Intel, run 49303609279; passed on its re-run):** sheet 2 was ready 20.9 s after sheet 1 left, against 8.2 s for a sheet drawn earlier. That's slower than not stopping at all would be, so the VM was starved; the line compared times taken under different loads.
  - **Now:** the test records when sheet 2 actually starts drawing (the render hook) and compares that wait with sheet 2's own drawing time, both under the same load. Stopped, the wait is near 0; not stopped, it is about three quarters of a sheet. The line is 0.4.
  - **Proof it still catches the fault:** with the renderer made to ignore the cancel (a proof-only edit, not kept), sheet 2 started 3,193 ms in and took 3,846 ms, and the test failed. With the code as it is: 3 of 3.
- **`EngineClientTests.A_request_past_its_time_ends_the_engine_and_the_next_one_works`:**
  - **Failure (Web UI, a Windows run on a docs-only commit):** missed its 4 s line once.
  - **Now:** 15 s. The spin is 60 s, so anything well under it still proves that the 800 ms limit ended the request; ending the engine can take seconds on a busy Windows runner.
- **Proof:** Platforms solution 0 warnings; Core 547 of 557 (10 skipped), Hosting 220, WebUi 61, Mobile 16.

### 153. Patch 48, piece 3 (overnight, on Web Test's lean (a), for Arun to confirm): Find opened again comes with the last search's words highlighted (WT-40) (15 Dec)
- **The finding (Web Test, platform/web-test c35a7cc9, DECISIONS-FOR-ARUN item 6):** Ctrl F after a search reopens Find with the old words and the cursor at their end, so typing adds to them ("Line 5:page"). N-8 (D-254) covered only words taken from a selection.
- **The change (Web Test's (a)):** the PDF's Find highlights the box's words when it opens with a last search in it, as it does for a selection (`focusSelect`). The viewers' Find does the same when its box isn't empty. Typing replaces them; Enter searches again. To undo it, revert this piece's two Ui lines.
- **Proof:** new `FindAgainHighlightsTests`. Web UI's `FindFromSelectionHighlightsTests` reads the widened line. Hosting 221 of 221, Core 547 of 557 (10 skipped), WebUi 61, Mobile 16; 0 warnings.
- **15 Dec 00:38, coordinator (Arun's instruction, to save usage):** after this piece, Foundation stops. No new work or runs; check-ins every 60 minutes, looking only, until Arun or the coordinator says resume.

### 154. Patch 48, piece 4: an engine document's close weighs the heap's growth too (Linux finding 8 after patch 47, option A2) (21 Dec)
- **Resumed 21 Dec 15:38 IST** (coordinator, Arun's instruction). Nothing was left half-done at the stop: b36b6ecf was pushed and green.
- **The finding (Linux, platform/linux 155777c8, `FINDINGS-PATCH38-FOR-FOUNDATION.md` section 8, measured on patches 46 and 47):** the relief still never ran for 36c's drawing (count 0 at the close, 30 s and 70 s), and 80 MB of .NET heap stayed after the tab closed (one aggressive collection: 80 → 14 MB). Patch 47's count (the drawing's characters × 2 plus its pictures) comes to under 64 MB for this drawing; the heap holds more (the copies on the way to the page, the Ui's buffers).
- **The change (Linux's option A2, its lean):** an engine session notes the .NET heap at open (`GC.GetTotalMemory(false)`, no collection). At close it passes the growth since then as the second figure to `ReaderMemory.AfterClose`, which already has a 64 MB line for it. Growth from other tabs counts too; at worst one extra relief, spaced by `MemoryRelief.MinGap`.
- **Proof:** new `EngineMemoryTests.A_close_after_the_heap_grew_past_the_line_asks_for_relief_even_when_the_count_is_small` (a light page, 96 MB held while open). It fails without the change and passes with it. Hosting 222 of 222, Core 547 of 557 (10 skipped), WebUi 61, Mobile 16; 0 warnings. Live check: Linux's 36c (relief count after its 30 s wait).

### 155. Patch 48, piece 4 amended: an engine close is heavy from 16 MB counted (Linux finding 8, option B2) (21 Dec)
- **Piece 4 alone wasn't enough (Linux, platform/linux 5c62bfaa, dry run of 92c0c56f):** 36c's relief still didn't run. Linux's trace at the close, five runs: the count (`_received`) was 30 MB every run; piece 4's growth (`GetTotalMemory`) was 40–47 MB; heap size was 57–79 MB. All are under or either side of 64 MB, because background collections free part of the drawing while it is open. A light file counts 0 with 3 MB growth. On scratch, a relief at those figures brought the app back to its starting size (297 → 394 → 295 MB).
- **The change (Linux's lean B2):** `ReaderMemory.AfterEngineClose` (Core) asks for the relief when an engine document's pages counted at least `EngineHeavyBytes`, 16 MB (exact and the same every run; about 2× margin for 36c), or when the heap grew 64 MB or more while it was open (piece 4's measure, kept as a second way in). `EngineSession.Dispose` uses it. The app's own reader keeps `AfterClose` and its 64 MB lines.
- **Proof:** new `EngineMemoryTests.An_engine_close_counting_16_MB_or_more_asks_for_relief_and_a_light_one_does_not` (theory). The heavy case (18.3 MB counted) fails with the old rule ("no relief after 18348351 counted") and passes with B2. The light case (five plain pages) asks for no relief. Hosting 224 of 224, Core 547 of 557 (10 skipped), WebUi 61, Mobile 16; 0 warnings. Live check: Linux's 36c.
- **21 Dec 22:10, Android Test's ask on AT-54 (does patch 47's piece 9 cover or cause it?), answered from shell.js:** Foundation's type-ahead can't double a letter on F-03's path. A hold starts only on the Ctrl K, Ctrl B and Ctrl F keys (Ctrl F only on a document), never on a tap of the rail's Find. And `typeAheadKey` holds only keys whose `key` is one character (or Backspace); on Android the keydown is `"Unidentified"`, so even during a hold those keys are neither held nor put in again. AT-54 stays open on the real-device reading (checklist step 5, the on-screen keyboard), where Mobile UI's lean (Blazor's `oninput` write-back during composition) can show. No code for it yet; if the device confirms composition, options come then (don't write the value back while composing; or a box that only reports its value).

### 156. Patch 48 opened as PR #42 (D-258, 22 Dec 03:10 IST) (22 Dec)
- **Arun opened patch 48 as Reader PR #42** (head c12b865b) and confirmed both calls taken on leans (D-258): WT-40 (a) stays (piece 3); M-34's macOS 26 remainder is a known VoiceOver limitation for this release, with no code. M-30 and AT-54 stay for a later patch once the readings say more.
- Nothing is added to platform-foundation-48 now. When it is merged: a plain merge of Reader main into this branch, logged.

### 157. Took Reader main a14b137: patch 48 merged (PR #42, D-259, 22 Dec 12:42 IST) (22 Dec)
- **The merge:** a plain merge. Main's code is patch 48 (platform-foundation-48 c12b865b) file for file, so only the build log conflicted; it resolved to this branch.
- **Open after 48:** M-30 (needs Mac Test's v7 on Intel with the rail event log); AT-54 (real-device reading). W-17 (Web: engine deaths linked to the file for `EngineViews.Read` and `EngineJobRunner.RunJob`, the gap flagged in section 143) is with Arun.

### 158. Patch 49, piece 1: the viewers' words can be selected, and their Find keeps its words (D-259: N-9 (b) and Linux Test's B-49; Web UI's diff) (22 Dec)
- **The decision (D-259, Arun took both leans):** N-9 (b), a Word, Markdown or text file's words can be selected, so a sentence can be copied and selected words fill Find (RD39, N-8). And the viewers' Find keeps its words when it closes, as the PDF's does, so WT-40 (a) brings them back highlighted. Linux Test's B-49 ("viewer Find forgets the last search", sign-off 2bdce728) is the second half.
- **The change (Web UI's exact diff, `docs/web-ui/proposal/web-ui-d259-viewer-text-and-find-words.patch` on platform/web-ui e7534938, against 25fe4fed; Web UI owns it):**
  - `app.css`: `user-select: text` for `.dv-sheet`, `.mdv-page` and `.sl-t` (not `.sl-n`, the line numbers). The app around them stays unselectable; Excel keeps its own way (D-161).
  - `Reader.Shell.cs` `CloseViewerFind()`: no longer empties `_viewerFindInput`.
  - Tests `ViewerFindKeepsItsWordsTests` and `ViewerTextSelectableTests`, and `app.css` copied into the test's `UiSources`.
- **Proof:** here, Hosting 226 of 226, Core 547 of 557 (10 skipped), WebUi 61, Mobile 16; 0 warnings. Web UI: `viewer_select.py` 27 of 27 (portal desktop and tablet and Windows, three browser engines); `find_selection.py` 18 of 18; sweep 0 of 63 screens changed. Shared Ui change: on touch, a long press now selects words in these viewers, as on PDF pages (Mobile UI to know).

### 159. Patch 49, piece 2: AT-55, the reading place stays when the shell switches phone <-> tablet (22 Dec)
- **The report (Android Test, platform/android-test f5f16b60, rounds 32b and 32c):** when the window crosses 600 dp (split screen, a fold, a small tablet rotating) and the shell switches between phone and tablet, the document sometimes goes back to page 1, or to another page, in the same process. It happened on 3 of 10 shell switches and never on a same-shell resize. Asked of Mobile UI with Foundation.
- **Why (Foundation's code):** the phone and tablet shells hold the Reader in different places in MainLayout, so a shell switch closes one Reader and starts a new one. Three things went wrong:
  1. The new Reader restored the old desk's pixel offset, but the two shells lay the pages out differently. In the preview, page 6 is at 4315 px on the tablet and 3895 px on the phone, so tablet → phone landed on page 7.
  2. `reader.js` is one module shared by both Readers. When the old Reader's `dispose` arrived after the new Reader had set up its desk, it tore down the new desk's scroll report, page drawing and gestures.
  3. The old Reader's last `getScrollTop` read a desk already out of the page, which reads 0, so the place became the top: page 1.
- **The change:**
  - Core `ReaderTab.PlacePage` and `PlaceFraction` hold the reading place in the document's own terms (the page at the view's top edge and how far down it). They are in memory only.
  - `reader.js`: the scroll report also sends that place. A new `restorePlace` puts the view's top edge exactly there, with no lead, so switching back and forth doesn't creep.
  - `getScrollTop` returns -1 for a desk out of the page.
  - `dispose(desk)` leaves the module alone when it now serves another connected desk. Called with no desk (Bench), it tears down as before.
  - `Reader.razor`: a new Reader's first restore goes to the tab's place by page; tab switches inside one Reader keep the pixel offset. Dispose skips a -1 read and passes its own desk to `dispose`.
- **Proof:**
  - **Shell switch** (`tools/PixelProof/at55-shell-switch.js`), driving the preview with a new test-only `POST /__preview/form-factor?ff=phone|tablet` (same process, as a fold does). The checks:
    - the place stays on each of 10 switches;
    - the new desk follows scrolling and draws the page that comes into view;
    - Home and back keeps the place (HO16).
    
    Before: 5 of 21 fail (every tablet → phone switch). After: 21 of 21, and 22 of 22 with HO16, run twice.
  - **Dispose order** (`tools/PixelProof/at55-dispose-order.mjs`): with the new desk set up first and the old desk's dispose late, the new desk still reports its place, the old desk reads -1, and a desk's own dispose still tears it down. Before: 2 of 3 fail (the new desk went silent, and the old desk read 0). After: 3 of 3.
  - **Suite:** both solutions build with 0 warnings. Tests pass twice: Hosting 226, Core 547 of 557 (10 skipped), WebUi 61, Mobile 16.
- **Shared Ui and Linux:** this changes `reader.js` and `Reader.razor`, which every host uses. On desktop the only behaviour change is that coming back to the Reader (Home and back) restores by page instead of by pixel, which lands in the same place.

### 160. Mobile UI's H-39 (AT-55) answered by piece 2; its check passes on piece 2 (22 Dec)
- **Mobile UI's H-39** (platform/mobile-ui 2b64bbcc, `proposal/mobile-ui-hooks-23.patch`) proposed the smaller fix for AT-55: restore the pixel offset, and if that lands on another page, go to the top of the tab's page. Piece 2 (8231b053, pushed before H-39 reached me) already covers this. It goes further in three ways:
  - It keeps the exact line, not only the page (the page plus fraction H-39 named as its "against").
  - It covers the late-dispose race that silenced the new desk.
  - It covers the detached read that gave page 1.
- **Mobile UI's own `shellswitch.py` on piece 2:** the only edit was the preview endpoint name, to `form-factor?ff=`. It ran on an 8-page PDF, page 5, in Chromium. Window first: 0 of 10 switches lost the page. Shell first: 0 of 6 lost it. The page read 5 at 1 s, 4 s and 10 s every time.
- **Preview clash to settle:** both chats added the same test hook to `tests/ChuvadiReader.MobileUi.Preview`, under different names: piece 2's `POST /__preview/form-factor?ff=` and Mobile UI's `POST /__preview/formfactor?to=`. When Mobile UI takes patch 49, it keeps piece 2's hook and points `shellswitch.py` at `form-factor?ff=`.
- **Web UI** (3cb7b4d8) checked piece 2 on the portal: 6 of 6 OK in Chromium, Firefox and WebKit, and 6 of 6 fail without it.

### 161. Patch 49, piece 3: W-17 (D-260), the engine deaths of reads and writing jobs are tied to their file (22 Dec)
- **The decision (D-260, Arun took (a)):**
  - `EngineViews.Read` passes the file's path.
  - `EngineJobRunner.RunJob` fingerprints the job's bytes.
  
  With both, a file that stops those engines is counted and refused too. The options note is `docs/coordination/proposals/W-17-engine-deaths-with-the-file.md`.
- **The change (Hosting only; no Core interface or caller changed):**
  - **Reads:** `EngineViews.Read` sends the read's file with it. That is the top-level `path` of its arguments, which every read has (`PathArgs`, `SignatureArgs`, `SearchFileArgs`, `LockFactsArgs`), or the password key as before. The test caught that the wire writes `path` in camel case.
  - **Jobs that carry their file** (Mark, Outline, Stamp): known by the SHA-256 of those bytes. That is the same value the file on disk gives, so a refusal holds across viewing and jobs both ways.
    - The fingerprint is worked out only when needed: before the job when something is refused, and after a death.
    - New: `EngineLedger.Fingerprint(ReadOnlySpan<byte>)`, `StopsOfPrint`, `IsRefusedPrint`.
    - New: `EngineConnection.SendAsync(..., print)`.
    - `NoteDeath` counts such bytes under their fingerprint. `EngineDeath.FilePath` is then null and `Fingerprint` is set.
  - **Jobs that read the file their request names** (Press and the like, through `path`): known by that path, as a viewed file is.
  - **Compose** (several files) names no single file and stays unlinked.
  - **One limit:** stops are counted per path or per fingerprint, so one stop while viewing plus one in a job with the same bytes doesn't reach "twice" by itself. Once refused either way, the file is refused everywhere.
- **Tests (`EngineLedgerTests`, 6 new tests, 11 cases counting the theory's rows):**
  - a job carrying bytes: stopped twice → refused, fingerprint equal to the file's, the third try starts no engine, and the viewing side refuses the same file;
  - bytes seeded as refused by an earlier worker never start an engine;
  - a job naming its file: counted and refused by path;
  - a read with no password: tied to its file and fingerprint;
  - `PathIn` on six argument shapes.
  
  Without the wiring in `RunJob` and `Read`, 4 of the new tests fail; with it, 18 of 18, run three times.
- **Proof:** both solutions build with 0 warnings. Tests pass twice: Hosting 237, Core 547 of 557 (10 skipped), WebUi 61, Mobile 16.
- **For Web:** a job's death now reaches `Died` with a fingerprint (and a path when its request named one), so the gateway can keep job refusals as it keeps viewing ones.

### 162. Linux finding 9 (the crash test failed 3 of 32 times on patch 49): Foundation's look, lean B (23 Dec)
- **The finding (platform/linux fe99991c):** `EngineClientTests.A_crash_ends_only_the_engine_is_noticed_at_once_and_open_files_come_back` failed in 3 of 32 whole host-kit runs on patch 49, and 0 of 24 on patch 48. All three failures were early (the first runs after a build), with none in the 26 runs since. The failing line wasn't caught. Linux's lean is now B (merge and watch), and it asked whether piece 3 can turn the reopen after a crash into a second stop (A).
- **Can piece 3 cause it? No code path does:**
  - The test crashes the engine with `SendAsync(TestCrash, …)`, which names no path and no fingerprint. The reopen goes through the `EnginePdfReader` session's own open, which piece 3 doesn't touch.
  - Piece 3 changed only `EngineViews.Read` (viewers' reads), `EngineJobRunner.RunJob` and the ledger's new by-fingerprint count, and no file is counted for a death without a path or a print. So the reopen can't be refused or counted as a second stop.
  - The new ledger tests each use their own `EngineLedger`, never `EngineLedger.Shared`, so their deaths can't add to the shared back-off this test runs under.
  
  What they do add is load: about ten short engine starts running alongside it in a parallel test class. That fits failures only in the first, cold runs; the likeliest line is the 5 s "noticed" limit or the dying-line check.
- **Here:** 6 more whole host-kit runs today all pass (237 of 237), making 12 of 12 on patch 49 with the earlier full runs and the PR branch's.
- **Lean B (merge and watch), with Linux.** If CI or a run catches the failing line, the fix is to judge that line against its own load, as patch 48 piece 2 did for two other tests, not to change the engine.

### 163. Patch 49 opened as PR #43 (23 Dec)
- **PR:** Arun opened patch 49 as PR #43 (`platform-foundation-49` = 8891b783, on Reader main a14b137), at 03:36Z on 23 Dec.
- **Checks:**
  - build & test passes on windows-latest, ubuntu-latest and macos-latest;
  - the trimmed Release launch passes on linux-x64;
  - the osx-arm64 launch was cancelled with no runner free, so it has been re-run.

### 164. Patch 50, piece 1: the missing-engine bar (Arun's 22 Dec decision, option B) (24 Dec)
- **The decision:** Windows' build log records it as Arun's decision of 22 Dec, option B. On 24 Dec Arun said to go with Foundation's leans on the pending questions, which makes it patch 50. When the engine is missing on Windows or Linux, Chuvadi shows a bar once, "Chuvadi's protected reader is missing, so a damaged file could close Chuvadi. Reinstall to fix this.", and carries on reading in the app. (A would have fallen back quietly, and C would have refused to read.) `CHVD_NO_ENGINE=1` stays a test switch and shows no bar.
- **Contract (Platform, non-breaking):** a new default member `IParseEngineHost.EngineMissing => false`. Hosts without an engine step (Android, Mac, the preview) read in the app by design and say nothing. Every existing host compiles unchanged.
- **Kit:**
  - `ProcessParseEngineHost.EngineMissing` is true when the engine isn't beside the app, unless `CHVD_NO_ENGINE=1` is set or the profile is the portal's. On the portal, a missing engine on the server is the operator's problem to fix, not something to tell the person reading.
  - `HasEngine` is unchanged.
- **Core:** the new `EngineMissingNotice` is registered with the app's state, so there is one per app. The first document shown after start claims the bar; other tabs never carry it. Hiding it ends it for the run, including in a new window of the same app.
- **Shared Ui (Reader):**
  - The bar floats at the top of the page (`.rengine-missing`, role=alert) with the warn border and a hide button. It shows on every document kind, PDF and view-only alike, on the desktop and the phone/tablet shells.
  - When both bars show, the signature banner moves below it.
- **Leans taken on the details** (all easy to change if Arun prefers otherwise):
  - "Once" means once per run, on the first document. It does not mean once ever, because a missing engine is a broken install, so it should come back at the next start until it's fixed.
  - The bar floats over the page rather than pushing the page down.
- **Tests (`EngineMissingNoticeTests`, 7):**
  - a desktop host with no engine beside it says it's missing;
  - the portal profile never does;
  - `NoParseEngineHost` shows no bar;
  - the first tab only, which keeps it on every render;
  - hidden stays hidden;
  - no bar with the engine there;
  - one notice per app from the kit.
  
  `TypedRegistrationTests` lists the new service after `TabsService` (its guard caught the new registration, as intended).
- **Proof (`tools/PixelProof/engine-missing-bar.js`, preview with `CHVD_PREVIEW_ENGINE` set to an empty folder):**
  - Desktop 1280×800, 9 of 9 checks:
    - the bar says Arun's words, is announced and fits the window;
    - the file still reads, in the app;
    - the other tab has no bar, and back on the first it's still there;
    - hiding removes it, and a new window keeps it hidden.
  - Phone 412×915, 7 of 7: the same checks, plus the bar using the width.
  - No bar with no engine host (1 of 1), or with `CHVD_NO_ENGINE=1` (1 of 1).
  - The first phone run caught the bar squeezed into a tall narrow column (206 px). Fixed with `width: max-content`; it now spans 388 of 412 px.
- **Build:** both solutions build with 0 warnings. Tests: Hosting 244 of 244, Core 547 of 557 (10 skipped).
- **For Linux:** `LinuxParseEngineHost` wraps the kit's host, so it needs one forwarding line, `public bool EngineMissing => _inner.EngineMissing;`. Without it the bar never shows on Linux (the safe side).
- **For Web:** nothing to do. The portal registers its host with `EngineProfile.Portal`, which never shows the bar.
- **For the coordinator:** this changes the shared Ui (a new bar in the Reader) and needs the one Linux line above.

### 165. Patch 50, piece 1 follow-up: the two bars in one column (Mobile UI's heads-up); Linux finding 10, lean A (24 Dec)
- **Mobile UI's heads-up (platform/mobile-ui 80352cff):** on a 412 px phone the missing-engine message wraps to three lines (about 70 px), so `.rsigbanner.below-engine { top: 64px }` would overlap it on a signed file. Mobile UI was right.
- **Fix:** when the missing-engine bar shows, it and the signature banner stand in one column (`.rtopbars`: absolute, top centre, flex column, 8 px gap). The second bar follows the first at whatever height it wraps to. `below-engine` is gone.
- **Without the bar** the signature banner's markup and place are exactly as before, so Mobile UI's phone rules for `.rsigbanner` still apply.
- **Mobile UI's 45 px tap box on `.rrecover-x`** (mobile.css) covers this bar's Hide on touch too. That change is theirs and lands with their merge; nothing changes here.
- **Proof (`engine-missing-bar.js signed`, with the signed fixture F08 opened by `CHVD_OPEN`):**
  - Phone 4/4 and desktop 4/4:
    - both bars show;
    - the signature banner sits 8 px below the bar (phone: bar 66–141, banner 149–181) and fits the window;
    - hiding the bar moves the banner up to exactly where the bar was (66 / 50).
  - The signed file without the bar: no wrapper, and the banner is absolute at 50 px, as before.
  - The earlier runs still pass: desktop 9/9, phone 7/7, no bar 1/1.
  - One proof threshold was wrong on the first run (it measured from the window, not the page area) and was fixed in the proof, not the app.
- **Linux finding 10 (platform/linux 3efd4862):**
  - Linux measured on a scratch build: with the engine deleted, there is no bar on Linux until `LinuxParseEngineHost` passes `EngineMissing` on, and with that line the bar shows.
  - Linux's lean is A: it adds the line, a unit test and a UI step when patch 50 merges.
  - B (dropping the interface default so wrapping hosts fail to build) is Foundation's call.
  - **Foundation's lean: A, with Linux.** B would change the contract for every host: Android, Mac, the portal, the preview and the test hosts would each need a `=> false` line for a member that only matters to the two hosts that ship an engine. Linux's wrapper is the only host that wraps another today, and Linux's step (engine deleted → bar) catches the miss there.
- **Build:** both solutions build with 0 warnings. WebUi 61/61.

### 166. Patch 50, piece 2: AT-56, empty files and non-PDFs say what they are (lean (a), for Arun's confirmation) (24 Dec)
- **The bug (Android Test AT-56, round 32d):** a 0-byte `empty.pdf` and 40 KB of random bytes both got the truncated-PDF page, "This PDF is damaged… Chuvadi can try to rebuild it", with **Try to repair (new copy)**. Neither can be rebuilt, so the words and the button promised something that can't happen. It's shared Ui, so the desktop showed the same page.
- **Options (Android Test's):**
  - (a) tell the three cases apart;
  - (b) word one page for all three and offer repair only for PDF-looking files;
  - (c) leave it.
- **Taken: (a), Android Test's lean and Foundation's.** The words are true and no button is a dead end. This is a behaviour change, so it waits for Arun's confirmation. It's on platform/foundation only, nothing is in a PR yet, and it's one commit to take back if he prefers (b) or (c).
- **Core (TabsService):**
  - On the pool thread, next to `FileStamp.Of` (B-24: the file is touched only there), the open reads at most 1 KB: `FileShapeOf` gives Empty (0 bytes), NotPdf (no `%PDF-` in the first 1024 bytes, the room readers allow for junk before the header) or Pdf.
  - This is used only when the open fails. A PDF that opens never looks at it, and a file it can't read counts as Pdf, so the open's own answer stands.
  - A parse or corruption failure on an Empty or NotPdf file says `This file is empty` / `This isn't a PDF` with Close this tab and Open another. There's no repair, and the library's text stays under Details.
  - The generic failure says the same for those two shapes.
  - Damaged PDFs keep today's page with Try to repair.
- **Tests (`DamagedPdfTabTests`, now 10):**
  - Foundation's own B-11 test `An_empty_file_is_reported_as_damaged` becomes `An_empty_file_says_it_is_empty_not_damaged`. This is the behaviour change, named.
  - New: random bytes say not a PDF; a truncated PDF is still damaged with repair; the file shape over empty, plain text, a header at 0, and a header after junk; a header past 1 KB counts as not a PDF; an unreadable path counts as Pdf.
- **Proof (`tools/PixelProof/at56-not-a-pdf.js`, preview with `CHVD_OPEN` of the three files):** 9/9.
  - empty.pdf says "This file is empty" with no repair;
  - not-a-pdf.pdf says "This isn't a PDF" with no repair;
  - truncated.pdf says "This PDF is damaged" with Try to repair.
  - Close this tab is on all three.
- **Build:** both solutions build with 0 warnings. Tests: Core 555/565 (10 skipped) twice, Hosting 244/244.
- **For Android Test:** R-01 can be re-run against platform/foundation now, or after patch 50 merges.

### 167. Reader main b3edb68 (patch 49, D-261) merged in (25 Dec)
- The Reader coordinator said at 00:56 IST that patch 49 (PR #43, platform-foundation-49 = 8891b783) is merged into Reader main as b3edb68, with all five checks green. Take it the usual way; Linux finding 9 stays on watch.
- It came in with a plain `git merge --no-ff reader/main`. The only conflict was this log: main's copy holds no line that ours lacks, so ours was kept. TabsService.cs and Reader.razor merged on their own with patch 50's pieces 1 and 2.
- After the merge: both solutions build with 0 warnings. Tests: Core 555/565 (10 skipped), Hosting 244/244, WebUi 61/61.

### 168. D-262: AT-56 (a) confirmed; the two new pages offer only Close (25 Dec)
- **The decision:** the Reader coordinator wrote at 02:55 IST that Arun chose AT-56 (a), D-262. An empty file says "This file is empty" and a file with no %PDF header says "This isn't a PDF", **both with only Close**. Damaged PDFs keep today's page. Piece 2 (d00c8ffc) stands as built.
- **One gap against the decision's words, now closed:** d00c8ffc showed those two on the generic error page, which also carries the open-another button ("Open another" / "Fetch…"). Linux noted it on 24 Dec without calling it a finding. D-262 says only Close, so Reader.razor now leaves that button off when `tab.Error` is `EmptyFile` or `NotAPdf`. Every other error keeps both buttons, and damaged PDFs keep Try to repair and Close.
- **Proof (`tools/PixelProof/at56-not-a-pdf.js`, with a new "only Close" check):** 11/11.
  - empty.pdf and not-a-pdf.pdf each show the one button ["Close this tab"].
  - truncated.pdf shows ["Try to repair (new copy)", "Close this tab"].
- **Build:** both solutions build with 0 warnings. WebUi 61/61.

### 169. Patch 50, pieces 3 and 4: D-263 (1), a reload's engine is no death; D-263 (2), Measure's words (25 Dec)
**Piece 3: Web's reload finding (D-263 (1)).**
- **What Web saw:** with patch 49, an ordinary page reload sometimes logged "Engine stopped (stopped)", 4 of 29 runs against 0 of 15 before. The death carried `large-format.pdf`'s fingerprint, so two in a sign-in would refuse a good file. The kit's own ledger also refuses after two in one process, on every platform.
- **Root cause (shared, `EngineConnection`):** the portal's Reader services live per connection (`AppStateLifetime.PerConnection`). A reload ends the old connection's scope, and its `EnginePdfReader` disposes its `EngineConnection`. `Dispose` didn't wait for the request in the engine: it sent Quit and killed the process. The request still in the engine (a page of the large-format file being drawn) then saw its engine gone and took the death path: `Stops++`, `NoteDeath(…, path)` (counted against the file, Died event, back-off), a replacement started, and `EngineStoppedException`.
  - So an engine **ended on purpose by its owner** was counted as a crash.
  - PDF requests carried their path before patch 49 too. Patch 49 made the race more likely, not possible: a request in flight at the old scope's end is what patch 49's reload timing makes more frequent.
- **Fix (7 lines):** `_disposed` is volatile and set before the kill. A request whose engine went while `_disposed` is set ends as `OperationCanceledException` ("closed with its owner"), with no count against the file, no Died event, no back-off and no replacement.
  - A real crash, a time-out or a memory stop is unchanged, because those happen with `_disposed` false.
  - The desktop gains the same at app close.
- **Tests (`EngineEndedOnPurposeTests`, 4, against the real engine program):**
  - an engine ended by its owner mid-request is no death (view and tool engines): not `EngineStoppedException`, no stops, no Died, not refused;
  - twice ended on purpose, a good file with a fingerprint still opens, not refused;
  - real crashes still count, and two refuse the file.
  - **Before the fix, 3 of 4 fail**, including the good file refused after two. After it, 4 of 4, three runs.
- **On the portal (Web's own recipe `tests/web-e2e/reload.py`, on a scratch merge of Web d56ea67f + Reader main b3edb68, not pushed, headless Chromium):**
  - **Quiet machine:** patch 49 gave 0 deaths in 38 runs, so the race is rare here.
  - **Three busy loops on two cores (Web's runs were on a busier machine):** patch 49 gave 10 deaths in 24 runs. **With the fix: 0 deaths in 40 runs.**
  - In 2 of the 40 fixed runs, one check, "the old connection's page image is freed", still got 200 when its 20 s wait ran out under that load. 0 of 24 on patch 49 failed that check.
  - The fix doesn't touch closing or images (`TabsService.Dispose` → `Release` closes sessions as before). The portal log of that run shows the gateway itself straining ("Worker … didn't answer: Error while copying content to a stream"), so it reads as load. It's flagged for Web to confirm with its recipe on its own machine.
- **For Web:** take patch 50 and re-run `reload.py`. Patch 49 can then go to the portal (D-263 (1)'s hold).

**Piece 4: Measure's words (D-263 (2), Windows Test).**
- MeasureCard's empty state says "Click two points on the page to measure." instead of "Drag across the page to measure." Dragging is not added. Guard: `MeasureWordsTests`.
- Windows Test's FYI (area measuring is in code but unreachable) is noted with no decision.

- **Build:** both solutions build with 0 warnings. Tests, twice: Core 555/565 (10 skipped), Hosting 249/249, WebUi 61/61.

### 170. Patch 50, pieces 5 and 6: D-264 (1) Del/Backspace remove the selected mark; D-264 (2) Copy all says hidden parts were copied; (3) design for Arun (25 Dec)
- **D-264**, from the Reader coordinator at 03:59 IST, covers three shared-Ui items from Windows Test's manual work.
- **Piece 5, (1) Mark's Del and Backspace:**
  - reader.js reads Del or Backspace after its text-field guard. Only when a mark is selected (`.mk-layer .sel`) does it call the Reader's new `DeleteSelectedMark`, which removes the selected text box, shape or image with an undo step (`MkSnap`), as the card's Delete does.
  - With the caret in a text box, Backspace still edits its words.
  - Tests: `MarkDeleteKeyTests` (2): the key is read after the guard, and the Reader removes with an undo step.
  - Proof (`tools/PixelProof/mark-delete-key.js`, desktop preview): 9/9.
    - Delete removes a selected rectangle, Ctrl+Z brings it back, and Backspace removes it too.
    - In a text box being typed in, Backspace edits "Hello" to "Hell" and the box stays.
    - Let go of with Escape, the selected box is removed by Delete, and Ctrl+Z brings it back with its words.
  - **Gap:** the "nothing selected" step didn't get a truly unselected page in the preview (the click landed with a mark still selected). The Reader's own check (`else return`) covers that case in code.
- **Piece 6, (2) Excel Copy all:**
  - It still copies everything the file holds.
  - `WorkbookView.HasHiddenParts` (hidden sheets, rows or columns) makes its message "Copied all text, hidden rows, columns and sheets included". A workbook with nothing hidden says "Copied all text" as before.
  - `ViewerBase.CopiedAllMessage`, overridden by XlsxView, feeds `CopyAllViewerText`.
  - Tests: `CopyAllHiddenTests` (2), on layout.xlsx (a hidden row, column and sheets, all in the copied text) and a plain workbook.
- **(3) Width in Word and Excel:** options and leans are in `docs/coordination/proposals/D-264-3-width-in-word-and-excel.md`: Word W-A (page width on screen, text reflows) and Excel X-A (Narrow fits the sheet to the window, Normal is the file's widths, Wide fits each column to its content). The lean is patch 51 once Arun chooses.
- **Build:** both solutions build with 0 warnings. Tests: Core 557/567 (10 skipped), Hosting 251/251, WebUi 61/61.
- **For the coordinator:** a shared Ui change (Mark keys and Copy all's message).
