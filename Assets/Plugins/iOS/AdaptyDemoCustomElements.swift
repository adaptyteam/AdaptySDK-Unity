import AdaptyUI
import AdaptyUIBuilder
import SwiftUI

/// Draws the `review_card` custom element of a flow. Returning nil for any other type leaves
/// the element to the flow's own fallback.
@MainActor
private struct DemoCustomElements: AdaptyUICustomElementsResolver {
    func view(forType type: String, id: String, context: AdaptyUICustomElementContext) -> AnyView? {
        guard type == "review_card" else { return nil }

        let text = context.attributedString("text")
            ?? AttributedString("Renewed twice already. Support answered as quickly as promised.")
        let author = context.attributedString("author").map { String($0.characters) } ?? "Marta S."
        let rating = min(5, max(0, (context.payloadDictionary?["rating"] as? NSNumber)?.intValue ?? 5))

        return AnyView(
            VStack(alignment: .leading, spacing: 8) {
                Text(String(repeating: "★", count: rating) + String(repeating: "☆", count: 5 - rating))
                    .foregroundColor(.orange)
                Text(text)
                Text("— \(author)")
                    .font(.subheadline.weight(.semibold))
                    .foregroundColor(.secondary)
            }
            .frame(maxWidth: .infinity, alignment: .leading)
        )
    }
}

/// Called once from C# at launch, before any flow is created.
@_cdecl("AdaptyDemoSetCustomElementsResolver")
public func AdaptyDemoSetCustomElementsResolver() {
    Task { @MainActor in
        AdaptyUI.setCustomElementsResolver(DemoCustomElements())
    }
}
