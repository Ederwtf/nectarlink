// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
package app.nectarlink.android.ui.theme

import android.animation.ValueAnimator
import android.app.Activity
import android.graphics.Color as AndroidColor
import android.os.Build
import android.os.SystemClock
import androidx.compose.foundation.background
import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.ColorScheme
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Shapes
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.dynamicDarkColorScheme
import androidx.compose.material3.dynamicLightColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.runtime.DisposableEffect
import androidx.compose.runtime.compositionLocalOf
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableLongStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.drawWithCache
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.compositeOver
import androidx.compose.ui.graphics.colorspace.ColorSpaces
import androidx.compose.ui.graphics.luminance
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.input.pointer.PointerEventPass
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.platform.LocalConfiguration
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.LocalLayoutDirection
import androidx.compose.ui.platform.LocalView
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.LayoutDirection
import androidx.compose.ui.unit.dp
import androidx.core.graphics.ColorUtils
import androidx.core.view.WindowCompat
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.LifecycleEventObserver
import androidx.lifecycle.compose.LocalLifecycleOwner
import app.nectarlink.android.ui.AppLanguage

val LocalReducedMotion = compositionLocalOf { false }
/**
 * Glass: neutral, opaque pages and cards, and glass only on what floats over them (the dock, and
 * the edge of sheets). What it's made of is `themes.glass` in docs/design/tokens.json.
 */
val LocalGlassTheme = compositionLocalOf { false }

/** Glass with nothing to see through, for whoever can't use it: see [rememberSolidGlass]. */
val LocalSolidGlass = compositionLocalOf { false }

/**
 * Hive dark with Pure black on: Hive's own warm blacks ([Tokens.hiveCombBlack]), a quieter
 * comb, and honey hairlines on cards where other looks rely on fill or glow.
 */
val LocalHiveAmoled = compositionLocalOf { false }

/** Hive AMOLED's big honey card (the PC card on Home): deep honey rather than a lit slab. */
internal val HIVE_AMOLED_HERO = Color(0xFF261806)

/** Hive's palette: Wax in light, the comb's charcoal in dark, or its warm blacks with Pure black on. */
internal fun hivePalette(dark: Boolean, amoled: Boolean): Palette = when {
    !dark -> Tokens.hiveWax
    amoled -> Tokens.hiveCombBlack
    else -> Tokens.hiveComb
}

/**
 * Which black Pure black gives, as `generic` (the cool override for Graphite and the Black
 * colour) and `hive` (Hive's warm ramp). Only in dark; never both.
 */
internal fun pureBlack(theme: String, dark: Boolean, amoled: Boolean, isBlackSwatch: Boolean): Pair<Boolean, Boolean> {
    val on = dark && amoled
    val generic = on && (theme == "graphite" || isBlackSwatch) && theme != "hive"
    val hive = on && theme == "hive"
    return generic to hive
}

/** The honey hairline a card draws on Hive AMOLED's black ([alpha] of the primary), or none. */
@Composable
internal fun hiveAmoledEdge(alpha: Float = 0.16f): Color =
    if (LocalHiveAmoled.current) MaterialTheme.colorScheme.primary.copy(alpha = alpha) else Color.Transparent

/** Graphite: cards share the page's colour, so they draw a 1 px outlineVariant border instead. */
val LocalGraphiteTheme = compositionLocalOf { false }
internal val LocalHomeCardColors = compositionLocalOf<HomeCardColors?> { null }

/** True when Android's "Remove animations" (animator duration scale 0) is enabled. */
@Composable
fun rememberReducedMotion(): Boolean {
    var reduced by remember { mutableStateOf(!ValueAnimator.areAnimatorsEnabled()) }
    val lifecycleOwner = LocalLifecycleOwner.current
    DisposableEffect(lifecycleOwner) {
        val observer = LifecycleEventObserver { _, event ->
            if (event == Lifecycle.Event.ON_RESUME) {
                reduced = !ValueAnimator.areAnimatorsEnabled()
            }
        }
        lifecycleOwner.lifecycle.addObserver(observer)
        onDispose { lifecycleOwner.lifecycle.removeObserver(observer) }
    }
    return reduced
}

