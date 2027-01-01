# Manual testing: the portal redesign on real devices

Phases 2.5 and 3 are built and the suite is green, but a passing suite cannot
tell you whether two KOReader devices actually sync through this. This is the
list of what that takes, what has already been confirmed, and what has not.

Sized for short sessions: each group below is roughly one sitting, and the
groups are independent apart from the order inside them.

**Running it:** `./run-local.sh` — binds the LAN so devices can reach it and
points `Portal__BaseUrl` at this machine's address, which `dotnet run` alone
does not. `./run-local.sh --fresh` starts from an empty database.

**The log** is whatever terminal that runs in. `SyncTrace__Enabled` is on, so a
request that reaches no endpoint at all still appears — that is the one thing
the per-endpoint logging cannot show you (GLOSSARY: Sync Trace).

---

## Confirmed working

Verified 2026-11-09 and 2026-11-16 against an aipaper reader, an Xteink 3 and
an Xteink 4 Pro, the last two running CrossPoint.

- [x] **A push on one device arrives on another** — the point of the whole
      tool. Pushed from the Xteink 3 and pulled it down on both others;
      pushed from the aipaper and pulled it onto the Xteink 4 Pro
- [x] **Regression protection** — `1924aa71…` went to 0.9409 from CrossPoint,
      and two later aipaper pushes at 0.9283 and 0.9315 were recorded without
      being promoted. The Book's progress did not go backwards
- [x] **Observed metadata arrives** — Documents now carry real titles
      ("They return at evening", "OLD MAN'S BEARD"), so at least one device is
      on KOReader 2026.07+ with the setting on
- [x] **Curated metadata outranks observed** — Book 2 carries a hand-typed
      "They Return at evening" over an observed "They return at evening"

- [x] **Fresh install** — 9 migrations onto an empty database, `admin` seeded
      with a Provisional Password and a bcrypt credential, never a bare MD5
- [x] **Forced first-login change** — both accounts went Provisional →
      UserChosen through the portal
- [x] **A Provisional Password blocks sync** — `/users/auth` and
      `PUT /syncs/progress` both 401, and the message names the portal URL
- [x] **Self-registration refused** by default (402)
- [x] **Unauthenticated portal access** redirects to `/login`
- [x] **Changing a password invalidates that User's devices** — observed, and
      exactly what ADR 0006 said would happen to every User once
