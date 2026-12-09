# Bridge samples from the React Native SDK

These files are the React Native SDK's bridge samples, converted from TypeScript to JSON. Each
file is one RN sample module; each top-level key is the name of the exported constant in that
module, and its value is the wire JSON the RN tests send to or receive from the native side.

`BridgeSamples` (`tests/shared/BridgeSamples.cs`) loads them, and `BridgeContractTests` and
`LegacyOnboardingBridgeContractTests` play them through `AdaptyNoop.Handler`: the request sample
is matched against what Unity sends, and the reply sample is decoded by Unity's strict decoder.
The match is partial by default, as RN's `expectNativeCall` is (keys the sample names must be
there with the same value; extra keys Unity sends are allowed), and exact for a request that is
nothing but the sample, such as `is_activated`.

Every RN module is imported here so the next tests need no import step, but most samples are not
played yet: 21 of 109. Played so far are `get_flow` and `get_flow_for_default_audience` (5 of the
14 samples in `flow`), `get_current_installation_status` (`installation`), `is_activated` (3 of
the 9 in `activation`), `get_onboarding` and `get_onboarding_for_default_audience`
(`onboarding`), and the onboarding view methods (6 of the 23 in `ui-methods`; no flow view method
yet). A sample no test reads is not evidence that Unity matches it.

Two gates sit beside the contract tests:

- `BridgeSchemaTests` validates every sample against `cross_platform.yaml` as JSON Schema 2020-12:
  a request by its `method`, an event by its `id`, a reply by the request sample it answers. Seven
  RN samples do not conform today (dates without fractional seconds, missing required profile
  fields, a non-UUID `app_account_token`); they are listed with the reason, the fix belongs in RN,
  and an entry fails once it conforms so the list only shrinks.
- `BridgeCoverageTests` is the counterpart of RN's `scripts/check-bridge-api-test-coverage.js`:
  every request method in the contract is played by a contract test or listed as a known gap
  (`NotYetPlayed`, with an RN sample, or `NoRnSample`). A new contract method fails until it is
  one or the other, and a gap entry fails once it is played. Unlike RN's script, a method counts
  only once a test plays it, not once a sample exists.

Some request samples carry a model of their own rather than the one a reply sample gives
(`LOG_SHOW_FLOW_REQUEST` and `ADAPTY_UI_CREATE_FLOW_VIEW_REQUEST` hold a flow with `products: []`
and no `ui_schema`). Build a round trip from the model inside the request sample, as the
create-onboarding-view test does, not from a reply.

## Source

- Repository: `adaptyteam/AdaptySDK-React-Native`
- Commit: `536a9737f5695ba65300eaa6035bad0e13c2510d`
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