/** The user's look choices (see Preferences, which also decides a new install's look). */
@androidx.compose.runtime.Immutable
data class Appearance(
    val theme: String = "glass",
    val mode: String = "system",
    val seed: String = Tokens.DEFAULT_SEED,
    /** Bloom/Glass takes its colors from the wallpaper (Android 12+). */
    val dynamicColor: Boolean = true,
    /** True #000000 OLED black surfaces when in dark mode. */
    val amoled: Boolean = false,
    /** Hive's comb breathes and pulses (still with reduced motion or battery saver). */
    val combMotion: Boolean = true,
    /** A preset or exact hex color for the Home device cards, or null to follow the theme. */
    val homeCardSeed: String? = null,
    /** In Arabic and Persian: "" is laid out as the language reads, [LEFT_TO_RIGHT] from the left (#1696). */
    val direction: String = "",
) {
    companion object {
        const val LEFT_TO_RIGHT = "ltr"
    }
}

internal fun normalizeHomeCardHex(input: String?): String? {
    val hex = input?.trim()?.removePrefix("#") ?: return null
    if (hex.length != 6 || hex.any { it !in "0123456789abcdefABCDEF" }) return null
    return "#" + hex.uppercase()
}

@androidx.compose.runtime.Immutable
internal data class HomeCardColors(
    val background: Color,
    val ink: Color,
    val active: Color,
    val inactive: Color,
    val fillInk: Color = ink,
    val exact: Boolean = false,
)

internal fun customHomeCardColors(input: String?): HomeCardColors? {
    val hex = normalizeHomeCardHex(input) ?: return null
    val background = rgbColor(hex.drop(1).toUInt(16))
    val luminance = background.luminance()
    val ink = if (luminance >= 0.17913f) Color.Black else Color.White
    // Layered controls can tint up to 20% of the background.
    val tinted = ink.copy(alpha = 0.20f).compositeOver(background).luminance()
    val contrast = if (ink == Color.Black) (tinted + 0.05f) / 0.05f else 1.05f / (tinted + 0.05f)
    val fillInk = if (contrast >= 4.5f) ink else if (ink == Color.Black) Color.White else Color.Black
    // Offline is clearly dimmer than online: the dot is the same colour either way.
    return HomeCardColors(background, ink, ink, ink.copy(alpha = 0.38f), fillInk, exact = true)
}

internal fun homeCardColors(seed: String?, dark: Boolean): HomeCardColors? {
    val preset = Tokens.bloomSeeds[seed] ?: return customHomeCardColors(seed)
    val palette = if (dark) preset.dark else preset.light
    return HomeCardColors(palette.primaryContainer, palette.onPrimaryContainer, palette.primary, palette.outline)
}

private fun hslTone(hue: Float, sat: Float, lightness: Float): Color {
    val argb = ColorUtils.HSLToColor(
        floatArrayOf(
            hue.coerceIn(0f, 360f),
            sat.coerceIn(0f, 1f),
            lightness.coerceIn(0f, 1f),
        ),
    )
    return Color(argb)
}

private fun rgbColor(rgb: UInt): Color = Color(0xFF00_0000L or (rgb.toLong() and 0xFF_FFFFL))

/**
 * Builds a palette from a `0xRRGGBB` seed color
 * using the shared Rust perceptual tonal palette engine (`app.nectarlink.core.themeSchemeFromSeed`),
 * ensuring identical light and dark schemes on Android and Desktop.
 */
