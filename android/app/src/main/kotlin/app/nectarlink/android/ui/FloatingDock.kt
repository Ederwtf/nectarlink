// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
package app.nectarlink.android.ui

import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.WindowInsets
import androidx.compose.foundation.layout.fillMaxHeight
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.navigationBars
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.safeDrawing
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.layout.windowInsetsPadding
import androidx.compose.foundation.layout.WindowInsetsSides
import androidx.compose.foundation.layout.only
import androidx.compose.foundation.selection.selectable
import androidx.compose.foundation.selection.selectableGroup
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.material3.ripple
import androidx.compose.runtime.Composable
import androidx.compose.runtime.Stable
import androidx.compose.runtime.State
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Rect
import androidx.compose.ui.geometry.lerp
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.luminance
import androidx.compose.ui.layout.boundsInParent
import androidx.compose.ui.layout.onPlaced
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.compose.foundation.layout.asPaddingValues
import androidx.compose.foundation.layout.widthIn
import androidx.compose.ui.text.font.FontWeight
import app.nectarlink.android.ui.theme.glassPane
import app.nectarlink.android.R
import app.nectarlink.android.ui.icons.NavTabIcon
import app.nectarlink.android.ui.icons.NectarIconSize
import app.nectarlink.android.ui.icons.NectarIcons
import app.nectarlink.android.ui.kit.pressScale
import app.nectarlink.android.ui.theme.GlassBackdrop
import app.nectarlink.android.ui.theme.LocalGlassTheme
import app.nectarlink.android.ui.theme.LocalGraphiteTheme
import app.nectarlink.android.ui.theme.LocalHiveAmoled
import app.nectarlink.android.ui.theme.LocalHiveTheme
import app.nectarlink.android.ui.theme.LocalSolidGlass
import app.nectarlink.android.ui.theme.Motion
import app.nectarlink.android.ui.theme.liquidGlassCard

/** Where the page has faded out behind the dock, so no label shows half covered. */
private val FADE_HEIGHT = 128.dp

/** The share of [FADE_HEIGHT] over which it fades; under that it's the page's colour. */
private const val FADE_SHARE = 0.55f

/** The same under a glass bar: only the page's very end, and most of it still shows round the glass. */
private val GLASS_FADE_HEIGHT = 96.dp
private const val GLASS_FADE = 0.7f

/** The pill that marks the picked tab: one that slides from the one to the other, wherever they lie. */
@Stable
private class PillPlace(val at: State<Float>) {
    var home by mutableStateOf(Rect.Zero)
    var settings by mutableStateOf(Rect.Zero)
    val now: Rect get() = lerp(home, settings, at.value)
}

@Composable
private fun rememberPillPlace(selected: Tab, reducedMotion: Boolean): PillPlace {
    val at = animateFloatAsState(
        targetValue = if (selected == Tab.Settings) 1f else 0f,
        animationSpec = Motion.orSnap(reducedMotion, Motion.standard()),
        label = "tab_pill",
    )
    return remember(at) { PillPlace(at) }
}

/** Draws the pill under the tabs. Only the drawing reads where it is, so nothing recomposes while it slides. */
private fun Modifier.pill(place: PillPlace, color: Color, corner: Dp): Modifier = drawBehind {
    val rect = place.now
    drawRoundRect(color, rect.topLeft, rect.size, CornerRadius(corner.toPx().coerceAtMost(rect.minDimension / 2)))
}

@Composable
private fun pillColor(): Color =
    if (LocalGraphiteTheme.current) MaterialTheme.colorScheme.outlineVariant else MaterialTheme.colorScheme.primaryContainer

@Composable
private fun onPillColor(): Color =
    if (LocalGraphiteTheme.current) MaterialTheme.colorScheme.onSurface else MaterialTheme.colorScheme.onPrimaryContainer

