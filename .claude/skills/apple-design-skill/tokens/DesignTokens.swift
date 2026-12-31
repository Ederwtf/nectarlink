// Semantic tokens for SwiftUI. Colors, type and glass are the system's own:
// they follow dark mode, contrast, transparency and text size by themselves.
import SwiftUI

enum Space {
    static let xs: CGFloat = 4
    static let sm: CGFloat = 8
    static let md: CGFloat = 12
    static let lg: CGFloat = 16
    static let xl: CGFloat = 24
    static let xxl: CGFloat = 32
}

enum Radius {
    static let control: CGFloat = 12
    static let card: CGFloat = 20
    static let sheet: CGFloat = 32
    /// The corner of something inside a shape of `outer`, `padding` away from its edge.
    static func inner(_ outer: CGFloat, padding: CGFloat) -> CGFloat { max(6, outer - padding) }
}

extension Animation {
    /// Menus, pages, something that opens: no bounce.
    static let appDefault = Animation.spring(response: 0.35, dampingFraction: 1)
    static let appSheet = Animation.spring(response: 0.35, dampingFraction: 0.86)
    /// A press, a knob, a chip.
    static let appSmall = Animation.spring(response: 0.25, dampingFraction: 0.8)
}

/// Answers the press at once, by scale, or by opacity with Reduce Motion.
struct PressableStyle: ButtonStyle {
    @Environment(\.accessibilityReduceMotion) private var reduceMotion

    func makeBody(configuration: Configuration) -> some View {
        configuration.label
            .scaleEffect(configuration.isPressed && !reduceMotion ? 0.97 : 1)
            .opacity(configuration.isPressed ? 0.85 : 1)
            .animation(.appSmall, value: configuration.isPressed)
    }
}

/// For something custom that floats over content. Never for a cell or a card.
struct FloatingPane: ViewModifier {
    @Environment(\.accessibilityReduceTransparency) private var reduceTransparency
    var radius: CGFloat = Radius.card

    func body(content: Content) -> some View {
        let shape = RoundedRectangle(cornerRadius: radius, style: .continuous)
        if reduceTransparency {
            content.background(.background, in: shape).overlay(shape.strokeBorder(.separator))
        } else if #available(iOS 26, macOS 26, *) {
            content.glassEffect(.regular, in: shape)
        } else {
            content.background(.regularMaterial, in: shape).overlay(shape.strokeBorder(.white.opacity(0.2)))
        }
    }
}

extension View {
    func floatingPane(radius: CGFloat = Radius.card) -> some View { modifier(FloatingPane(radius: radius)) }
}