private fun paletteFromSeed(rgb: UInt, dark: Boolean): Palette {
    val ffiScheme = runCatching { app.nectarlink.core.themeSchemeFromSeed(rgb) }.getOrNull()
    if (ffiScheme != null) {
        val role = if (dark) ffiScheme.dark else ffiScheme.light
        return Palette(
            primary = rgbColor(role.primary),
            onPrimary = rgbColor(role.onPrimary),
            primaryContainer = rgbColor(role.primaryContainer),
            onPrimaryContainer = rgbColor(role.onPrimaryContainer),
            secondaryContainer = rgbColor(role.secondaryContainer),
            onSecondaryContainer = rgbColor(role.onSecondaryContainer),
            surface = rgbColor(role.surface),
            surfaceContainerLow = rgbColor(role.surfaceContainerLow),
            surfaceContainer = rgbColor(role.surfaceContainer),
            surfaceContainerHigh = rgbColor(role.surfaceContainerHigh),
            surfaceContainerHighest = rgbColor(role.surfaceContainerHighest),
            onSurface = rgbColor(role.onSurface),
            onSurfaceVariant = rgbColor(role.onSurfaceVariant),
            outline = rgbColor(role.outline),
            outlineVariant = rgbColor(role.outlineVariant),
        )
    }

    val r = ((rgb shr 16) and 0xFFu).toInt()
    val g = ((rgb shr 8) and 0xFFu).toInt()
    val b = (rgb and 0xFFu).toInt()
    val hsl = FloatArray(3)
    ColorUtils.RGBToHSL(r, g, b, hsl)
    val h = hsl[0]
    val s = hsl[1].coerceIn(0.36f, 0.88f)
    val seedLuma = (0.2126f * r + 0.7152f * g + 0.0722f * b) / 255f
    val secondaryHue = (h + 24f) % 360f
    val neutralS = (s * 0.24f).coerceIn(0.08f, 0.20f)
    val variantS = (s * 0.36f).coerceIn(0.14f, 0.30f)
    val contrastBoost = (seedLuma - 0.5f) * 0.04f

    return if (dark) {
        Palette(
            primary = hslTone(h, (s * 0.92f).coerceAtLeast(0.55f), (0.78f + contrastBoost).coerceIn(0.74f, 0.84f)),
            onPrimary = hslTone(h, (s * 0.85f).coerceAtLeast(0.45f), 0.15f),
            primaryContainer = hslTone(h, (s * 0.80f).coerceAtLeast(0.45f), (0.27f + contrastBoost).coerceIn(0.22f, 0.32f)),
            onPrimaryContainer = hslTone(h, (s * 0.92f).coerceAtLeast(0.55f), 0.91f),
            secondaryContainer = hslTone(secondaryHue, (s * 0.54f).coerceAtLeast(0.30f), 0.26f),
            onSecondaryContainer = hslTone(secondaryHue, (s * 0.72f).coerceAtLeast(0.42f), 0.89f),
            surface = hslTone(h, neutralS, 0.07f),
            surfaceContainerLow = hslTone(h, neutralS, 0.05f),
            surfaceContainer = hslTone(h, neutralS, 0.11f),
            surfaceContainerHigh = hslTone(h, neutralS, 0.16f),
            surfaceContainerHighest = hslTone(h, neutralS, 0.21f),
            onSurface = hslTone(h, neutralS, 0.92f),
            onSurfaceVariant = hslTone(h, variantS, 0.79f),
            outline = hslTone(h, variantS, 0.56f),
            outlineVariant = hslTone(h, variantS, 0.28f),
        )
    } else {
        Palette(
            primary = hslTone(h, (s * 0.88f).coerceAtLeast(0.52f), (0.34f - contrastBoost).coerceIn(0.28f, 0.40f)),
            onPrimary = Color.White,
            primaryContainer = hslTone(h, (s * 0.88f).coerceAtLeast(0.50f), 0.88f),
            onPrimaryContainer = hslTone(h, (s * 0.85f).coerceAtLeast(0.45f), 0.13f),
            secondaryContainer = hslTone(secondaryHue, (s * 0.56f).coerceAtLeast(0.30f), 0.89f),
            onSecondaryContainer = hslTone(secondaryHue, (s * 0.62f).coerceAtLeast(0.34f), 0.14f),
            surface = hslTone(h, neutralS, 0.98f),
            surfaceContainerLow = hslTone(h, neutralS, 0.95f),
            surfaceContainer = hslTone(h, neutralS, 0.93f),
            surfaceContainerHigh = hslTone(h, neutralS, 0.90f),
            surfaceContainerHighest = hslTone(h, neutralS, 0.87f),
            onSurface = hslTone(h, neutralS, 0.10f),
            onSurfaceVariant = hslTone(h, variantS, 0.27f),
            outline = hslTone(h, variantS, 0.46f),
            outlineVariant = hslTone(h, variantS, 0.78f),
        )
    }
}