/** Home and Settings, floating over the bottom of the page, which fades out behind it ([DockFade]). */
@Composable
internal fun FloatingBottomPillDock(
    selectedTab: Tab,
    onSelectTab: (Tab) -> Unit,
    onlineCount: Int,
    pairedCount: Int,
    isGlass: Boolean,
    reducedMotion: Boolean,
    backdrop: GlassBackdrop? = null,
) {
    if (isGlass) {
        GlassTabBar(selectedTab, onSelectTab, homeDot(onlineCount, pairedCount), reducedMotion, backdrop)
        return
    }
    val scheme = MaterialTheme.colorScheme
    val graphite = LocalGraphiteTheme.current
    val dark = scheme.surface.luminance() < 0.5f
    val fill = when {
        graphite || dark || LocalHiveTheme.current -> scheme.surfaceContainerHigh
        else -> scheme.surfaceContainer
    }
    // Graphite and Hive AMOLED: the rim at full strength, or the dock melts into the page.
    val rim = if (graphite || LocalHiveAmoled.current) scheme.outlineVariant else scheme.outlineVariant.copy(alpha = 0.6f)
    val corner = if (graphite) 6.dp else 30.dp
    val place = rememberPillPlace(selectedTab, reducedMotion)
    Box(
        modifier = Modifier
            .fillMaxWidth()
            .windowInsetsPadding(WindowInsets.navigationBars)
            .padding(horizontal = 24.dp, vertical = 8.dp),
        contentAlignment = Alignment.Center,
    ) {
        Row(
            modifier = Modifier
                .liquidGlassCard(cornerRadius = corner, isGlass = false, baseColor = fill, outlineColor = rim)
                .padding(6.dp)
                .pill(place, pillColor(), if (graphite) 3.dp else 24.dp)
                .selectableGroup(),
            horizontalArrangement = Arrangement.spacedBy(6.dp),
            verticalAlignment = Alignment.CenterVertically,
        ) {
            DockTab(Tab.Home, selectedTab, onSelectTab, homeDot(onlineCount, pairedCount), rail = false) { place.home = it }
            DockTab(Tab.Settings, selectedTab, onSelectTab, dot = null, rail = false) { place.settings = it }
        }
    }
}

/** Glass's tab bar: how high it is, how far from the screen's edge, and its tabs. */
private val BAR_HEIGHT = 62.dp
private val BAR_EDGE = 21.dp
private val BAR_INSET = 4.dp
private val BAR_TAB_WIDTH = 104.dp

/** How solid the picked tab's fill is: enough that the accent on it reads over any page. */
internal const val PICKED_TAB_FILL = 0.86f

/**
 * Glass's tab bar: one capsule over the page, which scrolls on under it. Each tab is its icon over
 * its name, the picked one in the accent on a quiet fill that slides to the next.
 */
@Composable
private fun GlassTabBar(
    selectedTab: Tab,
    onSelectTab: (Tab) -> Unit,
    homeDot: Color?,
    reducedMotion: Boolean,
    backdrop: GlassBackdrop?,
) {
    val place = rememberPillPlace(selectedTab, reducedMotion)
    val picked = MaterialTheme.colorScheme.surfaceContainerHigh.copy(alpha = if (LocalSolidGlass.current) 1f else PICKED_TAB_FILL)
    // Clear of the phone's own bar, and never nearer the edge than a bar inset like this one is.
    val below = maxOf(BAR_EDGE, WindowInsets.navigationBars.asPaddingValues().calculateBottomPadding() + 6.dp)
    Box(
        Modifier.fillMaxWidth().padding(start = BAR_EDGE, end = BAR_EDGE, bottom = below, top = 8.dp),
        contentAlignment = Alignment.Center,
    ) {
        Row(
            Modifier
                .glassPane(backdrop, BAR_HEIGHT / 2)
                .padding(BAR_INSET)
                .pill(place, picked, BAR_HEIGHT)
                .selectableGroup(),
            verticalAlignment = Alignment.CenterVertically,
        ) {
            GlassTab(Tab.Home, selectedTab, onSelectTab, homeDot) { place.home = it }
            GlassTab(Tab.Settings, selectedTab, onSelectTab, dot = null) { place.settings = it }
        }
    }
}

