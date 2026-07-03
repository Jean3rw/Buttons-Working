# Buttons

An Android app that pairs exactly two devices and lets them send end-to-end
encrypted messages, relayed through a small server that never sees plaintext.

## How it works

- **Pairing**: one device generates a pairing code + QR (`buttons://pair?id=...&code=...`).
  The other device scans/enters it within 5 minutes. Each device generates its
  own X25519 identity keypair locally (secret key never leaves the device) and
  the relay only ever sees public keys. Once two devices have joined a pair,
  the relay refuses a third.
- **Encryption**: `Buttons.Crypto.MessageCrypto` wraps libsodium's `crypto_box`
  (X25519 + XSalsa20-Poly1305). Wire format is `base64(nonce[24] || ciphertext+tag)`.
  There's a short "safety code" (hash of both public keys) shown on both
  screens right after pairing, so the two users can visually confirm no one
  intercepted the key exchange.
- **Relay**: `Buttons.Relay` is a minimal ASP.NET Core API that stores/forwards
  opaque ciphertext blobs. It authenticates devices via a bearer token issued
  at pairing time and never has the keys needed to decrypt anything.
- **Delivery**: while the app is foregrounded it polls the relay every few
  seconds. Waking a backgrounded app via push (Firebase Cloud Messaging) is
  scoped as a follow-up (see M5 below) -- FCM would only ever carry a
  content-free "go check the relay" ping.

No forward secrecy in this version: if a device's secret key is ever
extracted, all past and future traffic for that pair is exposed. A ratchet
(HKDF chain key + periodic re-key) is a deliberate follow-up, not done here,
since a fixed two-device pair doesn't need Signal's full multi-device/group
machinery to get meaningfully more security -- see "Not done yet" below.

## Project layout

```
Buttons.sln
src/
  Buttons.Shared/    Wire-format DTOs shared by the app and the relay
  Buttons.Crypto/    MessageCrypto (crypto_box wrapper) -- platform-agnostic, fully tested
  Buttons.Relay/     ASP.NET Core minimal API (pairing + message mailbox)
  Buttons.App/       .NET MAUI Android app (pairing UI + chat)
tests/
  Buttons.Crypto.Tests/  Round-trip, tamper-detection, safety-code tests
  Buttons.Relay.Tests/   Pairing state machine, message mailbox, persistence-across-restart
```

## Building and running the relay server