/** [opposite]: the same look's palette in the other mode, for what sits on an inverse surface (the message bar). */
private fun Palette.toScheme(dark: Boolean, error: Color, opposite: Palette): ColorScheme {
    val base = if (dark) darkColorScheme() else lightColorScheme()
    return base.copy(
        primary = primary,
        onPrimary = onPrimary,
        primaryContainer = primaryContainer,
        onPrimaryContainer = onPrimaryContainer,
        secondary = primary,
        onSecondary = onPrimary,
        secondaryContainer = secondaryContainer,
        onSecondaryContainer = onSecondaryContainer,
        tertiary = primary,
        onTertiary = onPrimary,
        tertiaryContainer = secondaryContainer,
        onTertiaryContainer = onSecondaryContainer,
        background = surface,
        onBackground = onSurface,
        surface = surface,
        onSurface = onSurface,
        surfaceVariant = surfaceContainerHigh,
        onSurfaceVariant = onSurfaceVariant,
        surfaceContainerLowest = surface,
        surfaceContainerLow = surfaceContainerLow,
        surfaceContainer = surfaceContainer,
        surfaceContainerHigh = surfaceContainerHigh,
        surfaceContainerHighest = surfaceContainerHighest,
        outline = outline,
        outlineVariant = outlineVariant,
        error = error,
        errorContainer = error.copy(alpha = if (dark) 0.24f else 0.14f).compositeOver(surface),
        onErrorContainer = onSurface,
        inverseSurface = onSurface,
        inverseOnSurface = surface,
        inversePrimary = opposite.primary,
    )
}

/**
 * Bloom in light: the page takes the container's tone and the cards the surface's, so a card
 * stands out from the page and what's on it from the card. The colours are the palette's own,
 * only swapped. In dark the container is already the lighter of the two.
 */
internal fun ColorScheme.withCardsOnPage(): ColorScheme = copy(
    background = surfaceContainer,
    surfaceContainer = surface,
)

/** Glass's own neutral surfaces under the accent of the colour picked, all opaque. */
internal fun ColorScheme.withNeutrals(on: Neutrals, inverse: Neutrals): ColorScheme = copy(
    secondaryContainer = on.secondaryContainer,
    onSecondaryContainer = on.onSecondaryContainer,
    tertiaryContainer = on.secondaryContainer,
    onTertiaryContainer = on.onSecondaryContainer,
    background = on.surface,
    onBackground = on.onSurface,
    surface = on.surface,
    onSurface = on.onSurface,
    surfaceVariant = on.surfaceContainerHigh,
    onSurfaceVariant = on.onSurfaceVariant,
    surfaceTint = on.surface,
    surfaceBright = on.surfaceContainer,
    surfaceDim = on.surface,
    surfaceContainerLowest = on.surface,
    surfaceContainerLow = on.surfaceContainerLow,
    surfaceContainer = on.surfaceContainer,
    surfaceContainerHigh = on.surfaceContainerHigh,
    surfaceContainerHighest = on.surfaceContainerHighest,
    outline = on.outline,
    outlineVariant = on.outlineVariant,
    errorContainer = error.copy(alpha = if (on.surface.luminance() < 0.5f) 0.24f else 0.14f).compositeOver(on.surface),
    onErrorContainer = on.onSurface,
    inverseSurface = inverse.surfaceContainerHigh,
    inverseOnSurface = inverse.onSurface,
)

/** Glass's scheme: [black] takes its true black ramp. */
internal fun ColorScheme.toGlassScheme(dark: Boolean, black: Boolean): ColorScheme = when {
    dark && black -> withNeutrals(Tokens.glassBlack, Tokens.glassLight)
    dark -> withNeutrals(Tokens.glassDark, Tokens.glassLight)
    else -> withNeutrals(Tokens.glassLight, Tokens.glassDark)
}

/**
 * Whether Glass has to be solid: the phone saves power or has blurs turned off, or its owner asked
 * for more contrast. Android has no "reduce transparency" of its own; these are what it does have.
 */
@Composable
internal fun rememberSolidGlass(): Boolean {
    val context = LocalContext.current
    val lifecycleOwner = LocalLifecycleOwner.current
    val saving = rememberPowerSaver()
    var asked by remember { mutableStateOf(wantsSolidGlass(context)) }
    DisposableEffect(context, lifecycleOwner) {
        val observer = LifecycleEventObserver { _, event ->
            if (event == Lifecycle.Event.ON_RESUME) asked = wantsSolidGlass(context)
        }
        lifecycleOwner.lifecycle.addObserver(observer)
        onDispose { lifecycleOwner.lifecycle.removeObserver(observer) }
    }
    return saving || asked
}

