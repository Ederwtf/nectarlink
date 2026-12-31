// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
package app.nectarlink.android.ui.theme

import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.compositeOver
import androidx.compose.ui.graphics.luminance
import app.nectarlink.android.ui.PICKED_TAB_FILL
import app.nectarlink.android.ui.settings.SettingsSection
import app.nectarlink.android.ui.settings.tileColor
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotEquals
import org.junit.Assert.assertTrue
import org.junit.Test

/** Glass is only on what floats: the pages and the cards are opaque, neutral, and told apart by their fill. */
class GlassThemeTest {
    private data class Look(val name: String, val dark: Boolean, val black: Boolean)

    private val looks = listOf(Look("light", false, false), Look("dark", true, false), Look("black", true, true))

    private fun scheme(look: Look) =
        (if (look.dark) darkColorScheme(primary = Color(0xFF9FD3A6)) else lightColorScheme(primary = Color(0xFF2E6B3A)))
            .toGlassScheme(look.dark, look.black)

    private fun contrast(a: Color, b: Color): Float {
        val (low, high) = listOf(a.luminance(), b.luminance()).sorted()
        return (high + 0.05f) / (low + 0.05f)
    }

    @Test
    fun `pages, cards and tiles are opaque and each stands out from the one under it`() {
        for (look in looks) {
            val scheme = scheme(look)
            val steps = listOf(scheme.background, scheme.surfaceContainer, scheme.surfaceContainerHigh, scheme.surfaceContainerHighest)
            steps.forEach { assertEquals(look.name, 1f, it.alpha, 0f) }
            steps.zipWithNext().forEach { (under, over) -> assertNotEquals(look.name, under, over) }
            for (surface in steps) {
                assertTrue(look.name, contrast(scheme.onSurface, surface) >= 4.5f)
                assertTrue(look.name, contrast(scheme.onSurfaceVariant, surface) >= 4.5f)
            }
            assertTrue(look.name, contrast(scheme.inverseOnSurface, scheme.inverseSurface) >= 4.5f)
        }
        assertEquals(Color.Black, scheme(looks[2]).background)
    }

    @Test
    fun `the accent stays the colour picked`() {
        assertEquals(Color(0xFF2E6B3A), scheme(looks[0]).primary)
        assertEquals(Color(0xFF9FD3A6), scheme(looks[1]).primary)
    }

    @Test
    fun `the dock's labels read over any page`() {
        for (look in looks) {
            val scheme = scheme(look)
            val tint = scheme.surfaceContainer.copy(alpha = if (look.dark) Tokens.GLASS_BAR_DARK else Tokens.GLASS_BAR_LIGHT)
            for (behind in listOf(Color.White, Color.Black, Color(0xFF2060E0), Color(0xFFE03020))) {
                val bar = tint.compositeOver(behind)
                assertTrue("${look.name} over $behind", contrast(scheme.onSurface, bar) >= 4.5f)
            }
        }
    }

    @Test
    fun `the switch is seen on a card, on and off`() {
        for (look in looks) {
            val scheme = scheme(look)
            assertTrue(look.name, contrast(scheme.outline, scheme.surfaceContainer) >= 3f)
            assertTrue(look.name, contrast(if (look.dark) scheme.surface else Color.White, scheme.outline) >= 3f)
            assertTrue(look.name, contrast(scheme.primary, scheme.surfaceContainer) >= 3f)
        }
    }

    /** Every accent there is to pick, with the look it's for. */
    private fun accents(look: Look): List<Pair<String, Color>> =
        Tokens.bloomSeeds.map { (name, seed) -> "${look.name} $name" to (if (look.dark) seed.dark else seed.light).primary }

    @Test
    fun `a switch that's on shows its knob and stands out, in every accent`() {
        for (look in looks) {
            val scheme = scheme(look)
            for ((name, accent) in accents(look)) {
                val fill = if (look.dark) switchFill(accent) else accent
                assertTrue(name, contrast(fill, scheme.surfaceContainer) >= 3f)
                // A grey accent keeps its own ink on it, which is darker than white would be.
                if (fill != accent || !look.dark) assertTrue(name, contrast(Color.White, fill) >= 3f)
            }
        }
    }

    @Test
    fun `the picked tab's word reads over any page, in every accent`() {
        for (look in looks) {
            val scheme = scheme(look)
            val tint = scheme.surfaceContainer.copy(alpha = if (look.dark) Tokens.GLASS_BAR_DARK else Tokens.GLASS_BAR_LIGHT)
            for (behind in listOf(scheme.background, scheme.surfaceContainer, Color.White, Color.Black, Color(0xFF2060E0), Color(0xFFE03020))) {
                val pill = scheme.surfaceContainerHigh.copy(alpha = PICKED_TAB_FILL).compositeOver(tint.compositeOver(behind))
                for ((name, accent) in accents(look)) {
                    val seen = contrast(accent, pill)
                    assertTrue("$name over $behind: $seen", seen >= 4.5f)
                }
            }
        }
    }

    @Test
    fun `a section's sign is seen on its colour`() {
        for (section in SettingsSection.entries) assertTrue(section.key, contrast(Color.White, section.tileColor) >= 3f)
    }
}
