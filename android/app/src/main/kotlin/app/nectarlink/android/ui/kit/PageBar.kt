// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
package app.nectarlink.android.ui.kit

import androidx.annotation.DrawableRes
import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.slideInVertically
import androidx.compose.animation.slideOutVertically
import androidx.compose.foundation.clickable
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.BoxScope
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.RowScope
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.material3.ripple
import androidx.compose.runtime.Composable
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.runtime.compositionLocalOf
import androidx.compose.runtime.remember
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.heading
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import app.nectarlink.android.R
import app.nectarlink.android.ui.icons.NectarIcons
import app.nectarlink.android.ui.theme.GlassBackdrop
import app.nectarlink.android.ui.theme.LocalGlassTheme
import app.nectarlink.android.ui.theme.LocalReducedMotion
import app.nectarlink.android.ui.theme.Motion
import app.nectarlink.android.ui.theme.glassPane

/**
 * How much of a page's top the status bar covers, where the page goes on under it: in Glass, whose
 * pages scroll from edge to edge. 0 where the page starts below the status bar.
 */
val LocalPageTop = compositionLocalOf { 0.dp }

/**
 * A page under a status bar [inset] high: in Glass it goes on under it ([LocalPageTop]), in the other
 * looks it starts below.
 */
@Composable
internal fun PageTop(inset: Dp, modifier: Modifier = Modifier, content: @Composable () -> Unit) {
    if (LocalGlassTheme.current) {
        CompositionLocalProvider(LocalPageTop provides inset) { Box(modifier) { content() } }
    } else {
        Box(modifier.padding(top = inset)) { content() }
    }
}

/** A Glass page's bar, without the status bar over it. */
val PAGE_BAR_HEIGHT = 56.dp

/** A button on that bar: as wide as it's high. */
private val BAR_BUTTON = 44.dp

/** How far under the bar the page is still fading out. */
private val EDGE_REACH = 20.dp

/**
 * The top of a page in Glass: nothing but the glass its buttons sit on, and the page's name once the
 * large title has scrolled away. The page goes on under it, and fades into its own colour there
 * ([page]) while [lifted], so the name and the status bar stay readable.
 */
@Composable
internal fun GlassPageBar(
    title: String,
    titleShown: Boolean,
    lifted: Boolean,
    page: Color,
    modifier: Modifier = Modifier,
    /** Whether the page scrolls under it, and not from its foot on. */
    over: Boolean = true,
    leading: (@Composable BoxScope.() -> Unit)? = null,
    trailing: (@Composable BoxScope.() -> Unit)? = null,
) {
    val reduced = LocalReducedMotion.current
    val top = LocalPageTop.current
    val reach = if (over) EDGE_REACH else 0.dp
    val cover = animateFloatAsState(if (lifted) 1f else 0f, Motion.orSnap(reduced, Motion.fade()), label = "page_edge")
    Box(
        modifier
            .fillMaxWidth()
            .height(top + PAGE_BAR_HEIGHT + reach)
            .drawBehind {
                val strength = cover.value
                if (!over || strength <= 0f) return@drawBehind
                val solidTo = (top + PAGE_BAR_HEIGHT * 0.72f).toPx() / size.height
                drawRect(
                    Brush.verticalGradient(
                        0f to page.copy(alpha = 0.97f * strength),
                        solidTo to page.copy(alpha = 0.92f * strength),
                        1f to page.copy(alpha = 0f),
                    ),
                )
            }
            .padding(top = top, bottom = reach, start = 16.dp, end = 16.dp),
    ) {
        Box(Modifier.align(Alignment.Center).padding(horizontal = if (trailing != null || leading != null) 100.dp else 0.dp)) {
            AnimatedVisibility(
                visible = titleShown,
                enter = if (reduced) fadeIn(Motion.fade(Motion.FAST)) else fadeIn(Motion.fade()) + slideInVertically(Motion.standard()) { it / 3 },
                exit = if (reduced) fadeOut(Motion.fade(Motion.FAST)) else fadeOut(Motion.fade(Motion.FAST)) + slideOutVertically(Motion.standard()) { it / 3 },
            ) {
                Text(
                    title,
                    style = MaterialTheme.typography.titleMedium,
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis,
                    modifier = Modifier.semantics { heading() },
                )
            }
        }
        if (leading != null) Box(Modifier.align(Alignment.CenterStart), content = leading)
        if (trailing != null) Box(Modifier.align(Alignment.CenterEnd), content = trailing)
    }
}

/** A page's bar buttons on one piece of glass: a circle for one, a capsule for more. */
@Composable
internal fun GlassBarGroup(backdrop: GlassBackdrop?, modifier: Modifier = Modifier, content: @Composable RowScope.() -> Unit) {
    Row(
        modifier.glassPane(backdrop, BAR_BUTTON / 2),
        horizontalArrangement = Arrangement.Start,
        verticalAlignment = Alignment.CenterVertically,
        content = content,
    )
}

/** One button of a [GlassBarGroup]: only its icon, which the glass under it carries. */
@Composable
internal fun GlassBarButton(
    @DrawableRes icon: Int,
    label: String,
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
    iconModifier: Modifier = Modifier,
    badge: (@Composable BoxScope.() -> Unit)? = null,
) {
    val source = remember { MutableInteractionSource() }
    Box(
        modifier
            .size(BAR_BUTTON)
            .clip(CircleShape)
            .clickable(interactionSource = source, indication = ripple(), role = Role.Button, onClick = onClick)
            .semantics { contentDescription = label }
            .pressScale(source),
        contentAlignment = Alignment.Center,
    ) {
        Box {
            Icon(
                painterResource(icon),
                contentDescription = null,
                tint = MaterialTheme.colorScheme.onSurface,
                modifier = iconModifier.size(24.dp),
            )
            badge?.invoke(this)
        }
    }
}

/** The way back, as a chevron on its own round glass. */
@Composable
internal fun GlassBack(backdrop: GlassBackdrop?, onBack: () -> Unit) = GlassBarGroup(backdrop) {
    GlassBarButton(
        NectarIcons.ChevronRight,
        stringResource(R.string.action_back),
        onBack,
        iconModifier = Modifier.graphicsLayer { scaleX = -1f },
    )
}

/** The room a page leaves at its top for [GlassPageBar], under the status bar. */
@Composable
internal fun pageBarRoom(): Dp = LocalPageTop.current + PAGE_BAR_HEIGHT