/**
 * Contrast raised in the phone's settings (Android 14+), high contrast text, or blurs turned off
 * (12+). Not `isCrossWindowBlurEnabled`: it's also off on phones that draw this glass well.
 */
internal fun wantsSolidGlass(context: android.content.Context): Boolean {
    val contrast = Build.VERSION.SDK_INT >= Build.VERSION_CODES.UPSIDE_DOWN_CAKE &&
        (context.getSystemService(android.app.UiModeManager::class.java)?.contrast ?: 0f) > 0f
    val resolver = context.contentResolver
    // Neither has a public name; one that can't be read counts as not asked for.
    val text = runCatching { android.provider.Settings.Secure.getInt(resolver, "high_text_contrast_enabled", 0) == 1 }
    val noBlurs = runCatching { android.provider.Settings.Global.getInt(resolver, "disable_window_blurs", 0) == 1 }
    return contrast || text.getOrDefault(false) || noBlurs.getOrDefault(false)
}

/**
 * Stock accents that some skins (Samsung One UI with its "Color palette" option off)
 * report from `system_accent1_*` regardless of the wallpaper.
 */
private val STOCK_SYSTEM_ACCENTS = setOf(0xFF697E9B.toInt(), 0xFF006782.toInt())

/**
 * The wallpaper's primary color as an `0xRRGGBB` seed, kept current through
 * [android.app.WallpaperManager.OnColorsChangedListener]. Null when disabled or unavailable.
 */
@Composable
private fun rememberWallpaperSeed(enabled: Boolean): UInt? {
    val context = LocalContext.current
    var seed by remember { mutableStateOf<UInt?>(null) }
    DisposableEffect(context, enabled) {
        if (!enabled || Build.VERSION.SDK_INT < Build.VERSION_CODES.S) {
            seed = null
            return@DisposableEffect onDispose { }
        }
        val wm = context.getSystemService(android.app.WallpaperManager::class.java)
        fun read(colors: android.app.WallpaperColors?): UInt? =
            colors?.primaryColor?.toArgb()?.let { (it.toLong() and 0xFF_FFFFL).toUInt() }
        seed = runCatching {
            read(
                wm?.getWallpaperColors(android.app.WallpaperManager.FLAG_SYSTEM)
                    ?: wm?.getWallpaperColors(android.app.WallpaperManager.FLAG_LOCK),
            )
        }.getOrNull()
        val listener = android.app.WallpaperManager.OnColorsChangedListener { colors, which ->
            if (which and android.app.WallpaperManager.FLAG_SYSTEM != 0) {
                read(colors)?.let { seed = it }
            }
        }
        val handler = android.os.Handler(android.os.Looper.getMainLooper())
        runCatching { wm?.addOnColorsChangedListener(listener, handler) }
        onDispose { runCatching { wm?.removeOnColorsChangedListener(listener) } }
    }
    return seed
}

/**
 * Wallpaper colors: the system's Material You scheme when the device provides a real one,
 * otherwise a scheme built from the wallpaper's own primary color.
 */
@androidx.annotation.RequiresApi(Build.VERSION_CODES.S)
private fun wallpaperScheme(
    context: android.content.Context,
    dark: Boolean,
    error: Color,
    wallpaperSeed: UInt?,
): ColorScheme {
    val systemAccent = runCatching { context.getColor(android.R.color.system_accent1_500) }.getOrNull()
    val systemIsStock = systemAccent == null || systemAccent in STOCK_SYSTEM_ACCENTS
    if (systemIsStock && wallpaperSeed != null) {
        return paletteFromSeed(wallpaperSeed, dark).toScheme(dark, error, paletteFromSeed(wallpaperSeed, !dark))
    }
    return if (dark) dynamicDarkColorScheme(context) else dynamicLightColorScheme(context)
}

/** Applies true #000000 OLED black surfaces and deep contrast containers when in dark + AMOLED mode. */
private fun ColorScheme.toAmoledScheme(): ColorScheme = copy(
    background = Color.Black,
    surface = Color.Black,
    surfaceContainerLowest = Color.Black,
    surfaceContainerLow = Color(0xFF050608),
    surfaceContainer = Color(0xFF0A0B0E),
    surfaceContainerHigh = Color(0xFF111318),
    surfaceContainerHighest = Color(0xFF191C24),
    surfaceVariant = Color(0xFF12141A),
    outlineVariant = Color(0xFF22252E),
)

