// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
package app.nectarlink.android.ui.kit

import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.RowScope
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.selection.selectable
import androidx.compose.foundation.selection.selectableGroup
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.remember
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.graphics.luminance
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.LayoutDirection
import androidx.compose.ui.unit.dp
import app.nectarlink.android.ui.theme.LocalReducedMotion
import app.nectarlink.android.ui.theme.Motion

/** Between the track and the part that slides on it. */
private val INSET = 3.dp

/** Two to four choices in one row, in Glass: a track, and the picked one's fill, which slides to the next. */
@Composable
fun GlassSegments(
    labels: List<String>,
    selected: Int,
    onSelect: (Int) -> Unit,
    modifier: Modifier = Modifier,
    enabled: Boolean = true,
) {
    val scheme = MaterialTheme.colorScheme
    val dark = scheme.surface.luminance() < 0.5f
    val track = scheme.surfaceContainerHighest
    // The picked one is the lightest thing in the track, on a dark page too.
    val picked = if (dark) Color.White.copy(alpha = 0.22f) else scheme.surfaceContainer
    val at = animateFloatAsState(
        targetValue = selected.coerceAtLeast(0).toFloat(),
        animationSpec = Motion.orSnap(LocalReducedMotion.current, Motion.standard()),
        label = "segment",
    )
    Row(
        modifier
            .graphicsLayer { alpha = if (enabled) 1f else UNAVAILABLE_ALPHA }
            .drawBehind {
                drawRoundRect(track, cornerRadius = CornerRadius(size.height / 2))
                if (selected < 0) return@drawBehind
                val inset = INSET.toPx()
                val width = (size.width - inset * 2) / labels.size
                val start = inset + width * at.value
                val left = if (layoutDirection == LayoutDirection.Rtl) size.width - start - width else start
                val height = size.height - inset * 2
                drawRoundRect(picked, Offset(left, inset), Size(width, height), CornerRadius(height / 2))
            }
            .padding(INSET)
            .selectableGroup(),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        labels.forEachIndexed { index, label ->
            Segment(label, index == selected, enabled) { onSelect(index) }
        }
    }
}

@Composable
private fun RowScope.Segment(label: String, selected: Boolean, enabled: Boolean, onClick: () -> Unit) {
    val source = remember { MutableInteractionSource() }
    Box(
        Modifier
            .weight(1f)
            .selectable(
                selected = selected,
                interactionSource = source,
                indication = null,
                enabled = enabled,
                role = Role.RadioButton,
                onClick = onClick,
            )
            .heightIn(min = 42.dp)
            .pressScale(source)
            .padding(horizontal = 8.dp, vertical = 6.dp),
        contentAlignment = Alignment.Center,
    ) {
        Text(
            label,
            style = MaterialTheme.typography.labelLarge.copy(fontWeight = if (selected) FontWeight.SemiBold else FontWeight.Medium),
            color = MaterialTheme.colorScheme.onSurface,
            textAlign = TextAlign.Center,
            maxLines = 2,
            overflow = TextOverflow.Ellipsis,
        )
    }
}