Requires the .NET 8 SDK (`apt install dotnet-sdk-8.0` on Ubuntu, or the
installer from Microsoft if that's reachable on your network).

```
dotnet test tests/Buttons.Crypto.Tests
dotnet test tests/Buttons.Relay.Tests
dotnet run --project src/Buttons.Relay
```

By default the relay stores data in a local `relay.db` SQLite file
(`src/Buttons.Relay/appsettings.json` -> `ConnectionStrings:Relay`, defaults
to `Data Source=relay.db` if unset). That's fine for local development. For a
deployed instance, point `ConnectionStrings:Relay` at a **Turso** database
instead (see below) so pairing data survives restarts/redeploys.

## Building and running the Android app

**This could not be built or run in the sandbox this was developed in** --
see "What wasn't verified here" below. On a machine with normal internet
access:

```
dotnet workload install maui-android
dotnet build src/Buttons.App -f net8.0-android
```

Or open `Buttons.sln` in Visual Studio (Mobile Development with .NET
workload) and run `Buttons.App` on an emulator or a physical Android device.

Before it'll actually reach a relay, update the `BaseAddress` in
`src/Buttons.App/MauiProgram.cs` -- it currently points at
`https://10.0.2.2:5001`, which only works against a relay running on the same
machine as the Android emulator (10.0.2.2 is the emulator's alias for the
host's localhost). Point it at your deployed Render URL once you have one.

## Setting up the free-tier accounts (you'll need to do this yourself)

These are third-party sign-ups that need your own credentials -- nothing
here can create them on your behalf.

1. **Render** (relay hosting, free web service, no credit card): create an
   account at render.com, connect this repo, and create a new Web Service
   pointed at `src/Buttons.Relay`. Set the `ConnectionStrings__Relay`
   environment variable to your Turso connection string (see next step).
   Expect a 30-60s cold start after 15 minutes of inactivity on the free tier.
2. **Turso** (persistent storage, free tier, no credit card): create an
   account at turso.tech, create a database, and use the connection details
   it gives you for `ConnectionStrings:Relay` on Render. (The relay's data
   layer currently talks plain SQLite over `Microsoft.EntityFrameworkCore.Sqlite`;
   wiring it to Turso's remote protocol instead of a local file is a small
   follow-up once you have real Turso credentials to test against -- the
   schema is unchanged either way.)
3. **Firebase** (push wake-up pings, free Spark plan, no credit card): create
   a project at firebase.google.com, add an Android app with package name
   `com.buttons.app`, then:
   - Project settings -> Service accounts -> Generate new private key. On the
     relay, set either `Fcm__ServiceAccountJson` (the whole JSON, as a Render
     secret env var) or `Fcm__ServiceAccountJsonPath` (a mounted file path).
     `Buttons.Relay.Services.Fcm.FcmPushNotifier` picks this up automatically
     at startup (`AddPushNotifier` in `Program.cs`) -- no code changes needed,
     and it falls back to a no-op notifier if unset.
   - On the app side, add the `Plugin.Firebase.CloudMessaging` package and
     wire `Buttons.App/Services/Push/FcmService.GetTokenAsync()` to return its
     current token (it currently returns `null`, which just means the app
     relies on foreground polling only). `PairingService` already calls
     `GetTokenAsync()` and registers whatever it returns with the relay at
     pairing time and every app start, so this is the only piece left.

## What wasn't verified here

The sandbox this was built in could not install .NET MAUI's Android
workload: Microsoft's official installer host is blocked by network policy,
and the Ubuntu-packaged `dotnet-sdk-8.0` (used instead, since that installer
was reachable) doesn't ship MAUI at all. So:

- **Verified**: `Buttons.Crypto` and `Buttons.Relay` both build and their
  test suites pass in full (18/18), including a test that proves pairing
  data survives a simulated process restart, and tests that the FCM JWT
  signing / token caching / push payload all behave correctly against a
  faked HTTP handler (no real Google calls made).
- **Not verified**: `Buttons.App` was hand-written to the same conventions as
  a `dotnet new maui` project, but has never actually been compiled. Expect
  to fix small things (a XAML typo, a namespace mismatch, a package version
  bump) the first time you build it with a real MAUI toolchain.
- The `libsodium` NuGet package (a transitive dependency of `Sodium.Core`,
  used by `Buttons.Crypto`) does bundle native binaries for
  `android-arm/arm64/x86/x64`, which is a good sign it'll load correctly on
  device, but this hasn't been exercised on an actual Android runtime.

## Milestones

- [x] M0 -- repo scaffold
- [x] M1 -- relay server (pairing + messages), tested, persistence-across-restart proven
- [x] M2 -- crypto library, tested (round-trip, tamper detection, wrong-key rejection)
- [x] M3/M4 -- MAUI app: pairing UI (QR + scanner + safety code), chat UI, foreground polling
- [x] M5 (relay side) -- `FcmPushNotifier` sends real FCM HTTP v1 wake pings once a service account is configured; tested with a faked HTTP handler (JWT signing, token caching, content-free payload)
- [ ] M5 (app side) -- `FcmService.GetTokenAsync()` needs `Plugin.Firebase.CloudMessaging` wired in once you have a Firebase project; `PairingService` already calls it and registers tokens with the relay
- [ ] M6 -- polish: delivery receipts, retry/backoff UI, app lock, rate limiting
- [ ] M6b -- forward secrecy ratchet (explicitly out of scope for v1)

iOS is out of scope for now: real push notifications and any distribution
beyond a 7-day self-signed build require Apple's $99/year Developer Program,
which conflicts with the "no subscriptions" goal for this project.