/** Shapes from the tokens: Glass and Bloom are smoothly rounded, Hive a little firmer, Graphite crisp. */
private fun shapes(graphite: Boolean, glass: Boolean, hive: Boolean) = when {
    hive -> Shapes(
        extraSmall = RoundedCornerShape(6.dp),
        small = RoundedCornerShape(10.dp),
        medium = RoundedCornerShape(14.dp),
        large = RoundedCornerShape(18.dp),
        extraLarge = RoundedCornerShape(24.dp),
    )
    graphite -> Shapes(
        extraSmall = RoundedCornerShape(2.dp),
        small = RoundedCornerShape(3.dp),
        medium = RoundedCornerShape(4.dp),
        large = RoundedCornerShape(4.dp),
        extraLarge = RoundedCornerShape(6.dp),
    )
    // Fields take the first, menus and chips the second, questions and sheets the last.
    glass -> Shapes(
        extraSmall = RoundedCornerShape(14.dp),
        small = RoundedCornerShape(18.dp),
        medium = RoundedCornerShape(20.dp),
        large = RoundedCornerShape(26.dp),
        extraLarge = RoundedCornerShape(34.dp),
    )
    else -> Shapes(
        extraSmall = RoundedCornerShape(8.dp),
        small = RoundedCornerShape(12.dp),
        medium = RoundedCornerShape(16.dp),
        large = RoundedCornerShape(20.dp),
        extraLarge = RoundedCornerShape(28.dp),
    )
}

/**
 * What a Glass switch is filled with while it's on, in the dark: the accent, dark enough that a
 * white knob is seen on it. A grey one stays as it is, or on would look like off.
 */
internal fun switchFill(accent: Color): Color {
    val most = maxOf(accent.red, accent.green, accent.blue)
    val least = minOf(accent.red, accent.green, accent.blue)
    val light = accent.luminance()
    if (most - least < 0.08f || light <= SWITCH_LUMINANCE) return accent
    val linear = accent.convert(ColorSpaces.LinearSrgb)
    val share = SWITCH_LUMINANCE / light
    return Color(linear.red * share, linear.green * share, linear.blue * share, 1f, ColorSpaces.LinearSrgb).convert(ColorSpaces.Srgb)
}

/** White on this light a colour has a contrast of 3.2 to 1. */
private const val SWITCH_LUMINANCE = 0.278f

/** Glass's switch: solid, the accent when on and a grey seen on any card when off, its knob white. */
@Composable
fun nectarSwitchColors(): androidx.compose.material3.SwitchColors {
    val scheme = MaterialTheme.colorScheme
    return if (LocalGlassTheme.current) {
        val dark = scheme.surface.luminance() < 0.5f
        val on = if (dark) switchFill(scheme.primary) else scheme.primary
        androidx.compose.material3.SwitchDefaults.colors(
            checkedThumbColor = if (dark && on != scheme.primary) Color.White else scheme.onPrimary,
            checkedTrackColor = on,
            checkedBorderColor = Color.Transparent,
            uncheckedThumbColor = Color.White,
            uncheckedTrackColor = scheme.outline,
            uncheckedBorderColor = Color.Transparent,
        )
    } else {
        androidx.compose.material3.SwitchDefaults.colors()
    }
}

/**
 * The app's theme. `backdrop`: this is the app's main window, which draws the
 * theme's background itself (and Hive's comb on it); other screens keep a
 * plain opaque background.
 */