@Composable
private fun GlassTab(tab: Tab, selectedTab: Tab, onSelectTab: (Tab) -> Unit, dot: Color?, onPlaced: (Rect) -> Unit) {
    val selected = tab == selectedTab
    val source = remember { MutableInteractionSource() }
    // The page shows through the glass a little, so what's not picked is in full strength too.
    val color = if (selected) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.onSurface
    val icon = NectarIcons.forTab(if (tab == Tab.Home) NavTabIcon.Home else NavTabIcon.Settings, selected = selected)
    Column(
        Modifier
            .onPlaced { onPlaced(it.boundsInParent()) }
            .clip(RoundedCornerShape(BAR_HEIGHT / 2))
            .selectable(
                selected = selected,
                interactionSource = source,
                indication = ripple(),
                role = Role.Tab,
                onClick = { onSelectTab(tab) },
            )
            .widthIn(min = BAR_TAB_WIDTH)
            .heightIn(min = BAR_HEIGHT - BAR_INSET * 2)
            .pressScale(source)
            .padding(horizontal = 12.dp, vertical = 6.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.spacedBy(2.dp, Alignment.CenterVertically),
    ) {
        Icon(painterResource(icon), contentDescription = null, tint = color, modifier = Modifier.size(NectarIconSize.Lg).dot(dot))
        Text(
            stringResource(if (tab == Tab.Home) R.string.home_title else R.string.settings_title),
            color = color,
            style = MaterialTheme.typography.labelSmall.copy(fontWeight = if (selected) FontWeight.SemiBold else FontWeight.Medium),
            textAlign = TextAlign.Center,
            maxLines = 1,
        )
    }
}

/**
 * Home and Settings at the side, where a bar at the bottom would take the height a phone on its
 * side doesn't have, or sit far from the hands on a tablet.
 */
@Composable
internal fun SideRail(
    selectedTab: Tab,
    onSelectTab: (Tab) -> Unit,
    onlineCount: Int,
    pairedCount: Int,
    reducedMotion: Boolean,
) {
    val place = rememberPillPlace(selectedTab, reducedMotion)
    val graphite = LocalGraphiteTheme.current
    Box(
        modifier = Modifier
            .fillMaxHeight()
            .windowInsetsPadding(WindowInsets.safeDrawing.only(WindowInsetsSides.Vertical))
            .width(88.dp),
        contentAlignment = Alignment.Center,
    ) {
        Column(
            modifier = Modifier.pill(place, pillColor(), if (graphite) 3.dp else 20.dp).selectableGroup(),
            verticalArrangement = Arrangement.spacedBy(8.dp),
        ) {
            DockTab(Tab.Home, selectedTab, onSelectTab, homeDot(onlineCount, pairedCount), rail = true) { place.home = it }
            DockTab(Tab.Settings, selectedTab, onSelectTab, dot = null, rail = true) { place.settings = it }
        }
    }
}

/** Home's dot: a PC is connected, or one is paired. */
@Composable
private fun homeDot(onlineCount: Int, pairedCount: Int): Color? = when {
    onlineCount > 0 -> MaterialTheme.colorScheme.primary
    pairedCount > 0 -> MaterialTheme.colorScheme.outline
    else -> null
}

/**
 * The page's end fading out behind the dock, in the page's [background]. It's part of the page, so
 * a message over the dock stays clear of it.
 */
@Composable
internal fun DockFade(background: Color, modifier: Modifier = Modifier) {
    val page = if (background.alpha == 1f) background else MaterialTheme.colorScheme.surface
    val glass = LocalGlassTheme.current && !LocalSolidGlass.current
    val most = if (glass) GLASS_FADE else 1f
    Box(
        modifier
            .fillMaxWidth()
            .height(if (glass) GLASS_FADE_HEIGHT else FADE_HEIGHT)
            .drawBehind { drawRect(Brush.verticalGradient(0f to page.copy(alpha = 0f), FADE_SHARE to page.copy(alpha = most))) },
    )
}

@Composable
private fun DockTab(
    tab: Tab,
    selectedTab: Tab,
    onSelectTab: (Tab) -> Unit,
    dot: Color?,
    rail: Boolean,
    onPlaced: (Rect) -> Unit,
) {
    val selected = tab == selectedTab
    val source = remember { MutableInteractionSource() }
    val color = when {
        selected -> onPillColor()
        else -> MaterialTheme.colorScheme.onSurfaceVariant
    }
    val shape = RoundedCornerShape(if (LocalGraphiteTheme.current) 3.dp else 24.dp)
    val icon = NectarIcons.forTab(if (tab == Tab.Home) NavTabIcon.Home else NavTabIcon.Settings, selected = selected)
    val label = stringResource(if (tab == Tab.Home) R.string.home_title else R.string.settings_title)
    // A shade under a finger, and the same for the keyboard's focus.
    val base = Modifier
        .onPlaced { onPlaced(it.boundsInParent()) }
        .clip(shape)
        .selectable(
            selected = selected,
            interactionSource = source,
            indication = ripple(),
            role = Role.Tab,
            onClick = { onSelectTab(tab) },
        )
    if (rail) {
        Column(
            modifier = base.width(76.dp).heightIn(min = 60.dp).pressScale(source).padding(horizontal = 4.dp, vertical = 8.dp),
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.spacedBy(4.dp, Alignment.CenterVertically),
        ) {
            Icon(painterResource(icon), contentDescription = null, tint = color, modifier = Modifier.size(NectarIconSize.Md).dot(dot))
            Text(label, color = color, style = MaterialTheme.typography.labelSmall, textAlign = TextAlign.Center)
        }
    } else {
        Row(
            modifier = base.heightIn(min = 48.dp).pressScale(source).padding(horizontal = 16.dp, vertical = 8.dp),
            horizontalArrangement = Arrangement.spacedBy(8.dp),
            verticalAlignment = Alignment.CenterVertically,
        ) {
            Icon(painterResource(icon), contentDescription = null, tint = color, modifier = Modifier.size(NectarIconSize.Md))
            Text(label, color = color, style = MaterialTheme.typography.labelLarge)
            if (dot != null) Box(Modifier.size(6.dp).drawBehind { drawCircle(dot) })
        }
    }
}

/** A small dot at the icon's top corner, or none. */
private fun Modifier.dot(color: Color?): Modifier = if (color == null) {
    this
} else {
    drawBehind { drawCircle(color, radius = 3.dp.toPx(), center = Offset(size.width + 4.dp.toPx(), 2.dp.toPx())) }
}
