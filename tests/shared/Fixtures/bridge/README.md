# Bridge samples from the React Native SDK

These files are the React Native SDK's bridge samples, converted from TypeScript to JSON. Each
file is one RN sample module; each top-level key is the name of the exported constant in that
module, and its value is the wire JSON the RN tests send to or receive from the native side.

`BridgeSamples` (`tests/shared/BridgeSamples.cs`) loads them, and `BridgeContractTests` and
`LegacyOnboardingBridgeContractTests` play them through `AdaptyNoop.Handler`: the request sample
is matched against what Unity sends (keys the sample names must be there with the same value;
extra keys Unity sends are allowed), and the reply sample is decoded by Unity's strict decoder.

## Source

- Repository: `adaptyteam/AdaptySDK-React-Native`
- Commit: `536a9737f5695ba65300eaa6035bad0e13c2510d`
- Paths: `src/__tests__/integration/shared/bridge-samples/*.ts` and
  `src/__tests__/integration/adapty-handler/bridge-samples-event-adapty-handler.ts`

`common.ts` is skipped on purpose: it holds RN's camelCase model objects, not wire JSON.

## Refreshing

Do not edit these files by hand. Regenerate them from a checkout of the RN SDK, then review the
diff and record the new commit above:

```sh
RN=path/to/AdaptySDK-React-Native/src/__tests__/integration
node tests/tools/import-rn-bridge-samples.js tests/shared/Fixtures/bridge \
  $RN/shared/bridge-samples/*.ts \
  $RN/adapty-handler/bridge-samples-event-adapty-handler.ts
```

A sample that Unity cannot decode after a refresh is a finding, not a fixture to patch: either
Unity's model is behind the contract, or the RN sample is wrong. Check `cross_platform.yaml` to
tell which.