@Composable
fun NectarlinkTheme(
    appearance: Appearance = Appearance(),
    mediaSeedColor: UInt? = null,
    backdrop: Boolean = false,
    content: @Composable () -> Unit,
) {
    val dark = when (appearance.mode) {
        "light" -> false
        "dark" -> true
        else -> isSystemInDarkTheme()
    }
    val graphite = appearance.theme == "graphite"
    val glass = appearance.theme == "glass"
    // Hive keeps its own honey: no wallpaper, artwork or phone colors.
    val hive = appearance.theme == "hive"
    val isBlackSwatch = !appearance.dynamicColor && appearance.seed == "black"
    // Hive takes its own warm blacks from the palette, not the cool override.
    val (amoledActive, hiveAmoled) = pureBlack(appearance.theme, dark, appearance.amoled, isBlackSwatch)
    val error = when {
        hive -> if (dark) Tokens.hiveCombError else Tokens.hiveWaxError
        else -> if (dark) Tokens.errorDark else Tokens.errorLight
    }
    val context = LocalContext.current
    // The settings alone pick the color source. Artwork applies only when the user turned
    // "Media artwork color" on; with nothing playing, it falls back to the wallpaper or preset.
    val artworkSeed = if (!graphite && !hive && appearance.seed == "artwork") mediaSeedColor else null
    val wallpaper = !graphite && !hive && appearance.dynamicColor && Build.VERSION.SDK_INT >= Build.VERSION_CODES.S
    val wallpaperSeed = rememberWallpaperSeed(enabled = wallpaper && artworkSeed == null)
    val baseScheme = when {
        hive -> remember(dark, hiveAmoled, error) {
            hivePalette(dark, hiveAmoled).toScheme(dark, error, hivePalette(!dark, false))
        }
        graphite -> remember(dark, error) {
            if (dark) {
                Tokens.graphiteSlate.toScheme(true, error, Tokens.graphitePaper)
            } else {
                Tokens.graphitePaper.toScheme(false, error, Tokens.graphiteSlate)
            }
        }
        artworkSeed != null -> remember(artworkSeed, dark, error) {
            paletteFromSeed(artworkSeed, dark).toScheme(dark, error, paletteFromSeed(artworkSeed, !dark))
        }
        wallpaper && Build.VERSION.SDK_INT >= Build.VERSION_CODES.S -> remember(context, dark, error, wallpaperSeed) {
            wallpaperScheme(context, dark, error, wallpaperSeed)
        }
        else -> remember(appearance.seed, dark, error) {
            val seed = Tokens.bloomSeeds[appearance.seed] ?: Tokens.bloomSeeds.getValue(Tokens.DEFAULT_SEED)
            if (dark) seed.dark.toScheme(true, error, seed.light) else seed.light.toScheme(false, error, seed.dark)
        }
    }
    val cardPalette = remember(appearance.homeCardSeed, dark) {
        homeCardColors(appearance.homeCardSeed, dark)
    }
    val combBehind = hive && backdrop
    val bloom = !graphite && !glass && !hive
    val targetScheme = remember(baseScheme, glass, bloom, dark, amoledActive, combBehind) {
        val withGlass = when {
            glass -> baseScheme.toGlassScheme(dark, black = amoledActive)
            bloom && !dark -> baseScheme.withCardsOnPage()
            else -> baseScheme
        }
        val withAmoled = if (amoledActive && !glass) withGlass.toAmoledScheme() else withGlass
        // Screens let the comb show through; the window paints the surface under it.
        if (combBehind) withAmoled.copy(background = Color.Transparent) else withAmoled
    }
    val reducedMotion = rememberReducedMotion()
    val powerSaver = rememberPowerSaver()
    val solidGlass = rememberSolidGlass()

    // System bar icons follow the app's theme, which can differ from the system's.
    val view = LocalView.current
    if (!view.isInEditMode) {
        androidx.compose.runtime.LaunchedEffect(view, dark) {
            val window = (view.context as? Activity)?.window ?: return@LaunchedEffect
            WindowCompat.getInsetsController(window, view).apply {
                isAppearanceLightStatusBars = !dark
                isAppearanceLightNavigationBars = !dark
            }
        }
    }
    val assets = context.assets
    val arabic = AppLanguage.readsRightToLeft(LocalConfiguration.current)
    val fonts = remember(assets, arabic) { AppFonts(assets, arabic) }
    val currentShapes = remember(graphite, glass, hive) { shapes(graphite, glass, hive) }
    // Arabic or Persian from left to right: the layout turns, the words read as they always do.
    val leftToRight = appearance.direction == Appearance.LEFT_TO_RIGHT && arabic
    val reading = if (leftToRight) RIGHT_TO_LEFT_FROM_THE_LEFT else TextStyle.Default
    val currentTypography = remember(fonts, graphite, glass, reading) { typography(fonts, graphite, glass).reading(reading) }
    CompositionLocalProvider(
        LocalLayoutDirection provides if (leftToRight) LayoutDirection.Ltr else LocalLayoutDirection.current,
        LocalTextReading provides reading,
        LocalAppFonts provides fonts,
        LocalReducedMotion provides reducedMotion,
        LocalGlassTheme provides glass,
        LocalSolidGlass provides solidGlass,
        LocalHiveAmoled provides hiveAmoled,
        LocalGraphiteTheme provides graphite,
        LocalHomeCardColors provides cardPalette,
        LocalHiveTheme provides hive,
    ) {
        MaterialTheme(
            colorScheme = targetScheme,
            shapes = currentShapes,
            typography = currentTypography,
        ) {
            // The content stays in one place for every theme: calling it from
            // separate branches would rebuild the whole app on a switch to or
            // from Hive, losing state such as the selected tab.
            val touchedAt = remember { mutableLongStateOf(0L) }
            androidx.compose.foundation.layout.Box(
                androidx.compose.ui.Modifier.fillMaxSize().then(
                    if (combBehind) {
                        androidx.compose.ui.Modifier.background(baseScheme.surface).pointerInput(Unit) {
                            // Only notes that there was a touch: whoever it's for still gets it.
                            awaitPointerEventScope {
                                while (true) {
                                    awaitPointerEvent(PointerEventPass.Initial)
                                    touchedAt.longValue = SystemClock.uptimeMillis()
                                }
                            }
                        }
                    } else {
                        androidx.compose.ui.Modifier
                    },
                ),
            ) {
                if (combBehind) {
                    HiveComb(
                        dark = dark,
                        amoled = hiveAmoled,
                        animate = appearance.combMotion && !reducedMotion && !powerSaver,
                        wokenAt = { touchedAt.longValue },
                    )
                }
                content()
            }
        }
    }
}

