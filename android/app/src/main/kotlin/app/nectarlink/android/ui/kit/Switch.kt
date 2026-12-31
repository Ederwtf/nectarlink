// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
package app.nectarlink.android.ui.kit

import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.selection.toggleable
import androidx.compose.material3.minimumInteractiveComponentSize
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.graphics.lerp
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.unit.LayoutDirection
import androidx.compose.ui.unit.dp
import app.nectarlink.android.ui.theme.LocalGlassTheme
import app.nectarlink.android.ui.theme.LocalReducedMotion
import app.nectarlink.android.ui.theme.Motion
import app.nectarlink.android.ui.theme.nectarSwitchColors
import androidx.compose.material3.Switch as MaterialSwitch

/** Glass's switch: a wide pill, with a knob that's a pill too. */
private val TRACK_WIDTH = 62.dp
private val TRACK_HEIGHT = 28.dp
private val KNOB_WIDTH = 37.dp
private val KNOB_INSET = 2.dp

/** How much wider the knob gets halfway across. */
private val KNOB_STRETCH = 7.dp

/**
 * A switch as the look draws it, taken by Material's own name. With [onCheckedChange] null it only
 * shows the state: the row it's on is the control.
 */
@Composable
fun Switch(
    checked: Boolean,
    onCheckedChange: ((Boolean) -> Unit)?,
    modifier: Modifier = Modifier,
    enabled: Boolean = true,
) {
    val colors = nectarSwitchColors()
    if (!LocalGlassTheme.current) {
        MaterialSwitch(checked = checked, onCheckedChange = onCheckedChange, modifier = modifier, enabled = enabled, colors = colors)
        return
    }
    val at = animateFloatAsState(
        targetValue = if (checked) 1f else 0f,
        animationSpec = Motion.orSnap(LocalReducedMotion.current, Motion.snappy()),
        label = "switch",
    )
    Box(
        modifier
            .then(
                if (onCheckedChange != null) {
                    Modifier
                        .minimumInteractiveComponentSize()
                        .toggleable(value = checked, enabled = enabled, role = Role.Switch, onValueChange = onCheckedChange)
                } else {
                    Modifier
                },
            )
            .size(TRACK_WIDTH, TRACK_HEIGHT)
            .graphicsLayer { alpha = if (enabled) 1f else UNAVAILABLE_ALPHA }
            .drawBehind {
                val share = at.value.coerceIn(0f, 1f)
                val track = lerp(colors.uncheckedTrackColor, colors.checkedTrackColor, share)
                val knob = lerp(colors.uncheckedThumbColor, colors.checkedThumbColor, share)
                drawRoundRect(track, cornerRadius = CornerRadius(size.height / 2))
                val inset = KNOB_INSET.toPx()
                val width = KNOB_WIDTH.toPx() + KNOB_STRETCH.toPx() * 4f * share * (1f - share)
                val start = inset + (size.width - inset * 2 - width) * share
                val left = if (layoutDirection == LayoutDirection.Rtl) size.width - start - width else start
                val height = size.height - inset * 2
                drawRoundRect(knob, Offset(left, inset), Size(width, height), CornerRadius(height / 2))
            },
    )
}
