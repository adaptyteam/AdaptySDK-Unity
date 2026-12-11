# Bridge samples from the React Native SDK

These files are the React Native SDK's bridge samples, converted from TypeScript to JSON. Each
file is one RN sample module; each top-level key is the name of the exported constant in that
module, and its value is the wire JSON the RN tests send to or receive from the native side.

`BridgeSamples` (`tests/shared/BridgeSamples.cs`) loads them, and the `*BridgeContractTests`
fixtures play them through `AdaptyNoop.Handler`, one fixture per area: `BridgeContractTests`
(get_flow, installation status, is_activated), `AccountBridgeContractTests`,
`PurchaseBridgeContractTests`, `FlowBridgeContractTests`, `FlowViewBridgeContractTests`,
`StoreBridgeContractTests`, `LegacyOnboardingBridgeContractTests`, and `EventBridgeContractTests`
for the event samples, delivered through the dispatcher to the app's listener. The request sample
is matched against what Unity sends, and the reply sample is decoded by Unity's strict decoder.
Most requests are matched exactly; a partial match (keys the sample names must be there with the
same value, as RN's `expectNativeCall` checks) is kept for `activate`, whose configuration Unity
fills with more keys than RN's sample, and for the legacy `adapty_ui_create_onboarding_view`. Where Unity's request differs from the sample by design,
the test says why next to the adjustment: a flow carries `is_tracking_purchases: false` and
`remote_configs: []`, the contract default and an empty list; `set_fallback` sends no path in the
Editor; `set_integration_identifiers` sends one key per call; `adapty_ui_send_app_message` makes
its own `message_id`.

109 of the 112 samples are played. The other three have nothing in Unity to play them:
`SET_FALLBACK_REQUEST_WITH_ASSET_ID` (Unity's `SetFallback` takes a file name and sends a path on
every platform), and the replies `ADAPTY_UI_OPEN_URL_RESPONSE_SUCCESS` and
`ADAPTY_UI_REQUEST_APP_REVIEW_RESPONSE_SUCCESS`, which answer requests RN has no sample for. All
112 are still validated against the contract below.

Two gates sit beside the contract tests:

- `BridgeSchemaTests` validates every sample against `cross_platform.yaml` as JSON Schema 2020-12:
  a request by its `method`, an event by its `id`, a reply by the request sample it answers. Seven
  RN samples do not conform today (dates without fractional seconds, missing required profile
  fields, a non-UUID `app_account_token`, and the promoted-purchase event); they are listed with
  the reason, and an entry fails once it conforms so the list only shrinks. Six are RN's to fix.
  The promoted-purchase event is the contract's: it is iOS-only, but `AdaptyProduct.Subscription`
  requires Android-only keys too, so no real payload can conform.
- `BridgeCoverageTests` is the counterpart of RN's `scripts/check-bridge-api-test-coverage.js`:
  every request method in the contract is played by a contract test or listed as a known gap
  (`NotYetPlayed`, with an RN sample, or `NoRnSample`). A new contract method fails until it is
  one or the other, and a gap entry fails once it is played. Unlike RN's script, a method counts
  only once a test plays it, not once a sample exists. Every method with an RN request sample is
  played, so `NotYetPlayed` is empty; `NoRnSample` holds the nine RN has no sample for.

Some request samples carry a model of their own rather than the one a reply sample gives
(`LOG_SHOW_FLOW_REQUEST` and `ADAPTY_UI_CREATE_FLOW_VIEW_REQUEST` hold a flow with `products: []`
and no `ui_schema`). Build a round trip from the model inside the request sample, as the
flow and flow view tests do, not from a reply. For a product, which RN's request samples carry
only the request keys of, `BridgeExpect.Model` lays the sample over one of Unity's full response
fixtures.

## Source

- Repository: `adaptyteam/AdaptySDK-React-Native`
- Commit: `c93298bb2bd7ae430a37974d158a8857b7c3c95e` (branch `release/4.6.0`, on `@adapty/core` 4.6.0-dev.717c34c)
- Paths: `src/__tests__/integration/shared/bridge-samples/*.ts` and
  `src/__tests__/integration/adapty-handler/bridge-samples-event-adapty-handler.ts`

`common.ts` is skipped on purpose: it holds RN's camelCase model objects, not wire JSON.

## Refreshing

Do not edit these files by hand. Regenerate them from a checkout of the RN SDK, then review the
diff and record the new commit above. The script leaves the folder holding exactly the modules it
was given, deleting the JSON of a module RN has removed, and fails instead of writing a file when
an `export const` does not come out as a key:

```sh
RN=path/to/AdaptySDK-React-Native/src/__tests__/integration
node tests/tools/import-rn-bridge-samples.js tests/shared/Fixtures/bridge \
  $RN/shared/bridge-samples/*.ts \
  $RN/adapty-handler/bridge-samples-event-adapty-handler.ts
```

A sample that Unity cannot decode after a refresh is a finding, not a fixture to patch: either
Unity's model is behind the contract, or the RN sample is wrong. Check `cross_platform.yaml` to
tell which.