- [x] **Push from both devices** lands as SyncEvents
- [x] **An unsynced document answers 200 with an empty body** (#41) — this is
      what CrossPoint needs; before it, its sync aborted on the old 502

## Not yet confirmed

### A. Sync actually syncing

Cross-device sync and regression protection are both confirmed above. What is
left is how the regression *reads* in the portal, which only an eye can judge.

- [ ] Open Book `1924aa71…` in the portal. It already holds a real blocked
      regression from testing — the two aipaper pushes behind CrossPoint's
      0.9409. **Only those two** should carry the Progress Regression flag,
      and the pushes that were promoted at the time should not (#38)

### B. Metadata

Arriving and curation works (above). What is left is the absent case and
whether a later push can trample a hand-typed title.

- [x] Book 1 still has **no observed title**, so it should be showing the
      **hint** telling you to switch the setting on for that device — the one
      thing stopping the feature looking broken rather than off
- [x] Push again to a Book you have **curated**, from a device that sends
      metadata. The hand-typed title must survive it (ADR 0007)

### C. Split Books, merging, resets

- [x] Get the same book onto both devices with **different hashes** (convert
      one copy, or rename it if the device hashes by filename) → Split Book flag
- [x] A **merge suggestion** appears — needs title *and* author to match
      exactly, so it depends on B
- [x] The merge takes **two presses**, and afterwards both Documents sit on one
      Book with the furthest-along progress winning
- [x] **Reset progress** on a Document, then push again — the push after a
      reset must **not** be flagged as a regression (#40)
- [x] Reset **twice** on the same Document. Both resets should appear in the
      history, and neither following push should be flagged

### D. More than one reader

- [x] A second User logs in and sees **only their own** Devices and Books
- [x] An **Administrator** cannot see another User's Books anywhere in the
      portal — tenancy is absolute (ADR 0004)
- [x] Users page: create, deactivate, reset a password, promote, demote
- [x] A created User gets a **Provisional Password** and cannot sync until they
      have replaced it
- [x] Deleting **yourself** is refused, and so is removing the **last**
      Administrator

### E. The interface

- [x] Both detail pages at realistic density — several Documents, a long
      history, a reset and a regression in it
- [x] **390px, 768px, 1440px**: no horizontal scrolling, and content fills the
      width rather than sitting in a narrow centred column
- [x] **An ultrawide display (e.g. 5120px)**: on the dashboard, Users, and
      both drill-in pages, the table does not stretch every column apart -
      only the Name/Document column should pick up the surplus width, and a
      Status or Flags cell holding two badges still sits on one line
      ([#62](https://github.com/waynen12/kosync-dotnet/issues/62))
- [x] **Theme toggle** survives navigation between pages
- [x] Switching Devices/Books is a **navigation** — the back button works, and
      it is not a round trip (ADR 0003)
- [x] **Signing out** is one click in the nav with no page in between
      ([#43](https://github.com/waynen12/kosync-dotnet/issues/43)), and lands on `/login`. Hovering the button says what
      signing out does and does not touch — the one thing no test can check is
      whether that tooltip is where a worried User actually finds it
- [x] Signing out from `/change-password` works the same way, which is the
      only copy of the control a Provisional-Password User can reach
- [x] Mistype the password in a device's **sync settings**. KOReader should
      show "Invalid credentials" and nothing suggesting the User does not
      exist ([#42](https://github.com/waynen12/kosync-dotnet/issues/42)) — the
      test pins the sentence, but only a device can show you where KOReader
      puts it

### F. The droplet deploy

**Deployed 2026-12-06** to `https://kosync.notrauto.org`, on the third
attempt — the first two failed, and how they failed is worth keeping below.

**Deploy one proves almost none of the data safety** — nine migrations land
on an empty database, so the fresh-install rule (`DatabaseBackup`,
`DestructiveMigrationGate`) skips both the backup and the gate on it, the
same way it already does for `run-local.sh --fresh` above. **Deploy two,
onto a database that already holds real history, is the first deploy that
actually exercises either mechanism** — an uneventful first deploy is not
evidence that either one works (ADR 0009).

- [x] **Certificate issued over TLS-ALPN-01** with port 80 firewalled shut,
      exactly as the survey predicted: `CN=kosync.notrauto.org`, Let's
      Encrypt `YE1`, issued within seconds of Caddy loading the block. No
      firewall change was needed and the HTTP-01 challenge was never usable
- [x] `http://kosync.notrauto.org` **times out** rather than redirecting to
      `https://` — port 80 is firewalled shut at the host, so Caddy never
      gets a request to redirect (README, "reverse proxy"). This is the fact
      that makes a wrong `Portal__BaseUrl` silent: left as `http://`, it
      would not show up as a redirect loop or a certificate error, only as
      a sync refusal naming an address that hangs rather than loads
- [x] **Portal serves over HTTPS** — `/login` answers 200 with a trusted
      certificate
- [x] **Forced first-login change** on the seeded admin (ADR 0006), then a
      second User created through the Users page and signed in
- [x] **Three Devices sync over the internet** — pushed and pulled progress
      across all three. This is the whole point of the tool, now true from
      outside the house
- [ ] After the **second** deploy — the first that lands on a non-empty
      database with a migration pending — a new file appears in
      `<data>/backups/`, named for the UTC instant and the migration it
      precedes. **This is the only item here that still proves nothing has
      been tested**, and it cannot be checked until there is a reason to
      deploy again

#### Deploy two: v2.0.0 to v2.0.1

Run with [redeploy.sh](deploy/redeploy.sh), shipping #60, #61 and #62. Every
step completed, including the reboot.

**Proven:** the container was replaced on a database holding real history,
with every row that existed beforehand still there, and kosync came back
healthy after a droplet reboot (#60).

**Not proven:** the pre-migration backup and the Destructive Migration gate.
No migration was pending, so neither ran. Both wait for a real schema change
(#46).

#### What went wrong the first two times, and why it looked like TLS

Both attempts ended with `https://kosync.notrauto.org` refusing the TLS
handshake: `tlsv1 alert internal error`, `no peer certificate available`.
That reads as a certificate or ACME problem and is not one.

**Caddy aborts the handshake for any SNI it does not serve**, so a hostname
whose block never reached the running config is indistinguishable from a
hostname that was never configured at all. The one-line way to tell: probe a
deliberately nonexistent hostname on the same IP and compare. Identical
behaviour means routing, not ACME.

```
echo | openssl s_client -connect <ip>:443 -servername nosuchhost.notrauto.org 2>&1 \
  | grep -i "peer certificate"
```

The cause was three bugs in `first-deploy.sh`, all since fixed: the reload
named the Caddyfile's **host** path rather than its path inside the
container, the reload's failure was masked because its exit status was read
from a pipeline ending in `sed`, and appending the block and reloading
shared one conditional, so the second run saw the block already in the file
and skipped the reload that had never succeeded. The script now reloads
unconditionally and verifies the hostname against Caddy's admin API, which
is the check whose absence hid all three — **the config on disk and the
config Caddy is running are different things.**

---

## Known limitation: two CrossPoint readers are one Device

Observed 2026-11-16 with an Xteink 3 and an Xteink 4 Pro both running
CrossPoint. The portal shows **one** Device for the two of them.

CrossPoint sends the literal string `crosspoint-reader` as its `device_id`,
the same on every installation, where stock KOReader sends a per-install GUID
(the aipaper's is `FC4C8C61…`). A Device *is* its `device_id` (GLOSSARY:
Device), so two readers reporting the same one are the same Device here.

Nothing the server can do about it: both units also report the display name
`CrossPoint`, so they are indistinguishable on the wire. Worth knowing because
"last synced" for that Device means whichever of the two synced most recently,
and its per-Device progress conflates both.

If CrossPoint exposes an editable device name or id in its sync settings,
setting them differently per reader would separate them. Tracked as
[#44](https://github.com/waynen12/kosync-dotnet/issues/44).

## Known, already raised — don't re-report

Nothing outstanding. #42 — a wrong password answered "User could not be
found" — is fixed; the check for it is in group E above.

## If a device will not sync

In order, because each is cheaper than the next:

1. **Username and password exactly right?** A typo reads as
   `Unauthenticated ... for user [x]` in the log. A password changed in the
   portal invalidates every device holding the old one.
2. **Does the request arrive at all?** With `SyncTrace__Enabled` every request
   is logged, including ones that reach no endpoint. Nothing in the log means
   it never got here — check the address and the port.
3. **Which direction?** A client that pulls before it pushes cannot sync a book
   the server has never been told about. The first interaction with any book
   has to be a push.