/** A card's opaque background and its 1 px line, drawn in one pass. Glass's cards are seen by their fill alone. */
fun Modifier.liquidGlassCard(
    cornerRadius: Dp = 24.dp,
    isGlass: Boolean,
    baseColor: Color,
    outlineColor: Color = Color.Transparent,
): Modifier = bentoWell(cornerRadius, baseColor, if (isGlass) Color.Transparent else outlineColor)

/** What sheets and dialogs are drawn on: opaque in every look, so nothing under them shows through the words. */
@Composable
fun glassModalContainerColor(): Color {
    val scheme = MaterialTheme.colorScheme
    return if (LocalGlassTheme.current) scheme.surfaceContainer else scheme.surfaceContainerHigh
}

/**
 * What dims the page under a sheet or a dialog: enough to tell the two apart, and in Glass no more, so
 * the page stays recognizable. Hive AMOLED needs more, black over black.
 */
@Composable
fun glassModalScrimColor(): Color = when {
    LocalGlassTheme.current -> Color.Black.copy(
        alpha = if (MaterialTheme.colorScheme.surface.luminance() < 0.5f) Tokens.GLASS_SCRIM_DARK else Tokens.GLASS_SCRIM_LIGHT,
    )
    LocalHiveAmoled.current -> Color.Black.copy(alpha = 0.72f)
    else -> Color.Black.copy(alpha = 0.38f)
}

/** A filled block with an optional 1 px line, drawn in one pass: cards, and the wells inside them. */
fun Modifier.bentoWell(
    cornerRadius: Dp = 16.dp,
    fillColor: Color,
    borderColor: Color = Color.Transparent,
): Modifier = this.drawWithCache {
    val r = cornerRadius.toPx()
    val cr = CornerRadius(r, r)
    val strokePx = 1.dp.toPx()
    val halfStroke = strokePx * 0.5f
    val topLeftOffset = Offset(halfStroke, halfStroke)
    val insetSize = Size(
        (size.width - strokePx).coerceAtLeast(0f),
        (size.height - strokePx).coerceAtLeast(0f),
    )
    val strokeStyle = Stroke(width = strokePx)
    onDrawBehind {
        drawRoundRect(color = fillColor, cornerRadius = cr)
        if (borderColor.alpha > 0f) {
            drawRoundRect(
                color = borderColor,
                topLeft = topLeftOffset,
                size = insetSize,
                cornerRadius = cr,
                style = strokeStyle,
            )
        }
    }
}

